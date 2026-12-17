using System.ComponentModel;
using System.Drawing;

namespace ed_min_launcher_gui.Tests;

/// <summary>The windows carry the Cobra Launcher icon with its own small drawings (v0.8.2, tools\build-icon.ps1).</summary>
public sealed class AppIconTests
{
    [Theory]
    [InlineData(typeof(MainForm))]
    [InlineData(typeof(AddCmdr))]
    [InlineData(typeof(EditProfile))]
    public void FormIcon_HasEverySize(Type form)
    {
        using var icon = (Icon)new ComponentResourceManager(form).GetObject("$this.Icon")!;

        using var stream = new MemoryStream();
        icon.Save(stream);
        byte[] ico = stream.ToArray();

        // ICONDIR: reserved, type 1, count; then 16 bytes per image, the first byte its width (0 = 256).
        int count = BitConverter.ToUInt16(ico, 4);
        int[] widths = Enumerable.Range(0, count).Select(i => ico[6 + 16 * i] == 0 ? 256 : ico[6 + 16 * i]).ToArray();
        Assert.Equal([16, 20, 24, 32, 40, 48, 64, 256], widths);
    }
}
