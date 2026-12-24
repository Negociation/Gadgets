namespace NokiaGadgets.Core;

public static class JblPartyBoxCatalog
{
    public static IReadOnlyList<string> Models { get; } = new[]
    {
        "PartyBox Encore Essential 2",
        "PartyBox Encore Essential",
        "PartyBox On-The-Go 2",
        "PartyBox Stage 320",
        "PartyBox Club 120",
        "PartyBox Encore 2",
        "PartyBox Ultimate",
        "PartyBox Encore",
        "PartyBox 110",
        "PartyBox 310",
        "PartyBox 520",
        "PartyBox 710",
        "PartyBox 720",
    };

    public static bool Matches(string? deviceName)
    {
        if (string.IsNullOrWhiteSpace(deviceName))
        {
            return false;
        }

        foreach (var model in Models)
        {
            if (deviceName.IndexOf(model, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }
        }

        return false;
    }
}
