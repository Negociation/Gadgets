using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public class DeviceWizardViewModel
{
    private int _stepIndex;

    public DeviceWizardViewModel(
        ConnectedDevice device,
        string greeting,
        string defaultName,
        string accentHex,
        IReadOnlyList<DeviceWizardStep> steps)
    {
        Device = device;
        Title = "Novo dispositivo encontrado";
        Greeting = greeting;
        DefaultName = defaultName;
        DeviceName = defaultName;
        AccentHex = accentHex;
        Steps = steps;
        _stepIndex = 0;
    }

    public ConnectedDevice Device { get; }

    public string Title { get; }

    public string Greeting { get; }

    public string DefaultName { get; }

    public string DeviceName { get; set; }

    public string AccentHex { get; }

    public IReadOnlyList<DeviceWizardStep> Steps { get; }

    public int StepNumber => _stepIndex + 1;

    public DeviceWizardStep CurrentStep => Steps[_stepIndex];

    public bool CanGoBack => _stepIndex > 0 && !IsCompleted;

    public bool IsLastStep => _stepIndex == Steps.Count - 1;

    public bool IsCompleted { get; private set; }

    public string NextButtonTitle => IsLastStep ? "Concluído" : "Próximo";

    public void GoNext()
    {
        if (IsCompleted)
        {
            return;
        }

        if (IsLastStep)
        {
            IsCompleted = true;
            return;
        }

        _stepIndex++;
    }

    public void GoBack()
    {
        if (!CanGoBack)
        {
            return;
        }

        _stepIndex--;
    }
}
