namespace NokiaGadgets.Core;

public sealed class DeviceUseSection
{
    public DeviceUseSection(string description, string actionTitle, DeviceUseAction action, bool alignActionLeft)
    {
        Description = description;
        ActionTitle = actionTitle;
        Action = action;
        AlignActionLeft = alignActionLeft;
    }

    public string Description { get; }

    public string ActionTitle { get; }

    public DeviceUseAction Action { get; }

    public bool AlignActionLeft { get; }

    public static DeviceUseSection For(bool isConnected)
    {
        if (isConnected)
        {
            return new DeviceUseSection(
                "Este acessório está conectado. Desconectá-lo agora?",
                "Desconectar",
                DeviceUseAction.Disconnect,
                true);
        }

        return new DeviceUseSection(
            "Esse acessório não está conectado ou não está em uso. Conectá-lo agora?",
            "Conectar",
            DeviceUseAction.Connect,
            true);
    }
}
