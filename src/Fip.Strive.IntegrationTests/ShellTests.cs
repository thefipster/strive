using System.Net;
using System.Text.Json;
using AwesomeAssertions;
using Fip.Strive.IntegrationTests.Fixtures;
using Fip.Strive.Web.Setup;

namespace Fip.Strive.IntegrationTests;

/// <summary>
/// The app boots end to end: migrations apply, the health endpoint reports, and every page of the
/// L0 surface renders inside the MudBlazor shell.
/// </summary>
[Collection(PostgresCollection.Name)]
public class ShellTests(PostgresFixture postgres) : IAsyncLifetime
{
    private string _dataDirectory = string.Empty;
    private StriveAppFactory _factory = null!;

    public async Task InitializeAsync()
    {
        _dataDirectory = Path.Combine(
            Path.GetTempPath(),
            "strive-tests",
            Guid.NewGuid().ToString("n")
        );

        _factory = new StriveAppFactory(await postgres.CreateDatabaseAsync(), _dataDirectory);
    }

    [Fact]
    public async Task Health_endpoint_reports_healthy()
    {
        var response = await _factory.CreateClient().GetAsync("/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/json");

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement.GetProperty("status").GetString().Should().Be("Healthy");
    }

    [Fact]
    public async Task Health_endpoint_reports_on_postgres_rather_than_on_nothing()
    {
        var response = await _factory.CreateClient().GetAsync("/health");

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        // The assertion above passes just as happily with no checks registered at all: an empty
        // report is Healthy by definition, which is exactly the state A2 found and fixed. This is
        // the one that would notice the registration being dropped.
        var checks = document
            .RootElement.GetProperty("results")
            .EnumerateArray()
            .Select(result => result.GetProperty("name").GetString())
            .ToList();

        checks.Should().Contain(CatalogHealthCheck.Name);
    }

    [Fact]
    public async Task Startup_creates_the_data_directory_layout()
    {
        // Force the host to build.
        _ = _factory.CreateClient();

        Directory.Exists(Path.Combine(_dataDirectory, "blobs")).Should().BeTrue();
        Directory.Exists(Path.Combine(_dataDirectory, "incoming")).Should().BeTrue();
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/import")]
    [InlineData("/packages")]
    [InlineData("/catalog")]
    [InlineData("/jobs")]
    [InlineData("/coverage")]
    [InlineData("/unknown")]
    public async Task Pages_render_inside_the_shell(string path)
    {
        var response = await _factory.CreateClient().GetAsync(path);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var html = await response.Content.ReadAsStringAsync();
        html.Should().Contain("mud-appbar", "the app bar must be part of the shell");
        html.Should().Contain("mud-drawer", "the nav menu drawer must be part of the shell");
    }

    [Fact]
    public async Task The_coverage_page_names_the_classifier_set_the_app_actually_composed()
    {
        // The registry is built from an assembly scan, so "every classifier is registered" is a
        // fact about the running app rather than about the source — and this is where a classifier
        // that fails to construct, or a set that silently came up empty, becomes visible.
        var html = await _factory.CreateClient().GetStringAsync("/coverage");

        // Asserted in two parts, and in ASCII: the separator between them is a middle dot, which
        // Blazor's encoder renders as a numeric character reference rather than as itself.
        html.Should().MatchRegex(@"[1-9][0-9]* classifiers");
        html.Should().MatchRegex(@"set [0-9a-f]{16}");
    }

    [Fact]
    public async Task Packages_page_says_so_when_nothing_is_imported()
    {
        var html = await _factory.CreateClient().GetStringAsync("/packages");

        html.Should().Contain("Nothing imported yet");
    }

    public async Task DisposeAsync()
    {
        await _factory.DisposeAsync();

        try
        {
            if (Directory.Exists(_dataDirectory))
                Directory.Delete(_dataDirectory, recursive: true);
        }
        catch (IOException)
        {
            // Temp debris only.
        }
    }
}
