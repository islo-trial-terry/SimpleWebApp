var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks();

var app = builder.Build();

// Serve every wwwroot/<path>.html page at its extensionless /<path> URL without a redirect,
// at any folder depth, as GitHub Pages does. Paths ending in "/" are left alone, so a page is
// never served at a URL where its relative links (css/site.css, ./) would resolve elsewhere.
var webRoot = app.Environment.WebRootFileProvider;
app.Use((context, next) =>
{
    var path = context.Request.Path.Value;
    if (path is { Length: > 1 } && !path.EndsWith('/') && !Path.HasExtension(path)
        && webRoot.GetFileInfo(path + ".html").Exists)
    {
        context.Request.Path = new PathString(path + ".html");
    }

    return next(context);
});
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapHealthChecks("/health");

app.Run();

public partial class Program { }
