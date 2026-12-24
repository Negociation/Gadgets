using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class ExclusionAppSearchTests
{
    [Fact]
    public void Empty_search_keeps_every_exclusion_choice()
    {
        var apps = SampleApps();

        var filtered = ExclusionAppSearch.Filter(apps, "  ");

        Assert.Equal(2, filtered.Count);
    }

    [Fact]
    public void Search_matches_app_name_or_package_id()
    {
        var apps = SampleApps();

        Assert.Equal("Cursor", Assert.Single(ExclusionAppSearch.Filter(apps, "curs")).DisplayName);
        Assert.Equal("Slack", Assert.Single(ExclusionAppSearch.Filter(apps, "slack_")).DisplayName);
    }

    private static ExclusionAppChoice[] SampleApps()
    {
        return new[]
        {
            new ExclusionAppChoice("Anysphere.Cursor", "Cursor"),
            new ExclusionAppChoice("91750D7E.Slack_8she8kybcnzg4!Slack", "Slack")
        };
    }
}
