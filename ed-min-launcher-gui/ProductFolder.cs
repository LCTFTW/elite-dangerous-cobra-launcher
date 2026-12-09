namespace ed_min_launcher_gui;

/// <summary>
/// Finds a product's folder (the one with <c>EliteDangerous64.exe</c>) for the <c>{productDir}</c> token. min-ed-launcher
/// takes it from Frontier's product list, which the GUI can't read, so this looks for the known names on disk
/// (decision "Product folder: detect, with an override"). Read-only.
/// </summary>
internal static class ProductFolder
{
    public const string ProductsFolder = "Products";

    /// <summary>Folder names under <c>Products</c> to try for <paramref name="product"/>, in order. Empty for unknown products.</summary>
    public static IReadOnlyList<string> KnownNames(string? product) => product?.ToLowerInvariant() switch
    {
        // The 4.0 client is shared by Odyssey and Horizons 4.0. Steam/Epic name first, then Frontier SKUs.
        "edo" or "edh4" => ["elite-dangerous-odyssey-64", "FORC-FDEV-DO-1000", "FORC-FDEV-DO-38-IN-40"],
        "edh" => ["elite-dangerous-64", "FORC-FDEV-D-1010"],
        _ => [],
    };

    /// <summary>The profile's override when set (even if it doesn't exist: the user chose it), else <see cref="Detect"/>.</summary>
    public static string? Resolve(string? overrideDir, string? gameDir, string? product) =>
        string.IsNullOrWhiteSpace(overrideDir) ? Detect(gameDir, product) : overrideDir.Trim();

    /// <summary>
    /// For each known name in order: a <c>&lt;name&gt;.rdr</c> redirect's first listed folder that exists, else the folder
    /// <c>&lt;name&gt;</c> if it exists. The first hit wins; null if nothing matches or <paramref name="gameDir"/> is blank.
    /// </summary>
    public static string? Detect(string? gameDir, string? product)
    {
        if (string.IsNullOrWhiteSpace(gameDir))
        {
            return null;
        }

        string productsDir = Path.Combine(gameDir.Trim(), ProductsFolder);
        foreach (string name in KnownNames(product))
        {
            string? redirected = FromRedirect(productsDir, Path.Combine(productsDir, name + ".rdr"));
            if (redirected != null)
            {
                return redirected;
            }

            string dir = Path.Combine(productsDir, name);
            if (Directory.Exists(dir))
            {
                return dir;
            }
        }

        return null;
    }

    /// <summary>The first line of the redirect file that names an existing folder (relative lines are under <c>Products</c>).</summary>
    private static string? FromRedirect(string productsDir, string rdrPath)
    {
        string[] lines;
        try
        {
            if (!File.Exists(rdrPath))
            {
                return null;
            }

            lines = File.ReadAllLines(rdrPath);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }

        foreach (string line in lines)
        {
            string target = line.Trim();
            if (target.Length == 0)
            {
                continue;
            }

            try
            {
                string full = Path.GetFullPath(Path.Combine(productsDir, target));
                if (Directory.Exists(full))
                {
                    return full;
                }
            }
            catch (Exception e) when (e is ArgumentException or NotSupportedException or PathTooLongException)
            {
                // Not a usable path; try the next line.
            }
        }

        return null;
    }
}
