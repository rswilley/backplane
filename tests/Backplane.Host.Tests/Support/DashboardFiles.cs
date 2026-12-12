namespace Backplane.Host.Tests.Support;

internal static class DashboardFiles
{
    public static string Write(string yaml)
    {
        var directory = Directory.CreateTempSubdirectory("backplane-tests");
        var path = Path.Combine(directory.FullName, "dashboard.yml");
        File.WriteAllText(path, yaml);
        return path;
    }
}
