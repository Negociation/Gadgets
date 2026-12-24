using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class AccessoryMediaResolver
{
    public static AccessoryMediaStatus Resolve(
        string? deviceName,
        AccessoryProfile profile,
        IReadOnlyList<AudioEndpointSnapshot> endpoints,
        string? defaultRenderId,
        string? defaultCaptureId)
    {
        var capability = AccessoryMediaCatalog.For(profile.Kind);
        var matched = endpoints
            .Where(endpoint => BelongsToDevice(endpoint.Name, deviceName, profile.DisplayName))
            .ToList();

        var hasAudio = capability.HasAudio || matched.Any(endpoint => endpoint.IsRender);
        var hasMicrophone = capability.HasMicrophone || matched.Any(endpoint => !endpoint.IsRender);

        return new AccessoryMediaStatus(
            ResolveRole(hasAudio, matched.Where(endpoint => endpoint.IsRender), defaultRenderId),
            ResolveRole(hasMicrophone, matched.Where(endpoint => !endpoint.IsRender), defaultCaptureId));
    }

    private static MediaLinkState ResolveRole(
        bool hasCapability,
        IEnumerable<AudioEndpointSnapshot> endpoints,
        string? defaultId)
    {
        if (!hasCapability)
        {
            return MediaLinkState.None;
        }

        var connected = endpoints.Where(endpoint => endpoint.IsEnabled).ToList();
        if (connected.Count == 0)
        {
            return MediaLinkState.Available;
        }

        return connected.Any(endpoint => IsDefault(endpoint.Id, defaultId))
            ? MediaLinkState.ConnectedAndUsed
            : MediaLinkState.Connected;
    }

    private static bool BelongsToDevice(string endpointName, string? deviceName, string profileName)
    {
        return ContainsName(endpointName, deviceName) || ContainsName(endpointName, profileName);
    }

    private static bool ContainsName(string endpointName, string? deviceName)
    {
        var token = deviceName == null ? string.Empty : deviceName.Trim();
        if (token.Length == 0)
        {
            return false;
        }

        return endpointName.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static bool IsDefault(string endpointId, string? defaultId)
    {
        return !string.IsNullOrWhiteSpace(defaultId)
            && string.Equals(endpointId, defaultId, StringComparison.OrdinalIgnoreCase);
    }
}
