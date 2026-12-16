using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using RustTattooPainter.Core;

namespace RustTattooPainter.App;

internal sealed class Settings
{
    public PaintMode Mode { get; set; } = PaintMode.Color;
    public int RowSpacing { get; set; } = 2;
    public int PaceMilliseconds { get; set; } = 1;
    public double LineArtThreshold { get; set; } = 0.62;
    public double WhiteCutoff { get; set; } = 0.93;
    public string? LastImagePath { get; set; }
    public PaletteCalibrationData? Calibration { get; set; }
    public int DragStepPixels { get; set; } = 3;

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static Settings Load()
    {
        try
        {
            string path = FilePath;
            if (File.Exists(path))
            {
                string json = File.ReadAllText(path);
                Settings? settings = JsonSerializer.Deserialize<Settings>(json, SerializerOptions);
                if (settings is not null)
                {
                    return settings;
                }
            }
        }
        catch
        {
        }
        return new Settings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(DirectoryPath);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, SerializerOptions));
        }
        catch
        {
        }
    }

    private static string DirectoryPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "Rust Tattoo Painter");

    private static string FilePath => Path.Combine(DirectoryPath, "settings.json");}
