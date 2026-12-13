namespace Backplane.Architecture.Tests;

/// <summary>The dependency rules from docs/standards/architecture.md.</summary>
public sealed class DependencyRulesTests
{
    private const string Abstractions = "Backplane.Abstractions";

    [Fact]
    public void Abstractions_ReferencesNoOtherProject()
    {
        var project = Repository.SourceProjects.Single(p => Repository.NameOf(p) == Abstractions);

        Assert.Empty(Repository.ProjectReferencesOf(project));
    }

    [Fact]
    public void Modules_ReferenceOnlyAbstractions()
    {
        var violations = Repository.ModuleProjects
            .SelectMany(module => Repository.ProjectReferencesOf(module)
                .Where(reference => reference != Abstractions)
                .Select(reference => $"{Repository.NameOf(module)} -> {reference}"))
            .ToArray();

        Assert.Empty(violations);
    }

    [Fact]
    public void Modules_AreNamedAfterTheirFolder()
    {
        var misnamed = Repository.ModuleProjects
            .Where(p => !Repository.NameOf(p).StartsWith("Backplane.Modules.", StringComparison.Ordinal))
            .Select(Repository.NameOf)
            .ToArray();

        Assert.Empty(misnamed);
    }

    [Fact]
    public void OnlyTheHostAndTests_ReferenceModules()
    {
        var violations = Repository.SourceProjects
            .Where(p => Repository.NameOf(p) != "Backplane.Host")
            .SelectMany(project => Repository.ProjectReferencesOf(project)
                .Where(reference => reference.StartsWith("Backplane.Modules.", StringComparison.Ordinal))
                .Select(reference => $"{Repository.NameOf(project)} -> {reference}"))
            .ToArray();

        Assert.Empty(violations);
    }

    [Theory]
    [InlineData("ElementSql")]
    [InlineData("MySqlConnector")]
    public void Abstractions_DoesNotReferenceDataPackages(string package)
    {
        var project = Repository.SourceProjects.Single(p => Repository.NameOf(p) == Abstractions);

        var violations = Repository.PackageReferencesOf(project)
            .Where(name => name.StartsWith(package, StringComparison.OrdinalIgnoreCase))
            .ToArray();

        Assert.Empty(violations);
    }
}
