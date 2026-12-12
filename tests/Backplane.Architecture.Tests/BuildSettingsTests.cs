namespace Backplane.Architecture.Tests;

/// <summary>
/// Build settings live in Directory.Build.props and Directory.Packages.props. These tests stop a project
/// from quietly opting out of them (docs/standards/csharp.md, "Suppressing a rule").
/// </summary>
public sealed class BuildSettingsTests
{
    [Theory]
    [InlineData("NoWarn")]
    [InlineData("TreatWarningsAsErrors")]
    [InlineData("WarningsNotAsErrors")]
    [InlineData("Nullable")]
    [InlineData("AnalysisLevel")]
    [InlineData("EnforceCodeStyleInBuild")]
    [InlineData("TargetFramework")]
    [InlineData("TargetFrameworks")]
    [InlineData("LangVersion")]
    public void Projects_DoNotOverrideSharedSetting(string property)
    {
        var overrides = Repository.AllProjects
            .Where(p => Repository.PropertyValuesOf(p, property).Count > 0)
            .Select(Repository.NameOf)
            .ToArray();

        Assert.Empty(overrides);
    }

    [Fact]
    public void PackageReferences_HaveNoVersion()
    {
        var pinned = Repository.AllProjects
            .SelectMany(p => System.Xml.Linq.XDocument.Load(p.FullName)
                .Descendants("PackageReference")
                .Where(r => r.Attribute("Version") is not null || r.Attribute("VersionOverride") is not null)
                .Select(r => $"{Repository.NameOf(p)}: {r.Attribute("Include")?.Value}"))
            .ToArray();

        Assert.Empty(pinned);
    }
}
