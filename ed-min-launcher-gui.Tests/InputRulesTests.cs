namespace ed_min_launcher_gui.Tests;

public sealed class InputRulesTests
{
    private static readonly string[] Taken = ["main", "Alt"];

    [Theory]
    [InlineData("Jameson", "jameson")]
    [InlineData("  Jameson ", " jameson2 ")]
    [InlineData("Two Words", "a.b-c_d")]
    public void Cmdr_Fine(string name, string alias) => Assert.Null(InputRules.Cmdr(name, alias, Taken));

    [Theory]
    [InlineData("", "x", "Enter the CMDR name.")]
    [InlineData("   ", "x", "Enter the CMDR name.")]
    [InlineData("Jameson", " ", "Enter an alias.")]
    [InlineData("Jameson", "my alias", "The alias can't contain spaces.")]
    [InlineData("Jameson", "tab\there", "The alias can't contain spaces.")]
    [InlineData("Jameson", ".", "The alias can't be . or ..")]
    [InlineData("Jameson", "..", "The alias can't be . or ..")]
    [InlineData("Jameson", "MAIN", "A CMDR with the alias 'MAIN' already exists.")]
    [InlineData("Jameson", " alt ", "A CMDR with the alias 'alt' already exists.")]
    public void Cmdr_Refused(string name, string alias, string message) => Assert.Equal(message, InputRules.Cmdr(name, alias, Taken));

    [Theory]
    [InlineData(@"a\b")]
    [InlineData("a/b")]
    [InlineData("a:b")]
    [InlineData("a*b")]
    [InlineData("a?b")]
    [InlineData("a\"b")]
    [InlineData("a<b")]
    [InlineData("a>b")]
    [InlineData("a|b")]
    public void Cmdr_AliasWithAFileNameCharacter_IsRefused(string alias) =>
        Assert.StartsWith("The alias can't contain any of these characters", InputRules.Cmdr("Jameson", alias, Taken));

    [Theory]
    // Unchanged aliases are fine, even ones a new CMDR couldn't have (a file edited by hand).
    [InlineData("Jameson", "main", "main", null)]
    [InlineData("Jameson", "my alias", "my alias", null)]
    [InlineData("", "main", "main", "Enter the CMDR name.")]
    [InlineData("Jameson", "ALT", "other", "A CMDR with the alias 'ALT' already exists.")]
    [InlineData("Jameson", "new alias", "other", "The alias can't contain spaces.")]
    public void Cmdr_Edited(string name, string alias, string current, string? message) =>
        Assert.Equal(message, InputRules.Cmdr(name, alias, Taken, current));

    [Theory]
    [InlineData("Main", null, new[] { "Alt" }, null)]
    [InlineData("", null, new string[0], "Enter a profile name.")]
    [InlineData("  ", "Main", new string[0], "Enter a profile name.")]
    [InlineData("alt", null, new[] { "Alt" }, "Another profile is already called 'alt'.")]
    [InlineData(" Alt ", "Main", new[] { "Alt" }, "Another profile is already called 'Alt'.")]
    // Unchanged names may stay duplicates (older files).
    [InlineData("Main", "Main", new[] { "Main" }, null)]
    [InlineData(" Main ", "Main", new[] { "main" }, null)]
    // A saved name with spaces around it (edited by hand) is unchanged when the dialog saves it trimmed.
    [InlineData("Main", "Main ", new[] { "main" }, null)]
    // A case-only rename is a change: it must not match another profile.
    [InlineData("MAIN", "Main", new[] { "main" }, "Another profile is already called 'MAIN'.")]
    public void ProfileName(string name, string? current, string[] others, string? message) =>
        Assert.Equal(message, InputRules.ProfileName(name, current, others));
}
