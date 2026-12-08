namespace ed_min_launcher_gui.Tests;

public sealed class LoginPromptMatcherTests
{
    [Theory]
    [InlineData("Enter Frontier credentials\r\n")]
    [InlineData("Username (Email): ")]
    [InlineData("Password: ")]
    [InlineData("Enter verification code that was sent to j***@example.com\r\n")]
    public void EachPrompt_Matches(string chunk)
    {
        Assert.True(new LoginPromptMatcher().Feed(chunk));
    }

    [Fact]
    public void PromptWithoutNewline_Matches()
    {
        Assert.True(new LoginPromptMatcher().Feed("Username (Email):"));
    }

    [Fact]
    public void PromptSplitAcrossChunks_Matches()
    {
        var matcher = new LoginPromptMatcher();

        Assert.False(matcher.Feed("Userna"));
        Assert.False(matcher.Feed("me (Em"));
        Assert.True(matcher.Feed("ail): "));
    }

    [Fact]
    public void PromptAfterLogLineInSameChunk_Matches()
    {
        var matcher = new LoginPromptMatcher();

        Assert.True(matcher.Feed("[12:00:00 INF] Authenticating\r\nPassword: "));
    }

    [Fact]
    public void PromptLineCompletedInLaterChunk_Matches()
    {
        var matcher = new LoginPromptMatcher();

        Assert.False(matcher.Feed("[INF] Starting\r\nEnter Frontier"));
        Assert.True(matcher.Feed(" credentials\r\n[INF] next"));
    }

    [Fact]
    public void LeadingSpaces_Match()
    {
        Assert.True(new LoginPromptMatcher().Feed("   Password: "));
    }

    [Theory]
    [InlineData("[12:00:00 INF] Starting game\r\n")]
    [InlineData("Password reset not needed\r\n")]
    [InlineData("The Password: field is hidden\r\n")]
    [InlineData("username (email): ")]
    [InlineData("")]
    [InlineData("\r\n\r\n")]
    public void NonPrompts_DontMatch(string chunk)
    {
        Assert.False(new LoginPromptMatcher().Feed(chunk));
    }

    [Fact]
    public void CompletedNonPromptLine_DoesNotCarryOver()
    {
        var matcher = new LoginPromptMatcher();

        Assert.False(matcher.Feed("[INF] Pass"));
        Assert.False(matcher.Feed("\r\nword ok\r\n"));
    }
}
