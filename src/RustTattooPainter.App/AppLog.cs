using System.IO;

namespace RustTattooPainter.App;

internal static class AppLog
{
    private static readonly object Sync = new();

    public static string DirectoryPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "Rust Tattoo Painter");

    public static string FilePath => Path.Combine(DirectoryPath, "rust-tattoo-painter.log");

    public static void Write(string message)
    {
        try
        {
            lock (Sync)
            {
                Directory.CreateDirectory(DirectoryPath);
                FileInfo info = new(FilePath);
                if (info.Exists && info.Length > 1_000_000)
                {
                    File.Move(FilePath, FilePath + ".old", overwrite: true);
                }
                File.AppendAllText(
                    FilePath,
                    $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] {message}{Environment.NewLine}");
            }
        }
        catch
        {
        }
    }
}
