namespace ed_min_launcher_gui.Tests;

public sealed class ConsoleTextTests
{
    [Fact]
    public void TrimCut_NothingUpToMax()
    {
        Assert.Equal(0, ConsoleText.TrimCut("abc\ndef", 7, 3));
    }

    [Fact]
    public void TrimCut_AfterTheNextLineEnd_OrExactlyWithoutOne()
    {
        // 12 chars, keep 6: a cut at 6 would split "defg"; the next line end is at index 8.
        Assert.Equal(9, ConsoleText.TrimCut("abc\ndefg\nhij", 10, 6));
        Assert.Equal(6, ConsoleText.TrimCut("abcdefghijkl", 10, 6));
    }

    /// <summary>On a real read-only box with a handle, as the console is: such a box ignores a plain delete (v0.13.2).</summary>
    [Fact]
    public void Trim_DeletesFromAReadOnlyBox()
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                using var box = new RichTextBox { ReadOnly = true };
                box.CreateControl();
                box.AppendText("line1\nline2\nline3\n");

                Assert.Equal(6, ConsoleText.Trim(box, 14, 13));
                Assert.Equal("line2\nline3\n", box.Text);
                Assert.True(box.ReadOnly);
                Assert.Equal(0, ConsoleText.Trim(box, 14, 13));
            }
            catch (Exception ex)
            {
                error = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        Assert.Null(error);
    }

    [Theory]
    // A caret at the end stays at the end.
    [InlineData(10, 0, true, 0, 15, 15, 0)]
    [InlineData(10, 0, true, 4, 11, 11, 0)]
    // A selection keeps its text: unchanged without a cut, shifted by one.
    [InlineData(2, 3, false, 0, 15, 2, 3)]
    [InlineData(6, 3, false, 4, 11, 2, 3)]
    // A caret elsewhere stays where it was.
    [InlineData(2, 0, false, 0, 15, 2, 0)]
    // Cut in part: what's left stays selected.
    [InlineData(2, 5, false, 4, 11, 0, 3)]
    // Cut away entirely: a caret at the end.
    [InlineData(1, 2, false, 4, 11, 11, 0)]
    [InlineData(1, 3, false, 4, 11, 11, 0)]
    public void Selection(int start, int selected, bool atEnd, int cut, int length, int expectedStart, int expectedLength)
    {
        Assert.Equal((expectedStart, expectedLength), ConsoleText.Selection(start, selected, atEnd, cut, length));
    }
}
