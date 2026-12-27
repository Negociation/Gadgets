using System.Xml.Linq;

namespace NokiaGadgets.Core.Tests;

public sealed class PublisherDisplayNameTests
{
    [Fact]
    public void Shared_package_displays_mtiag_and_preserves_the_signing_identity()
    {
        var manifest = XDocument.Load(RepoFile("src", "NokiaGadgets.Uwp", "Package.appxmanifest"));
        var ns = manifest.Root!.Name.Namespace;

        Assert.Equal("mtiag", manifest.Root.Element(ns + "Properties")!.Element(ns + "PublisherDisplayName")!.Value);
        Assert.Equal("CN=GadgetHello", (string?)manifest.Root.Element(ns + "Identity")!.Attribute("Publisher"));
    }

    [Theory]
    [InlineData("NokiaGadgets.Uwp")]
    [InlineData("NokiaGadgets.Uwp.Runtime")]
    [InlineData("NokiaGadgets.Background")]
    public void Application_assemblies_display_mtiag_as_company(string project)
    {
        var info = File.ReadAllText(RepoFile("src", project, "Properties", "AssemblyInfo.cs"));

        Assert.Contains("[assembly: AssemblyCompany(\"mtiag\")]", info);
        Assert.Contains("[assembly: AssemblyCopyright(\"Copyright © mtiag 2026\")]", info);
    }

    [Fact]
    public void Desktop_monitor_displays_mtiag_as_company()
    {
        var project = XDocument.Load(RepoFile("src", "NokiaGadgets.Monitor", "NokiaGadgets.Monitor.csproj"));

        Assert.Equal("mtiag", project.Descendants("Company").SingleOrDefault()?.Value);
    }

    private static string RepoFile(params string[] parts)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "NokiaGadgets.sln")))
        {
            directory = directory.Parent;
        }

        return Path.Combine(new[] { directory?.FullName ?? throw new DirectoryNotFoundException() }.Concat(parts).ToArray());
    }
}
