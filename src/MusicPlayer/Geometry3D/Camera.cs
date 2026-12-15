using System.Numerics;

namespace MusicPlayer.Geometry3D;

/// <summary>
/// PERSONA 3. Camara con proyeccion en perspectiva: lo lejano se ve mas pequeno.
/// El ojo esta en (0, 0, -Distance) y mira hacia +Z; el plano de proyeccion es z = 0.
/// </summary>
public sealed class Camera
{
    /// <summary>Distancia del ojo al plano de proyeccion.</summary>
    public float Distance { get; set; } = 4f;
    /// <summary>Cuantos pixeles mide una unidad del mundo en pantalla.</summary>
    public float Zoom { get; set; } = 200f;
    /// <summary>Profundidad minima visible, medida desde el ojo. Debe ser mayor que cero.</summary>
    public float NearPlane { get; set; } = 0.1f;

    /// <summary>
    /// Lleva un punto 3D a coordenadas de pantalla (origen en el centro del canvas).
    /// Usa el mismo Zoom en los dos ejes, asi que la imagen no se deforma al cambiar el tamano.
    /// </summary>
    public Vector2 Project(Vector3 p, int canvasWidth, int canvasHeight)
    {
        // Tan cerca del ojo (o detras) no hay proyeccion valida: se limita la profundidad
        // para no dividir para cero. Las aristas se cortan antes con ClipNear.
        float depth = Math.Max(p.Z + Distance, NearPlane);
        float perspective = Distance / depth;
        return new Vector2(
            canvasWidth / 2f + p.X * perspective * Zoom,
            canvasHeight / 2f - p.Y * perspective * Zoom);   // en pantalla la Y crece hacia abajo
    }

    /// <summary>Corta el segmento a-b con el plano cercano. Devuelve false si todo queda detras.</summary>
    public bool ClipNear(ref Vector3 a, ref Vector3 b)
    {
        float nearZ = NearPlane - Distance;
        bool aHidden = a.Z < nearZ, bHidden = b.Z < nearZ;
        if (aHidden && bHidden) return false;
        if (aHidden) a = CrossNear(b, a, nearZ);
        else if (bHidden) b = CrossNear(a, b, nearZ);
        return true;
    }

    private static Vector3 CrossNear(Vector3 visible, Vector3 hidden, float nearZ)
    {
        float t = (nearZ - visible.Z) / (hidden.Z - visible.Z);
        Vector3 p = visible + (hidden - visible) * t;
        p.Z = nearZ;
        return p;
    }
}
