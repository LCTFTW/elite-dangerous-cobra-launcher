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
