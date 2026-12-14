using System.Numerics;

namespace MusicPlayer.Geometry3D;

/// <summary>PERSONA 3. Camara con proyeccion en perspectiva: lo lejano se ve mas pequeno.</summary>
public sealed class Camera
{
    /// <summary>Distancia del ojo al plano de proyeccion.</summary>
    public float Distance { get; set; } = 4f;
    /// <summary>Cuantos pixeles mide una unidad del mundo en pantalla.</summary>
    public float Zoom { get; set; } = 200f;

    /// <summary>Lleva un punto 3D a coordenadas de pantalla (origen en el centro del canvas).</summary>
    public Vector2 Project(Vector3 p, int canvasWidth, int canvasHeight)
    {
        // TODO Persona 3: x' = x * d / (z + d), y' = y * d / (z + d); luego escalar por Zoom
        // y centrar en (canvasWidth / 2, canvasHeight / 2). Ojo: en pantalla la Y crece hacia abajo.
        throw new NotImplementedException();
    }
}
