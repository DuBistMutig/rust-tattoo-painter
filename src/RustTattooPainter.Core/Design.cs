using System.Text.Json;
using System.Text.Json.Serialization;

namespace RustTattooPainter.Core;

public sealed class Design
{
    public string? ImagePath { get; set; }
    public PaintMode Mode { get; set; } = PaintMode.Color;
    public int RowSpacing { get; set; } = 2;
    public double LineArtThreshold { get; set; } = 0.62;
    public double WhiteCutoff { get; set; } = 0.93;

    public int PlacementX { get; set; }
    public int PlacementY { get; set; }
    public int PlacementWidth { get; set; }
    public int PlacementHeight { get; set; }
    public double RotationDegrees { get; set; }

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static Design Load(string path)
    {
        string json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<Design>(json, SerializerOptions)
               ?? throw new InvalidDataException("Design file is empty or invalid.");
    }

    public void Save(string path)
    {
        string json = JsonSerializer.Serialize(this, SerializerOptions);
        File.WriteAllText(path, json);
    }
}
