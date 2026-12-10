using System.Net;

using Microsoft.AspNetCore.Mvc.Testing;

namespace SimpleWebApp.SmokeTests;

public sealed class SmokeTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Health_ReturnsOk()
    {
        using HttpResponseMessage response = await _client.GetAsync(new Uri("/health", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Root_ServesHtmlPage()
    {
        using HttpResponseMessage response = await _client.GetAsync(new Uri("/", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        string body = await response.Content.ReadAsStringAsync();
        Assert.Contains("<title>SimpleWebApp</title>", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Root_LinksToAbout()
    {
        using HttpResponseMessage response = await _client.GetAsync(new Uri("/", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        string body = await response.Content.ReadAsStringAsync();
        Assert.Contains("href=\"about\"", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task About_ServesHtmlPage()
    {
        using HttpResponseMessage response = await _client.GetAsync(new Uri("/about", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("/about", response.RequestMessage!.RequestUri!.AbsolutePath);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        string body = await response.Content.ReadAsStringAsync();
        Assert.Contains("<title>About - Simple Web App</title>", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task About_IsMarkedAsPlaceholder()
    {
        using HttpResponseMessage response = await _client.GetAsync(new Uri("/about", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        string body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Placeholder content", body, StringComparison.Ordinal);
        Assert.Contains("name=\"viewport\"", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task About_HasAdditionalPlaceholderSections()
    {
        using HttpResponseMessage response = await _client.GetAsync(new Uri("/about", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        string body = await response.Content.ReadAsStringAsync();
        Assert.Contains("<section id=\"features\" class=\"placeholder\" data-placeholder=\"true\">", body, StringComparison.Ordinal);
        Assert.Contains("<h2>What SimpleWebApp does</h2>", body, StringComparison.Ordinal);
        Assert.Contains("<section id=\"contact\" class=\"placeholder\" data-placeholder=\"true\">", body, StringComparison.Ordinal);
        Assert.Contains("<h2>Get in touch</h2>", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task About_HasPlaceholderImage()
    {
        using HttpResponseMessage page = await _client.GetAsync(new Uri("/about", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        string body = await page.Content.ReadAsStringAsync();
        Assert.Contains("<img src=\"images/about-placeholder.svg\"", body, StringComparison.Ordinal);
        Assert.Contains("alt=\"Placeholder image\"", body, StringComparison.Ordinal);

        using HttpResponseMessage image = await _client.GetAsync(new Uri("/images/about-placeholder.svg", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, image.StatusCode);
        Assert.Equal("image/svg+xml", image.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task About_LinksToHome()
    {
        using HttpResponseMessage response = await _client.GetAsync(new Uri("/about", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        string body = await response.Content.ReadAsStringAsync();
        Assert.Contains("href=\"./\"", body, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/about")]
    public async Task StaticPages_HaveNoRootAbsoluteLinks(string path)
    {
        // GitHub Pages serves this project site under /SimpleWebApp/, so root-absolute
        // references would point outside the site.
        using HttpResponseMessage response = await _client.GetAsync(new Uri(path, UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        string body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("href=\"/", body, StringComparison.Ordinal);
        Assert.DoesNotContain("src=\"/", body, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/about")]
    public async Task StaticPages_LinkSharedStylesheet(string path)
    {
        using HttpResponseMessage response = await _client.GetAsync(new Uri(path, UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        string body = await response.Content.ReadAsStringAsync();
        Assert.Contains("<link rel=\"stylesheet\" href=\"css/site.css\">", body, StringComparison.Ordinal);
        Assert.Contains("<header class=\"site-header\">", body, StringComparison.Ordinal);
        Assert.Contains("<footer class=\"site-footer\">", body, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/about")]
    public async Task StaticPages_HaveNoInlineStyles(string path)
    {
        using HttpResponseMessage response = await _client.GetAsync(new Uri(path, UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        string body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("<style", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Stylesheet_IsServedAsCss()
    {
        using HttpResponseMessage response = await _client.GetAsync(new Uri("/css/site.css", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/css", response.Content.Headers.ContentType?.MediaType);
        string body = await response.Content.ReadAsStringAsync();
        Assert.Contains(".placeholder", body, StringComparison.Ordinal);
        Assert.Contains("prefers-color-scheme", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UnknownPath_Returns404()
    {
        using HttpResponseMessage response = await _client.GetAsync(new Uri("/does-not-exist", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
