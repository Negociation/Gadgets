using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class WizardBusyCommandTests
{
    [Fact]
    public void Wizard_busy_operation_lasts_two_seconds()
    {
        Assert.Equal(TimeSpan.FromSeconds(2), WizardBusyCommand.OperationDuration);
    }

    [Fact]
    public async Task Initialize_next_and_back_run_the_same_two_second_command()
    {
        var delays = new List<TimeSpan>();
        var command = new WizardBusyCommand(duration =>
        {
            delays.Add(duration);
            return Task.CompletedTask;
        });

        await command.RunAsync(WizardBusyTarget.Initialize, () => { });
        await command.RunAsync(WizardBusyTarget.Next, () => { });
        await command.RunAsync(WizardBusyTarget.Back, () => { });

        Assert.Equal(3, delays.Count);
        Assert.All(delays, delay => Assert.Equal(TimeSpan.FromSeconds(2), delay));
        Assert.Equal(WizardBusyTarget.None, command.Target);
        Assert.False(command.IsBusy);
    }

    [Fact]
    public async Task Busy_command_shows_the_target_circle_until_the_operation_finishes()
    {
        var started = new TaskCompletionSource<bool>();
        var release = new TaskCompletionSource<bool>();
        var command = new WizardBusyCommand(async _ =>
        {
            started.SetResult(true);
            await release.Task;
        });

        var run = command.RunAsync(WizardBusyTarget.Next, () => { });
        await started.Task;

        Assert.True(command.IsBusy);
        Assert.Equal(WizardBusyTarget.Next, command.Target);
        Assert.False(command.CanExecute(null));

        release.SetResult(true);
        await run;

        Assert.False(command.IsBusy);
        Assert.Equal(WizardBusyTarget.None, command.Target);
        Assert.True(command.CanExecute(null));
    }
}
