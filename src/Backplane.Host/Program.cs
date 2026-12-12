using System.Reflection;
using Backplane.Host;
using Backplane.Modules.Bookmarks;
using Backplane.Modules.Rss;
using Backplane.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddBackplane(backplane =>
{
    backplane.AddModule<BookmarksModule>();
    backplane.AddModule<RssModule>();
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.MapBackplane();
app.MapDefaultEndpoints();
app.MapGet("/version", () =>
{
    var informationalVersion = typeof(Program).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0";
    var version = VersionFormatter.StripBuildMetadata(informationalVersion);

    return Results.Ok(new { version });
});

await app.RunAsync();
