namespace Fip.Strive.Application.UnitTests.Fixtures;

/// <summary>
/// Finds the repository's own files from a test assembly, by walking up from the binaries until a
/// directory holding the expected folder turns up. Ugly, and the alternative — copying the seed
/// corpus into the output on every build — would put a second copy of real export files on disk
/// and let them drift.
/// </summary>
public static class RepositoryFiles
{
    /// <summary>The seed corpus: real vendor exports, committed so classification can be checked
    /// against files nobody wrote for the test.</summary>
    public static string TestData { get; } = Locate("testdata");

    public static IReadOnlyList<string> Under(string relativePath) =>
        Directory
            .EnumerateFiles(Path.Combine(TestData, relativePath), "*", SearchOption.AllDirectories)
            .Order(StringComparer.Ordinal)
            .ToList();

    private static string Locate(string folder)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, folder);

            if (Directory.Exists(candidate))
                return candidate;

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException(
            $"No '{folder}' directory above {AppContext.BaseDirectory}. The tests that read the "
                + "seed corpus have to run from inside the repository."
        );
    }
}
