using System.Drawing.Drawing2D;

namespace MusicPlayer.UI;

/// <summary>
/// Colores y fuentes de la interfaz. Los grises son fijos; los tonos de color salen del color
/// principal de la paleta elegida (Apply), asi toda la interfaz cambia junto con el visualizador.
/// Con la paleta "Dream" se obtienen los rojos del diseno de Figma.
/// </summary>
public static class Theme
{
    public static readonly Color Side = Color.FromArgb(18, 18, 18);
    public static readonly Color TextDim = Color.FromArgb(170, 170, 170);

    /// <summary>Color de acento: textos seleccionados, borde del buscador, barra de la cancion actual.</summary>
    public static Color Accent { get; private set; }
    /// <summary>Cuadros de iconos de los medidores.</summary>
    public static Color Card { get; private set; }
    /// <summary>Fila de la cancion que suena.</summary>
    public static Color Selected { get; private set; }
    public static Color GradTop { get; private set; }
    public static Color GradBottom { get; private set; }
    /// <summary>Fondo de la barra de reproduccion inferior.</summary>
    public static Color Bar { get; private set; }
    /// <summary>Parte vacia de las barras deslizantes y de los medidores.</summary>
    public static Color Track { get; private set; }
    public static Color MeterBack { get; private set; }
    public static Color ListBack { get; private set; }
    public static Color ListLine { get; private set; }
    public static Color ListHover { get; private set; }
    public static Color ListSelected { get; private set; }
    public static Color SearchFill { get; private set; }
    public static Color SearchBorder { get; private set; }

    static Theme() => Apply(Palette.All[0].Primary);

    /// <summary>
    /// Recalcula los tonos a partir de un color: se conserva su matiz (H) y se fija la luminosidad (L)
    /// de cada elemento. Si el color es gris (paleta "Mono") la interfaz queda en grises.
    /// </summary>
    public static void Apply(Color primary)
    {
        float hue = primary.GetHue();
        bool gray = primary.GetSaturation() < 0.1f;
        Color Tone(float s, float l) => FromHsl(hue, gray ? 0 : s, l);

        // el acento debe leerse sobre fondo oscuro: si el color elegido es muy oscuro se aclara
        Accent = primary.GetBrightness() < 0.5f ? FromHsl(hue, primary.GetSaturation(), 0.5f) : primary;
        Card = Tone(1f, 0.22f);
        Selected = Tone(1f, 0.196f);
        GradTop = Tone(1f, 0.18f);
        GradBottom = Tone(0.43f, 0.055f);
        Bar = Tone(0.45f, 0.07f);
        Track = Tone(0.43f, 0.41f);
        MeterBack = Tone(0.33f, 0.176f);
        ListBack = Tone(0.556f, 0.071f);
        ListLine = Tone(0.458f, 0.188f);
        ListHover = Tone(0.548f, 0.122f);
        ListSelected = Tone(0.571f, 0.165f);
        SearchFill = Tone(0.571f, 0.11f);
        SearchBorder = Tone(0.496f, 0.249f);
    }

    /// <summary>Conversion HSL -> RGB (h en grados, s y l entre 0 y 1).</summary>
    public static Color FromHsl(float h, float s, float l)
    {
        float c = (1 - Math.Abs(2 * l - 1)) * s;
        float hp = (h % 360 + 360) % 360 / 60f;
        float x = c * (1 - Math.Abs(hp % 2 - 1));
        (float r, float g, float b) = hp switch
        {
            < 1 => (c, x, 0f),
            < 2 => (x, c, 0f),
            < 3 => (0f, c, x),
            < 4 => (0f, x, c),
            < 5 => (x, 0f, c),
            _ => (c, 0f, x),
        };
        float m = l - c / 2;
        int To255(float v) => Math.Clamp((int)MathF.Round((v + m) * 255), 0, 255);
        return Color.FromArgb(To255(r), To255(g), To255(b));
    }

    public static Font F(float size, FontStyle s = FontStyle.Regular) => new("Segoe UI", size, s);

    /// <summary>Duracion como m:ss.</summary>
    public static string Time(TimeSpan t) => $"{(int)t.TotalMinutes}:{t.Seconds:00}";

    /// <summary>Rectangulo con esquinas redondeadas de radio 'rad'.</summary>
    public static GraphicsPath Rounded(Rectangle r, int rad)
    {
        rad = Math.Max(1, Math.Min(rad, Math.Min(r.Width, r.Height) / 2));
        var p = new GraphicsPath();
        p.AddArc(r.X, r.Y, rad * 2, rad * 2, 180, 90);
        p.AddArc(r.Right - rad * 2, r.Y, rad * 2, rad * 2, 270, 90);
        p.AddArc(r.Right - rad * 2, r.Bottom - rad * 2, rad * 2, rad * 2, 0, 90);
        p.AddArc(r.X, r.Bottom - rad * 2, rad * 2, rad * 2, 90, 90);
        p.CloseFigure();
        return p;
    }
}
