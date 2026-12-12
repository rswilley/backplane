using System.Collections.Concurrent;

namespace Backplane.Host.Tests.Support;

internal static class DashboardFiles
{
    private static readonly ConcurrentBag<string> _directories = [];

    static DashboardFiles() => AppDomain.CurrentDomain.ProcessExit += (_, _) => DeleteAll();

    public static string Write(string yaml)
    {
        var directory = Directory.CreateTempSubdirectory("backplane-tests");
        _directories.Add(directory.FullName);
        var path = Path.Combine(directory.FullName, "dashboard.yml");
        File.WriteAllText(path, yaml);
        return path;
    }

    private static void DeleteAll()
    {
        foreach (var directory in _directories)
        {
            try
            {
                Directory.Delete(directory, recursive: true);
            }
            catch (IOException)
            {
                // Best effort: a leftover temp folder must not fail the test run.
            }
        }
    }
}
