using NokiaGadgets.Core;
using Windows.ApplicationModel;
using Windows.ApplicationModel.AppService;
using Windows.Foundation.Collections;

namespace NokiaGadgets.Monitor;

internal sealed class AppServiceNoticeClient : IAccessoryChangeTransport
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private AppServiceConnection? _connection;

    public Task SendAsync(AccessoryChangeNotice notice)
    {
        return SendAsync(AccessoryChangeNoticeCodec.Encode(notice));
    }

    public Task SendAsync(WindowsNotificationNotice notice)
    {
        return SendAsync(WindowsNotificationNoticeCodec.Encode(notice));
    }

    public Task SendAsync(WindowsNotificationSnapshotNotice notice)
    {
        return SendAsync(WindowsNotificationSnapshotNoticeCodec.Encode(notice));
    }

    public Task SendAsync(TreasureTagAlertNotice notice)
    {
        return SendAsync(TreasureTagAlertNoticeCodec.Encode(notice));
    }

    private async Task SendAsync(IReadOnlyDictionary<string, object> payload)
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            await EnsureConnectedAsync().ConfigureAwait(false);
            if (_connection == null)
            {
                Program.WriteTrace("appservice-missing");
                return;
            }

            var response = await _connection.SendMessageAsync(ToValueSet(payload));
            if (response.Status != AppServiceResponseStatus.Success)
            {
                Program.WriteTrace("appservice-send=" + response.Status);
                Close();
            }
        }
        catch (Exception exception)
        {
            Program.WriteError(exception);
            Close();
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task EnsureConnectedAsync()
    {
        if (_connection != null)
        {
            return;
        }

        var connection = new AppServiceConnection
        {
            AppServiceName = AccessoryMonitorSchedule.AppServiceName,
            PackageFamilyName = Package.Current.Id.FamilyName
        };
        connection.ServiceClosed += (_, _) => Close();
        var status = await connection.OpenAsync();
        if (status != AppServiceConnectionStatus.Success)
        {
            Program.WriteTrace("appservice-open=" + status);
            connection.Dispose();
            return;
        }

        _connection = connection;
    }

    private static ValueSet ToValueSet(IReadOnlyDictionary<string, object> payload)
    {
        var message = new ValueSet();
        foreach (var pair in payload)
        {
            message[pair.Key] = pair.Value;
        }

        return message;
    }

    private void Close()
    {
        try
        {
            _connection?.Dispose();
        }
        catch (Exception)
        {
        }

        _connection = null;
    }
}
