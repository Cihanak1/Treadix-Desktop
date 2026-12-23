namespace Treadix.Infrastructure.Configuration;

public static class AppPaths
{
    public static string LocalDataRoot =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Treadix");

    public static string LogsDirectory => EnsureDir(Path.Combine(LocalDataRoot, "logs"));
    public static string BackupsDirectory => EnsureDir(Path.Combine(LocalDataRoot, "backups"));
    public static string TemplatesDirectory => EnsureDir(Path.Combine(LocalDataRoot, "templates"));
    public static string PreferencesFile => Path.Combine(EnsureDir(Path.Combine(LocalDataRoot, "config")), "user_preferences.json");
    public static string DemoDatabasePath => Path.Combine(EnsureDir(Path.Combine(LocalDataRoot, "data")), "treadix_demo.db");
    public static string RichAcademicDemoDatabasePath => Path.Combine(EnsureDir(Path.Combine(LocalDataRoot, "data")), "treadix_academic_demo_v2.db");

    private static string EnsureDir(string path)
    {
        Directory.CreateDirectory(path);
        return path;
    }
}
