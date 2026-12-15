using System.Numerics;

namespace MusicPlayer.Clipping;

/// <summary>
/// PERSONA 3. Ventana rectangular de recorte: lo que queda fuera de Bounds no se dibuja.
/// Cohen-Sutherland para lineas y Sutherland-Hodgman para poligonos.
/// Los bordes cuentan como interior. En coordenadas de pantalla Top es la Y menor y Bottom la mayor.
/// </summary>
public sealed class ClipWindow
{
    // Codigos de region de Cohen-Sutherland (4 bits)
    private const int Inside = 0, Left = 1, Right = 2, Bottom = 4, Top = 8;

    public RectangleF Bounds { get; set; }

    public ClipWindow(RectangleF bounds) => Bounds = bounds;

    /// <summary>Recorta el segmento a-b. Devuelve false si queda totalmente fuera (y no cambia a ni b).</summary>
    public bool ClipLine(ref Vector2 a, ref Vector2 b)
    {
        if (!IsFinite(a) || !IsFinite(b)) return false;

        Vector2 p = a, q = b;
        int codeP = OutCode(p), codeQ = OutCode(q);
        // Cada extremo cruza como maximo dos bordes: bastan 4 recortes y el ciclo siempre termina.
        for (int cut = 0; cut <= 4; cut++)
        {
            if ((codeP | codeQ) == Inside)   // aceptacion trivial: los dos dentro
            {
                a = p;
                b = q;
                return true;
            }
            if ((codeP & codeQ) != 0) return false;   // rechazo trivial: los dos del mismo lado

            // Se mueve al borde uno de los extremos que este afuera
            if (codeP != Inside)
            {
                p = Intersect(p, q, FirstEdge(codeP));
                codeP = OutCode(p);
            }
            else
            {
                q = Intersect(p, q, FirstEdge(codeQ));
                codeQ = OutCode(q);
            }
        }
        return false;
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
        int code = Inside;
        if (p.X < Bounds.Left) code |= Left;
        else if (p.X > Bounds.Right) code |= Right;
        if (p.Y < Bounds.Top) code |= Top;
        else if (p.Y > Bounds.Bottom) code |= Bottom;
        return code;
    }

    private static int FirstEdge(int code) =>
        (code & Left) != 0 ? Left : (code & Right) != 0 ? Right : (code & Bottom) != 0 ? Bottom : Top;

    /// <summary>
    /// Punto donde la recta a-b cruza un borde. Solo se llama cuando a y b estan en lados distintos
    /// de ese borde, por eso el denominador nunca es cero. Se usa double para no perder precision.
    /// </summary>
    private Vector2 Intersect(Vector2 a, Vector2 b, int edge)
    {
        double dx = (double)b.X - a.X, dy = (double)b.Y - a.Y;
        if (edge == Left || edge == Right)
        {
            float x = edge == Left ? Bounds.Left : Bounds.Right;
            return new Vector2(x, (float)(a.Y + dy * ((x - a.X) / dx)));
        }
        float y = edge == Top ? Bounds.Top : Bounds.Bottom;
        return new Vector2((float)(a.X + dx * ((y - a.Y) / dy)), y);
    }

    private static bool IsFinite(Vector2 p) => float.IsFinite(p.X) && float.IsFinite(p.Y);
}
