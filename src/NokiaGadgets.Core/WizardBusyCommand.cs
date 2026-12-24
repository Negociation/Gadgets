using System.Windows.Input;

namespace NokiaGadgets.Core;

public sealed class WizardBusyCommand : ICommand
{
    public static readonly TimeSpan OperationDuration = TimeSpan.FromSeconds(2);

    private readonly Func<TimeSpan, Task> _delay;

    public WizardBusyCommand(Func<TimeSpan, Task>? delay = null)
    {
        _delay = delay ?? Task.Delay;
    }

    public event EventHandler? CanExecuteChanged;

    public bool IsBusy { get; private set; }

    public WizardBusyTarget Target { get; private set; }

    public bool CanExecute(object? parameter)
    {
        return !IsBusy;
    }

    public void Execute(object? parameter)
    {
        _ = RunAsync(WizardBusyTarget.Initialize, () => { });
    }

    public async Task RunAsync(WizardBusyTarget target, Action operation)
    {
        if (operation is null)
        {
            throw new ArgumentNullException(nameof(operation));
        }

        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        Target = target;
        RaiseCanExecuteChanged();

        try
        {
            await _delay(OperationDuration);
            operation();
        }
        finally
        {
            IsBusy = false;
            Target = WizardBusyTarget.None;
            RaiseCanExecuteChanged();
        }
    }

    private void RaiseCanExecuteChanged()
    {
        CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}
