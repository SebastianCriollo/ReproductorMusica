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

    /// <summary>
    /// Recorta un poligono contra los 4 bordes (Sutherland-Hodgman). Conserva el orden de los vertices.
    /// Devuelve una lista vacia si no queda area visible.
    /// </summary>
    public List<Vector2> ClipPolygon(IReadOnlyList<Vector2> polygon)
    {
        var result = new List<Vector2>(polygon);
        if (!result.TrueForAll(IsFinite)) return new List<Vector2>();

        // La salida de un borde es la entrada del siguiente
        foreach (int edge in new[] { Left, Right, Bottom, Top })
            result = ClipAgainstEdge(result, edge);
        return result.Count < 3 ? new List<Vector2>() : result;
    }

    /// <summary>Aplica los 4 casos dentro/fuera a cada arista (previous -> current).</summary>
    private List<Vector2> ClipAgainstEdge(List<Vector2> input, int edge)
    {
        var output = new List<Vector2>();
        for (int i = 0; i < input.Count; i++)
        {
            Vector2 previous = input[(i + input.Count - 1) % input.Count], current = input[i];
            bool previousInside = (OutCode(previous) & edge) == 0;
            bool currentInside = (OutCode(current) & edge) == 0;

            // Entra o sale: se agrega el cruce. Si ademas termina dentro: se agrega el vertice.
            if (previousInside != currentInside) AddVertex(output, Intersect(previous, current, edge));
            if (currentInside) AddVertex(output, current);
        }
        // El cierre tambien puede repetir el primer vertice
        if (output.Count > 1 && output[0] == output[^1]) output.RemoveAt(output.Count - 1);
        return output;
    }

    /// <summary>Evita vertices repetidos cuando el cruce coincide con un vertice que esta sobre el borde.</summary>
    private static void AddVertex(List<Vector2> output, Vector2 vertex)
    {
        if (output.Count == 0 || output[^1] != vertex) output.Add(vertex);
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
