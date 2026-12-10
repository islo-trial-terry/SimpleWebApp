using System.Net;
using System.Text.RegularExpressions;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SimpleWebApp.SmokeTests;

/// <summary>
/// Checks that every page in wwwroot, including pages added later, uses the shared layout in
/// templates/page.html and loads the shared stylesheet from its real URL, both at / (Kestrel)
/// and under /SimpleWebApp/ (GitHub Pages). Pages are discovered on disk, not listed here.
/// </summary>
public sealed class SiteLayoutTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly Uri _localBase = new("http://localhost/");
    private static readonly Uri _pagesBase = new("https://islo-trial-terry.github.io/SimpleWebApp/");

    private readonly WebApplicationFactory<Program> _factory = factory;

    public static TheoryData<string> Pages => [.. Site.DiscoverRoutes(Site.WebRoot)];

    [Fact]
    public void Discovery_FindsTheKnownPages()
    {
        string[] routes = Site.DiscoverRoutes(Site.WebRoot);

        Assert.Contains("/", routes);
        Assert.Contains("/about", routes);
    }

    [Theory]
    [MemberData(nameof(Pages))]
    public async Task StaticPages_UseSharedLayoutAndStylesheet(string route)
    {
        await AssertUsesSharedLayoutAsync(_factory.CreateClient(), route);
    }

    [Theory]
    [MemberData(nameof(Pages))]
    public async Task StaticPages_HaveNoInlineStyles(string route)
    {
        using HttpResponseMessage response = await _factory.CreateClient().GetAsync(new Uri(route, UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        string body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("<style", body, StringComparison.Ordinal);
        Assert.DoesNotContain(" style=\"", body, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(Pages))]
    public async Task StaticPages_AreNotServedWithTrailingSlash(string route)
    {
        // A page's relative links (css/site.css, ./) would resolve one folder too deep at
        // "<route>/", so that URL must not serve the page. GitHub Pages also returns 404 there.
        if (route == "/")
        {
            return;
        }

        using HttpResponseMessage response = await _factory.CreateClient().GetAsync(new Uri(route + "/", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task NewNestedPage_FromTemplate_InheritsSharedLayout()
    {
        // Simulates "./build.sh new-page docs/getting-started ..." in a copy of wwwroot, then
        // checks the new page is routed and styled exactly like the existing pages.
        string webRoot = Path.Combine(Path.GetTempPath(), "simplewebapp-" + Guid.NewGuid().ToString("N"));
        try
        {
            CopyDirectory(Site.WebRoot, webRoot);
            string page = Site.RenderTemplate("Getting started", depth: 1);
            Directory.CreateDirectory(Path.Combine(webRoot, "docs"));
            await File.WriteAllTextAsync(Path.Combine(webRoot, "docs", "getting-started.html"), page);

            Assert.Contains("/docs/getting-started", Site.DiscoverRoutes(webRoot));
            using WebApplicationFactory<Program> withPage = _factory.WithWebHostBuilder(b => b.UseWebRoot(webRoot));
            await AssertUsesSharedLayoutAsync(withPage.CreateClient(), "/docs/getting-started");
        }
        finally
        {
            Directory.Delete(webRoot, recursive: true);
        }
    }

    private static async Task AssertUsesSharedLayoutAsync(HttpClient client, string route)
    {
        using HttpResponseMessage response = await client.GetAsync(new Uri(route, UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        string body = await response.Content.ReadAsStringAsync();
        int depth = route.Count(c => c == '/') - 1;
        string template = Site.RenderTemplate("unused", depth);

        // Same <head> basics, header (nav) and footer as the template, apart from aria-current.
        Assert.Contains("<html lang=\"en\">", body, StringComparison.Ordinal);
        Assert.Contains("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">", body, StringComparison.Ordinal);
        Assert.Equal(Block(template, "header"), Block(body, "header").Replace(" aria-current=\"page\"", "", StringComparison.Ordinal));
        Assert.Equal(Block(template, "footer"), Block(body, "footer"));
        Assert.True(Regex.Count(body, "aria-current=") <= 1, $"{route} marks more than one nav link as current");

        // Exactly one stylesheet, and it resolves to the shared file from this page's URL,
        // both locally and under the GitHub Pages repository subpath.
        string[] stylesheets = [.. Regex.Matches(body, "<link rel=\"stylesheet\" href=\"([^\"]+)\">").Select(m => m.Groups[1].Value)];
        string href = Assert.Single(stylesheets);
        Assert.Equal("/css/site.css", Resolve(_localBase, route, href).AbsolutePath);
        Assert.Equal("/SimpleWebApp/css/site.css", Resolve(_pagesBase, route, href).AbsolutePath);

        using HttpResponseMessage css = await client.GetAsync(new Uri(Resolve(_localBase, route, href).AbsolutePath, UriKind.Relative));
        Assert.Equal(HttpStatusCode.OK, css.StatusCode);
        Assert.Equal("text/css", css.Content.Headers.ContentType?.MediaType);
        Assert.Contains(".site-header", await css.Content.ReadAsStringAsync(), StringComparison.Ordinal);

        // Every nav link stays inside the site on both hosts and leads to a page.
        foreach (Match link in Regex.Matches(Block(body, "header"), "href=\"([^\"]+)\""))
        {
            string target = link.Groups[1].Value;
            Assert.StartsWith(_pagesBase.AbsolutePath, Resolve(_pagesBase, route, target).AbsolutePath, StringComparison.Ordinal);
            using HttpResponseMessage linked = await client.GetAsync(new Uri(Resolve(_localBase, route, target).AbsolutePath, UriKind.Relative));
            Assert.True(linked.StatusCode == HttpStatusCode.OK, $"{route}: nav link {target} returned {(int)linked.StatusCode}");
        }
    }

    private static Uri Resolve(Uri siteBase, string route, string href) =>
        new(new Uri(siteBase, route.TrimStart('/')), href);

    private static string Block(string html, string tag)
    {
        Match match = Regex.Match(html, $"<{tag} class=\"site-{tag}\">.*?</{tag}>", RegexOptions.Singleline);
        Assert.True(match.Success, $"missing <{tag} class=\"site-{tag}\">");
        return match.Value;
    }

    private static void CopyDirectory(string source, string destination)
    {
        foreach (string file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            string target = Path.Combine(destination, Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target);
        }
    }
}

/// <summary>Locates the site sources and renders templates/page.html like build.sh new-page.</summary>
internal static class Site
{
    public static string RepoRoot { get; } = FindRepoRoot();

    public static string WebRoot => Path.Combine(RepoRoot, "src", "SimpleWebApp", "wwwroot");

    /// <summary>Extensionless URL of every wwwroot/**/*.html page; index.html maps to its folder.</summary>
    public static string[] DiscoverRoutes(string webRoot) =>
        [.. Directory.EnumerateFiles(webRoot, "*.html", SearchOption.AllDirectories)
            .Select(file => "/" + Path.GetRelativePath(webRoot, file).Replace('\\', '/'))
            .Select(path => path.EndsWith("/index.html", StringComparison.Ordinal) ? path[..^"index.html".Length] : path[..^".html".Length])
            .Order(StringComparer.Ordinal)];

    public static string RenderTemplate(string title, int depth)
    {
        string root = string.Concat(Enumerable.Repeat("../", depth));
        return File.ReadAllText(Path.Combine(RepoRoot, "templates", "page.html"))
            .Replace("{{root}}", root, StringComparison.Ordinal)
            .Replace("{{home}}", depth == 0 ? "./" : root, StringComparison.Ordinal)
            .Replace("{{title}}", title, StringComparison.Ordinal);
    }

    private static string FindRepoRoot()
    {
        for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "global.json")) && Directory.Exists(Path.Combine(dir.FullName, "templates")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException("Could not find the repository root (global.json and templates/).");
    }
}
