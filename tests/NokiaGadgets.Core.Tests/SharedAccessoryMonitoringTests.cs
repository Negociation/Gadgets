using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class SharedAccessoryMonitoringTests
{
    [Theory]
    [InlineData(true, true, MonitoringPlatform.Desktop)]
    [InlineData(true, false, MonitoringPlatform.Desktop)]
    [InlineData(false, true, MonitoringPlatform.MobileModern)]
    [InlineData(false, false, MonitoringPlatform.MobileLegacy)]
    public void Startup_selects_one_monitoring_platform(bool isDesktop, bool modern, MonitoringPlatform expected)
    {
        Assert.Equal(expected, MonitoringPlatformSelector.Select(isDesktop, modern));
    }

    [Fact]
    public async Task Publisher_sends_only_changes_unless_forced()
    {
        var transport = new RecordingTransport();
        var publisher = new AccessoryChangePublisher(transport);

        Assert.True(await publisher.PublishAsync(new AccessoryChangeNotice("F0:65:DD:8F:EE:F5", "Nokia BH-121", true, 80)));
        Assert.False(await publisher.PublishAsync(new AccessoryChangeNotice("f065dd8feef5", "Nokia BH-121", true, 80)));
        Assert.True(await publisher.PublishAsync(new AccessoryChangeNotice("F0:65:DD:8F:EE:F5", "Nokia BH-121", true, 79)));
        Assert.True(await publisher.PublishAsync(new AccessoryChangeNotice("F0:65:DD:8F:EE:F5", "Nokia BH-121", false, null)));
        Assert.True(await publisher.PublishAsync(new AccessoryChangeNotice("F0:65:DD:8F:EE:F5", "Nokia BH-121", false, null), force: true));

        publisher.Forget("F0:65:DD:8F:EE:F5");
        Assert.True(await publisher.PublishAsync(new AccessoryChangeNotice("F0:65:DD:8F:EE:F5", "Nokia BH-121", false, null)));
        Assert.Equal(5, transport.Sent.Count);
    }

    private sealed class RecordingTransport : IAccessoryChangeTransport
    {
        public List<AccessoryChangeNotice> Sent { get; } = new();

        public Task SendAsync(AccessoryChangeNotice notice)
        {
            Sent.Add(notice);
            return Task.CompletedTask;
        }
    }
}
