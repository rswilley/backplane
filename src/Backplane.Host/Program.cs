using System.Reflection;
using Backplane.Host.Components;
using Backplane.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();
app.MapDefaultEndpoints();
app.MapGet("/version", () =>
{
    var informationalVersion = typeof(Program).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0";
    var commitSeparator = informationalVersion.IndexOf('+', StringComparison.Ordinal);
    var version = commitSeparator >= 0 ? informationalVersion[..commitSeparator] : informationalVersion;

    return Results.Ok(new { version });
});

await app.RunAsync();
