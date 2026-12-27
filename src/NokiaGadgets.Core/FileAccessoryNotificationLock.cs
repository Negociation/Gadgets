using System.Collections.Concurrent;
using System.Diagnostics;

namespace NokiaGadgets.Core;

public interface IAccessoryNotificationLock
{
    IDisposable Acquire();

    Task<IDisposable> AcquireAsync();
}

public interface IAccessoryNotificationLockProvider
{
    IAccessoryNotificationLock NotificationLock { get; }
}

// An exclusive file handle serializes the UI, background tasks and other processes.
public sealed class FileAccessoryNotificationLock : IAccessoryNotificationLock
{
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> Gates =
        new(StringComparer.OrdinalIgnoreCase);
    private static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(25);
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    private readonly string _path;
    private readonly SemaphoreSlim _gate;

    public FileAccessoryNotificationLock(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("A lock file path is required.", nameof(path));
        }

        _path = Path.GetFullPath(path);
        _gate = Gates.GetOrAdd(_path, _ => new SemaphoreSlim(1, 1));
    }

    public IDisposable Acquire()
    {
        var clock = Stopwatch.StartNew();
        if (!_gate.Wait(Timeout))
        {
            throw CreateTimeout();
        }

        try
        {
            while (true)
            {
                var file = TryOpen(clock);
                if (file != null)
                {
                    return new Lease(this, file);
                }

                Thread.Sleep(RetryDelay);
            }
        }
        catch
        {
            _gate.Release();
            throw;
        }
    }

    public async Task<IDisposable> AcquireAsync()
    {
        var clock = Stopwatch.StartNew();
        if (!await _gate.WaitAsync(Timeout).ConfigureAwait(false))
        {
            throw CreateTimeout();
        }

        try
        {
            while (true)
            {
                var file = TryOpen(clock);
                if (file != null)
                {
                    return new Lease(this, file);
                }

                await Task.Delay(RetryDelay).ConfigureAwait(false);
            }
        }
        catch
        {
            _gate.Release();
            throw;
        }
    }

    internal bool Owns(IDisposable? lease)
    {
        return lease is Lease held && held.IsActive && string.Equals(held.Path, _path, StringComparison.OrdinalIgnoreCase);
    }

    private FileStream? TryOpen(Stopwatch clock)
    {
        try
        {
            return new FileStream(_path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        catch (IOException)
        {
            if (clock.Elapsed >= Timeout)
            {
                throw CreateTimeout();
            }

            return null;
        }
        catch (UnauthorizedAccessException) when (clock.Elapsed < Timeout)
        {
            // Windows can report a sharing conflict as access denied while another process opens the file.
            return null;
        }
    }

    private TimeoutException CreateTimeout()
    {
        return new TimeoutException("Não foi possível obter o bloqueio de notificações: " + _path);
    }

    private sealed class Lease : IDisposable
    {
        private FileAccessoryNotificationLock? _owner;
        private readonly FileStream _file;

        public Lease(FileAccessoryNotificationLock owner, FileStream file)
        {
            _owner = owner;
            _file = file;
            Path = owner._path;
        }

        public string Path { get; }

        public bool IsActive => _owner != null;

        public void Dispose()
        {
            var owner = Interlocked.Exchange(ref _owner, null);
            if (owner == null)
            {
                return;
            }

            try
            {
                _file.Dispose();
            }
            finally
            {
                owner._gate.Release();
            }
        }
    }
}
