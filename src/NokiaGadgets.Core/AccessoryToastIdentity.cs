using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace NokiaGadgets.Core;

public interface ITaggedAccessoryToastSink : IAccessoryToastSink
{
    void ShowTagged(
        string title,
        string body,
        string iconUri,
        string launchArguments,
        AccessoryToastIdentity identity);
}

public sealed class AccessoryToastIdentity
{
    public const string ConnectionGroup = "accessory-connection";
    private const string DevicePrefix = "device=";
    private const int TagLength = 16;

    private AccessoryToastIdentity(string tag)
    {
        Tag = tag;
    }

    public string Tag { get; }
    public string Group => ConnectionGroup;

    public static AccessoryToastIdentity? Create(string? launchArguments, string? body)
    {
        if (string.IsNullOrEmpty(launchArguments)
            || !launchArguments!.StartsWith(DevicePrefix, StringComparison.Ordinal)
            || string.IsNullOrEmpty(body))
        {
            return null;
        }

        if (!body!.EndsWith(" conectado.", StringComparison.Ordinal)
            && !body.EndsWith(" desconectado.", StringComparison.Ordinal))
        {
            return null;
        }

        var address = launchArguments.Substring(DevicePrefix.Length).ToUpperInvariant();
        using (var hash = SHA256.Create())
        {
            var bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(address));
            var tag = new StringBuilder(TagLength);
            for (var index = 0; index < TagLength / 2; index++)
            {
                tag.Append(bytes[index].ToString("X2", CultureInfo.InvariantCulture));
            }

            return new AccessoryToastIdentity(tag.ToString());
        }
    }
}
