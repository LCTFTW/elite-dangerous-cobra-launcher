using System.Drawing;
using System.Windows.Forms;

namespace ed_min_launcher_gui.Tests;

/// <summary>In-memory image lists only: no window is shown.</summary>
public sealed class CompanionIconsTests
{
    [Fact]
    public void AddCopy_DisposesTheImage_AndTheListStillWorks()
    {
        using var icons = new ImageList { ImageSize = new Size(16, 16), ColorDepth = ColorDepth.Depth32Bit };
        var image = new Bitmap(16, 16);

        int index = CompanionAppsPage.AddCopy(icons, image);

        Assert.Equal(0, index);
        Assert.Throws<ArgumentException>(() => image.Width);   // disposed
        using Image copy = icons.Images[0];
        Assert.Equal(16, copy.Width);
        icons.Images.Clear();
        Assert.Empty(icons.Images);
    }

    [Fact]
    public void AddCopy_ReturnsTheNewIndex()
    {
        using var icons = new ImageList { ImageSize = new Size(16, 16), ColorDepth = ColorDepth.Depth32Bit };

        CompanionAppsPage.AddCopy(icons, new Bitmap(16, 16));

        Assert.Equal(1, CompanionAppsPage.AddCopy(icons, new Bitmap(16, 16)));
    }
}
