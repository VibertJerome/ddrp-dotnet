namespace DDRP.UnitTests.Support;

/// <summary>Locates the source tree for tests that inspect repository files rather than build outputs.</summary>
public static class RepositoryPaths
{
    /// <summary>Solution file that marks the repository root.</summary>
    public const string SolutionFileName = "DDRP.slnx";

    /// <summary>Walks up from the test output directory to the folder holding <see cref="SolutionFileName"/>.</summary>
    /// <returns>The absolute path of the repository root.</returns>
    /// <exception cref="DirectoryNotFoundException">No parent folder holds the solution file.</exception>
    public static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, SolutionFileName)))
                return directory.FullName;
        throw new DirectoryNotFoundException($"{SolutionFileName} was not found above the test output directory.");
    }
}
