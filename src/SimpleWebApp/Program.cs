using Microsoft.AspNetCore.Rewrite;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks();

var app = builder.Build();

// Serve the About page at the extensionless /about path without a redirect.
app.UseRewriter(new RewriteOptions().AddRewrite("^about$", "about.html", skipRemainingRules: true));
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapHealthChecks("/health");

app.Run();

public partial class Program { }
