namespace StashMed;

/// <summary>Where the app keeps its files. Declared once so backup and catalog code agree.</summary>
public static class AppPaths
{
    /// <summary>The encrypted user database.</summary>
    public static string UserDatabase => Path.Combine(FileSystem.AppDataDirectory, @"stashmed.db3");

    /// <summary>The installed product catalog.</summary>
    public static string CatalogDatabase => Path.Combine(FileSystem.AppDataDirectory, @"catalog.db3");
}
