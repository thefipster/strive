namespace Fip.Strive.Application.UnitTests.Fixtures;

/// <summary>
/// Finds the repository's own files from a test assembly, by walking up from the binaries until a
/// directory holding the expected folder turns up. Ugly, and the alternative — copying the seed
/// corpus into the output on every build — would put a second copy of real export files on disk
/// and let them drift.
/// </summary>
public static class RepositoryFiles
{
    private static readonly string? Located = Locate("testdata");

    /// <summary>
    /// Whether this checkout has the seed corpus at all.
    /// </summary>
    /// <remarks>
    /// <c>testdata/</c> is in <c>.gitignore</c> on purpose: it holds real exports of real health
    /// data, which is not something to publish for the sake of a test. So a clone has none of it,
    /// CI included, and the tests that read it are skipped there rather than failed — see
    /// <see cref="CorpusFactAttribute"/>. They are a local check against files nobody wrote for a
    /// test; the synthetic corpus next to them is what runs everywhere.
    /// </remarks>
    public static bool HasTestData => Located is not null;

    /// <summary>The seed corpus directory. Only ask for it behind <see cref="HasTestData"/>.</summary>
    public static string TestData =>
        Located
        ?? throw new DirectoryNotFoundException(
            $"No 'testdata' directory above {AppContext.BaseDirectory}. The seed corpus is not "
                + "committed, so a test that reads it has to be skipped when it is absent."
        );

    /// <summary>Every file under a corpus subdirectory, or nothing at all where there is no corpus.</summary>
    public static IReadOnlyList<string> Under(string relativePath) =>
        Located is null
            ? []
            : Directory
                .EnumerateFiles(
                    Path.Combine(Located, relativePath),
                    "*",
                    SearchOption.AllDirectories
                )
                .Order(StringComparer.Ordinal)
                .ToList();

    private static string? Locate(string folder)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, folder);

            if (Directory.Exists(candidate))
                return candidate;

            directory = directory.Parent;
        }

        return null;
    }
}
