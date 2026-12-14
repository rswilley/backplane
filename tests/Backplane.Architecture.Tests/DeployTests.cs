using System.Diagnostics;

namespace Backplane.Architecture.Tests;

/// <summary>The Compose example in deploy/ must stay valid and keep secrets and hostnames out of committed files.</summary>
public sealed class DeployTests
{
    private static string Read(string name) => File.ReadAllText(Path.Combine(Repository.Root.FullName, "deploy", name));

    [Fact]
    public void EnvExample_ListsEveryVariableThatComposeRequires()
    {
        var compose = Read("compose.yml");
        var example = Read(".env.example");

        var used = System.Text.RegularExpressions.Regex.Matches(compose, @"\$\{(BACKPLANE_[A-Z_]+)")
            .Select(m => m.Groups[1].Value)
            .Distinct();

        foreach (var variable in used)
        {
            Assert.Contains($"{variable}=", example, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Compose_PublishesPortsOnlyForCaddy()
    {
        var compose = Read("compose.yml");

        Assert.Single(System.Text.RegularExpressions.Regex.Matches(compose, @"^\s+ports:", System.Text.RegularExpressions.RegexOptions.Multiline));
        Assert.True(compose.IndexOf("caddy:", StringComparison.Ordinal) < compose.IndexOf("ports:", StringComparison.Ordinal));
    }

    [Fact]
    public void Caddyfile_TakesTheDomainFromTheEnvironment()
    {
        Assert.Contains("{$BACKPLANE_DOMAIN}", Read("Caddyfile"), StringComparison.Ordinal);
    }

    [Fact]
    public void DotEnv_IsGitIgnored()
    {
        var ignore = File.ReadAllLines(Path.Combine(Repository.Root.FullName, ".gitignore"));

        Assert.Contains(".env", ignore.Select(l => l.Trim()));
    }

    [Fact]
    [Trait("Category", "Integration")]
    public async Task Compose_IsValid_WithEnvExample()
    {
        var deploy = Path.Combine(Repository.Root.FullName, "deploy");
        var dashboard = Path.Combine(deploy, "backplane.yml");
        var createdDashboard = !File.Exists(dashboard);
        if (createdDashboard)
        {
            File.WriteAllText(dashboard, "pages: []\n");
        }

        try
        {
            var start = new ProcessStartInfo("docker", ["compose", "--env-file", ".env.example", "config", "--quiet"])
            {
                WorkingDirectory = deploy,
                RedirectStandardError = true,
                RedirectStandardOutput = true,
            };
            using var process = Process.Start(start)!;
            var error = await process.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
            await process.WaitForExitAsync(TestContext.Current.CancellationToken);

            Assert.True(process.ExitCode == 0, error);
        }
        finally
        {
            if (createdDashboard)
            {
                File.Delete(dashboard);
            }
        }
    }
}
