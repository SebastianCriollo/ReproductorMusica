using System.Numerics;

namespace MusicPlayer.Clipping;

/// <summary>
/// PERSONA 3. Ventana rectangular de recorte: lo que queda fuera de Bounds no se dibuja.
/// Cohen-Sutherland para lineas y Sutherland-Hodgman para poligonos.
/// </summary>
public sealed class ClipWindow
{
    // Codigos de region de Cohen-Sutherland (4 bits)
    private const int Inside = 0, Left = 1, Right = 2, Bottom = 4, Top = 8;

    public RectangleF Bounds { get; set; }

    public ClipWindow(RectangleF bounds) => Bounds = bounds;

    /// <summary>Recorta el segmento a-b. Devuelve false si queda totalmente fuera.</summary>
    public bool ClipLine(ref Vector2 a, ref Vector2 b)
    {
        // TODO Persona 3: Cohen-Sutherland. Calcular OutCode de cada extremo:
        // ambos 0 -> aceptar; AND != 0 -> rechazar; si no, mover el extremo de afuera al borde y repetir.
        throw new NotImplementedException();
    }

    /// <summary>Recorta un poligono contra los 4 bordes (Sutherland-Hodgman).</summary>
    public List<Vector2> ClipPolygon(IReadOnlyList<Vector2> polygon)
    {
        // TODO Persona 3: recortar contra cada borde (izq, der, abajo, arriba) por turnos,
        // aplicando los 4 casos dentro/fuera a cada arista.
        throw new NotImplementedException();
    }

    private int OutCode(Vector2 p)
    {
        // TODO Persona 3: combinar Left/Right/Bottom/Top segun donde cae p respecto a Bounds.
        throw new NotImplementedException();
    }
}
