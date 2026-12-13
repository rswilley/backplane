using System.Xml.Linq;

namespace Backplane.Architecture.Tests;

/// <summary>Finds the repository's projects on disk, starting from the test's output folder.</summary>
internal static class Repository
{
    public static DirectoryInfo Root { get; } = FindRoot();

    public static IReadOnlyList<FileInfo> SourceProjects { get; } =
        Root.GetDirectories("src")[0].GetFiles("*.csproj", SearchOption.AllDirectories);

    public static IReadOnlyList<FileInfo> AllProjects { get; } =
        Root.GetFiles("*.csproj", SearchOption.AllDirectories)
            .Where(f => !f.FullName.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .ToArray();

    public static IReadOnlyList<FileInfo> ModuleProjects =>
        SourceProjects.Where(p => p.Directory!.Parent!.Name == "Modules").ToArray();

    public static string NameOf(FileInfo project) => Path.GetFileNameWithoutExtension(project.Name);

    /// <summary>The names of the repo projects that a project references.</summary>
    public static IReadOnlyList<string> ProjectReferencesOf(FileInfo project) =>
        XDocument.Load(project.FullName)
            .Descendants("ProjectReference")
            .Select(r => Path.GetFileNameWithoutExtension(r.Attribute("Include")!.Value.Replace('\\', '/')))
            .ToArray();

    /// <summary>The names of the NuGet packages that a project references.</summary>
    public static IReadOnlyList<string> PackageReferencesOf(FileInfo project) =>
        XDocument.Load(project.FullName)
            .Descendants("PackageReference")
            .Select(r => r.Attribute("Include")?.Value ?? r.Attribute("Update")?.Value ?? string.Empty)
            .ToArray();

    /// <summary>The values of an MSBuild property wherever a project sets it.</summary>
    public static IReadOnlyList<string> PropertyValuesOf(FileInfo project, string property) =>
        XDocument.Load(project.FullName)
            .Descendants(property)
            .Select(e => e.Value.Trim())
            .ToArray();

    private static DirectoryInfo FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Backplane.slnx")))
        {
            directory = directory.Parent;
        }

        return directory ?? throw new InvalidOperationException("Backplane.slnx not found above " + AppContext.BaseDirectory);
    }
}
