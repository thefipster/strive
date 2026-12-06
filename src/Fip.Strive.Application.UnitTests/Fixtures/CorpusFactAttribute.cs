namespace Fip.Strive.Application.UnitTests.Fixtures;

/// <summary>
/// A fact that needs the seed corpus, skipped where the corpus is absent.
/// </summary>
/// <remarks>
/// <c>Skip</c> is set at discovery rather than asserted inside the test, because xunit 2 has no
/// way to skip from within one, and a corpus-less checkout — every clone, CI included — would
/// otherwise turn a test that cannot run into a test that failed. Skipped is the honest outcome:
/// the check did not happen here. See <see cref="RepositoryFiles.HasTestData"/>.
/// </remarks>
public sealed class CorpusFactAttribute : FactAttribute
{
    public CorpusFactAttribute()
    {
        if (!RepositoryFiles.HasTestData)
            Skip = Reason;
    }

    internal const string Reason =
        "The seed corpus is not in this checkout: testdata/ holds real exports and is "
        + "deliberately not committed.";
}

/// <inheritdoc cref="CorpusFactAttribute"/>
public sealed class CorpusTheoryAttribute : TheoryAttribute
{
    public CorpusTheoryAttribute()
    {
        if (!RepositoryFiles.HasTestData)
            Skip = CorpusFactAttribute.Reason;
    }
}
