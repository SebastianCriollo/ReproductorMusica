using System.Drawing.Drawing2D;
using NAudio.Wave;

namespace MusicPlayer.Audio;

/// <summary>
/// Datos de una cancion leidos de sus etiquetas (ID3 en MP3) con TagLibSharp:
/// titulo, artista, album y caratula incrustada (frame APIC).
/// Si el archivo no trae etiquetas se usa el nombre del archivo.
/// </summary>
public sealed class TrackInfo
{
    public required string Path { get; init; }
    public required string Title { get; init; }
    public required string Artist { get; init; }
    public required string Album { get; init; }
    public required TimeSpan Duration { get; init; }
    public bool HasCover { get; init; }

    /// <summary>Lee etiquetas y duracion. Lanza excepcion si el audio no se puede abrir.</summary>
    public static TrackInfo Load(string path)
    {
        TimeSpan duration;
        using (var r = new AudioFileReader(path)) duration = r.TotalTime;   // valida que NAudio lo pueda reproducir

        string? title = null, artist = null, album = null;
        bool hasCover = false;
        try
        {
            using var f = TagLib.File.Create(path);
            title = f.Tag.Title;
            artist = f.Tag.JoinedPerformers;
            album = f.Tag.Album;
            hasCover = f.Tag.Pictures.Length > 0;
        }
        catch { /* sin etiquetas legibles: se usan valores por defecto */ }

        return new TrackInfo
        {
            Path = path,
            Title = string.IsNullOrWhiteSpace(title) ? System.IO.Path.GetFileNameWithoutExtension(path) : title.Trim(),
            Artist = string.IsNullOrWhiteSpace(artist) ? "Artista desconocido" : artist.Trim(),
            Album = string.IsNullOrWhiteSpace(album) ? "-" : album.Trim(),
            Duration = duration,
            HasCover = hasCover,
        };
    }

    /// <summary>Caratula incrustada escalada a un cuadrado de 'size' px, o null si no tiene.</summary>
    public Image? LoadCover(int size)
    {
        if (!HasCover) return null;
        try
        {
            using var f = TagLib.File.Create(Path);
            // preferir la portada frontal si hay varias imagenes
            var pic = f.Tag.Pictures.FirstOrDefault(p => p.Type == TagLib.PictureType.FrontCover) ?? f.Tag.Pictures[0];
            using var ms = new MemoryStream(pic.Data.Data);
            using var src = Image.FromStream(ms);
            return SquareResize(src, size);
        }
        catch { return null; }   // imagen corrupta o formato no soportado
    }

    /// <summary>Recorta al centro para que quede cuadrada y la escala (asi la imagen no depende del stream).</summary>
    private static Bitmap SquareResize(Image src, int size)
    {
        int side = Math.Min(src.Width, src.Height);
        var crop = new Rectangle((src.Width - side) / 2, (src.Height - side) / 2, side, side);
        var bmp = new Bitmap(size, size);
        using var g = Graphics.FromImage(bmp);
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.DrawImage(src, new Rectangle(0, 0, size, size), crop, GraphicsUnit.Pixel);
        return bmp;
    }

    /// <summary>Imagen por defecto (fondo rojo del tema con una nota musical) para canciones sin caratula.</summary>
    public static Bitmap DefaultCover(int size)
    {
        var bmp = new Bitmap(size, size);
        using var g = Graphics.FromImage(bmp);
        using (var b = new LinearGradientBrush(new Rectangle(0, 0, size, size), Color.FromArgb(150, 10, 10), Color.FromArgb(40, 0, 0), 45f))
            g.FillRectangle(b, 0, 0, size, size);
        using var font = new Font("Segoe UI Symbol", size * 0.4f, GraphicsUnit.Pixel);
        TextRenderer.DrawText(g, "♫", font, new Rectangle(0, 0, size, size), Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        return bmp;
    }
}
