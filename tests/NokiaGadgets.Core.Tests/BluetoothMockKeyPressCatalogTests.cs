using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class BluetoothMockKeyPressCatalogTests
{
    [Fact]
    public void Empty_press_text_yields_no_alert()
    {
        Assert.Null(BluetoothMockKeyPressCatalog.TryParse(null));
        Assert.Null(BluetoothMockKeyPressCatalog.TryParse(""));
        Assert.Null(BluetoothMockKeyPressCatalog.TryParse("   \n# comment"));
    }

    [Fact]
    public void Press_file_becomes_a_treasure_tag_key_press_notice()
    {
        var notice = BluetoothMockKeyPressCatalog.TryParse("AA:AA:AA:AA:AA:01|1");

        Assert.NotNull(notice);
        Assert.Equal("AA:AA:AA:AA:AA:01", notice!.BluetoothAddress);
        Assert.Equal(string.Empty, notice.Name);
        Assert.Equal(TreasureTagAlertKind.KeyPress, notice.Kind);
        Assert.Equal((byte)1, notice.Value);
        Assert.True(TreasureTagAlertPolicy.IsPressed(notice.Value));
    }

    [Fact]
    public void Press_file_name_is_the_local_state_mock_button()
    {
        Assert.Equal("mock-treasure-tag-keypress.txt", BluetoothMockKeyPressCatalog.FileName);
    }
}
