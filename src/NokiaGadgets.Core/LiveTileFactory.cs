using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class LiveTileFactory
{
    public static LiveTileSnapshot ForApplication(IEnumerable<ConnectedDevice> devices)
    {
        return ForApplication(devices, "1 dispositivo conectado", "{0} dispositivos conectados");
    }

    public static LiveTileSnapshot ForApplication(
        IEnumerable<ConnectedDevice> devices,
        string connectedOne,
        string connectedManyFormat)
    {
        var connectedCount = devices?.Count(device => device.IsConnected) ?? 0;
        var summary = connectedCount == 1
            ? connectedOne
            : string.Format(connectedManyFormat, connectedCount);
        var medium = TileXml("TileMedium", "nameAndLogo", summary, null);
        var wide = TileXml("TileWide", "nameAndLogo", "Nokia Gadgets", summary);
        var large = TileXml("TileLarge", "nameAndLogo", "Nokia Gadgets", summary);
        return new LiveTileSnapshot(
            "App",
            "Nokia Gadgets",
            "ms-appx:///Assets/Square150x150Logo.png",
            "transparent",
            summary,
            false,
            new[] { medium },
            medium,
            wide,
            large,
            "devices");
    }

    public static LiveTileSnapshot ForDevice(ConnectedDevice device, string? customName = null)
    {
        return ForDevice(device, customName, "Conectado", "Desconectado");
    }

    public static LiveTileSnapshot ForDevice(
        ConnectedDevice device,
        string? customName,
        string connectedLabel,
        string disconnectedLabel,
        TreasureTagReminderIconKind reminderKind = TreasureTagReminderIconKind.Default,
        string? customIconUri = null,
        bool isMuted = false,
        string? activeLabel = null,
        string? mutedLabel = null)
    {
        if (device is null)
        {
            throw new ArgumentNullException(nameof(device));
        }

        var profile = NokiaAccessoryCatalog.Resolve(device);
        var names = DeviceTileNaming.Resolve(device, customName, connectedLabel, disconnectedLabel);
        var displayName = names.DisplayName;
        var iconUri = TreasureTagComposedIcon.AppliesTo(profile.IconKey)
            ? (!string.IsNullOrWhiteSpace(customIconUri)
                ? customIconUri!
                : TreasureTagComposedIcon.BaseUriForLiveTile(profile.IconKey))
            : ListingTileIcon.UriForHero(profile.IconKey);
        var batteryText = names.HardwareStatusText;
        var muteStatus = TreasureTagMuteChrome.AppliesTo(profile.Kind)
            ? (isMuted
                ? (string.IsNullOrWhiteSpace(mutedLabel) ? "Silenciado" : mutedLabel!)
                : (string.IsNullOrWhiteSpace(activeLabel) ? "Ativo" : activeLabel!))
            : null;
        var background = device.IsConnected ? "transparent" : "black";
        var tileId = "gadget-" + device.BluetoothAddress.Replace(":", string.Empty);
        var arguments = "device=" + device.BluetoothAddress;

        var smallIcon = IconTileXml("TileSmall", iconUri);
        var smallStatus = StatusTileXml("TileSmall", displayName, muteStatus ?? batteryText, muteStatus == null ? null : batteryText);
        var medium = StatusTileXml("TileMedium", displayName, muteStatus ?? batteryText, muteStatus == null ? null : batteryText);
        var wide = WideTileXml(iconUri, displayName, muteStatus ?? batteryText, muteStatus == null ? null : batteryText);
        var large = LargeTileXml(iconUri, displayName, muteStatus ?? batteryText, muteStatus == null ? null : batteryText);

        return new LiveTileSnapshot(
            tileId,
            displayName,
            iconUri,
            background,
            batteryText,
            true,
            new[] { smallIcon, smallStatus },
            medium,
            wide,
            large,
            arguments);
    }

    public static string TileIdFor(string bluetoothAddress)
    {
        return "gadget-" + ConnectedDevice.NormalizeAddress(bluetoothAddress).Replace(":", string.Empty);
    }

    private static string TileXml(string template, string branding, string line1, string? line2)
    {
        var second = string.IsNullOrWhiteSpace(line2)
            ? string.Empty
            : "<text hint-style=\"captionSubtle\">" + EscapeXml(line2!) + "</text>";
        return "<tile><visual branding=\"" + branding + "\"><binding template=\"" + template + "\">" +
               "<text hint-style=\"caption\">" + EscapeXml(line1) + "</text>" +
               second +
               "</binding></visual></tile>";
    }

    private static string IconTileXml(string template, string iconUri)
    {
        return "<tile><visual branding=\"none\"><binding template=\"" + template + "\">" +
               "<image src=\"" + EscapeXml(iconUri) + "\" hint-crop=\"none\"/>" +
               "</binding></visual></tile>";
    }

    private static string StatusTileXml(string template, string name, string statusText, string? extraText = null)
    {
        var extra = string.IsNullOrWhiteSpace(extraText)
            ? string.Empty
            : "<text hint-style=\"captionSubtle\">" + EscapeXml(extraText!) + "</text>";
        return "<tile><visual branding=\"none\"><binding template=\"" + template + "\">" +
               "<text hint-style=\"caption\">" + EscapeXml(name) + "</text>" +
               "<text hint-style=\"captionSubtle\">" + EscapeXml(statusText) + "</text>" +
               extra +
               "</binding></visual></tile>";
    }

    private static string WideTileXml(string iconUri, string name, string statusText, string? extraText = null)
    {
        var extra = string.IsNullOrWhiteSpace(extraText)
            ? string.Empty
            : "<text hint-style=\"captionSubtle\">" + EscapeXml(extraText!) + "</text>";
        return "<tile><visual branding=\"none\"><binding template=\"TileWide\">" +
               "<group><subgroup hint-weight=\"1\"><image src=\"" + EscapeXml(iconUri) + "\" hint-crop=\"none\"/></subgroup>" +
               "<subgroup hint-weight=\"2\"><text hint-style=\"caption\">" + EscapeXml(name) + "</text>" +
               "<text hint-style=\"captionSubtle\">" + EscapeXml(statusText) + "</text>" +
               extra +
               "</subgroup></group>" +
               "</binding></visual></tile>";
    }

    private static string LargeTileXml(string iconUri, string name, string statusText, string? extraText = null)
    {
        var extra = string.IsNullOrWhiteSpace(extraText)
            ? string.Empty
            : "<text hint-style=\"caption\">" + EscapeXml(extraText!) + "</text>";
        return "<tile><visual branding=\"none\"><binding template=\"TileLarge\">" +
               "<group><subgroup hint-weight=\"1\"><image src=\"" + EscapeXml(iconUri) + "\" hint-crop=\"none\"/></subgroup>" +
               "<subgroup hint-weight=\"2\"><text hint-style=\"subtitle\">" + EscapeXml(name) + "</text>" +
               "<text hint-style=\"caption\">" + EscapeXml(statusText) + "</text>" +
               extra +
               "</subgroup></group>" +
               "</binding></visual></tile>";
    }

    private static string EscapeXml(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        return value
            .Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;")
            .Replace("\"", "&quot;")
            .Replace("'", "&apos;");
    }
}
