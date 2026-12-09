namespace ed_min_launcher_gui;

/// <summary>Builds a companion app's argument list for one launch, filling in the folder tokens.</summary>
internal static class CompanionArgs
{
    public const string GameDirToken = "{gameDir}";
    public const string ProductDirToken = "{productDir}";

    /// <summary>
    /// <see cref="TryBuild"/> for a launch of <paramref name="profile"/> (null: no profile, so no product folder). The product
    /// folder is <see cref="ProductFolder.Resolve"/>; when the app uses <c>{productDir}</c> and that folder doesn't exist (a
    /// wrong override), the app is skipped.
    /// </summary>
    public static bool TryBuildFor(CompanionApp app, string? gameDir, Profile? profile, out List<string> args, out string skipReason)
    {
        string? productDir = profile == null ? null : ProductFolder.Resolve(profile.ProductDir, gameDir, profile.Product);
        if (productDir != null && !Directory.Exists(productDir) && app.Args.Contains(ProductDirToken, StringComparison.Ordinal))
        {
            args = [];
            skipReason = "the product folder doesn't exist: " + productDir + " (check the profile)";
            return false;
        }

        return TryBuild(app, gameDir, productDir, out args, out skipReason);
    }

    /// <summary>
    /// Splits <see cref="CompanionApp.Args"/> like <see cref="LaunchArgs.SplitExtra"/>, then replaces the tokens inside each
    /// argument, so a folder with spaces stays one argument. Tokens are case-sensitive; other <c>{...}</c> text is kept.
    /// </summary>
    /// <param name="productDir">From <see cref="ProductFolder.Resolve"/>; null = not found.</param>
    /// <returns>false, with <paramref name="skipReason"/> set, when a token the app uses has no value.</returns>
    public static bool TryBuild(CompanionApp app, string? gameDir, string? productDir, out List<string> args, out string skipReason)
    {
        args = LaunchArgs.SplitExtra(app.Args);
        skipReason = "";
        bool usesGameDir = args.Any(a => a.Contains(GameDirToken, StringComparison.Ordinal));
        bool usesProductDir = args.Any(a => a.Contains(ProductDirToken, StringComparison.Ordinal));

        if (usesGameDir && string.IsNullOrWhiteSpace(gameDir))
        {
            skipReason = "its arguments use " + GameDirToken + " and the game folder isn't set";
        }
        else if (usesProductDir && string.IsNullOrWhiteSpace(productDir))
        {
            skipReason = "its arguments use " + ProductDirToken + " and no product folder was found (set one in the profile)";
        }

        if (skipReason.Length > 0)
        {
            args = [];
            return false;
        }

        string game = gameDir?.Trim() ?? "";
        string product = productDir?.Trim() ?? "";
        args = [.. args.Select(a => a.Replace(GameDirToken, game, StringComparison.Ordinal)
            .Replace(ProductDirToken, product, StringComparison.Ordinal))];
        return true;
    }
}
