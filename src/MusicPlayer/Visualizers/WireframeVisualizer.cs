using System.Numerics;
using MusicPlayer.Core;
using MusicPlayer.Geometry3D;
using MusicPlayer.Raster;

namespace MusicPlayer.Visualizers;

/// <summary>
/// PERSONA 3. Cubo de alambre en perspectiva que gira y pulsa con los graves, con un cubo interior
/// en sentido contrario, ecos y una reticula que avanza hacia la camara.
/// Bass = pulsacion, Mid = velocidad de giro, Treble = cubo interior y vertices, Rms = intensidad.
/// </summary>
public sealed class WireframeVisualizer : IVisualizer
{
    private const int Echoes = 3;
    private const float GridHalfWidth = 9, GridNear = -6, GridFar = 12, GridHeight = 2.3f;

    public string Name => "Cubo 3D";

    private readonly SmoothedAudio _audio = new();
    private readonly AudioPulseTracker _pulse = new();
    private readonly WireframeModel _cube = WireframeModel.Cube();
    private readonly WireframeModel _grid = BuildGrid();
    private readonly Camera _camera = new() { Distance = 5 };
    private readonly Circle _node = new();
    private float _angleX = 0.45f, _angleY = 0.6f, _angleZ, _scroll;

    public void Render(PixelCanvas canvas, AudioFeatures audio, VisualSettings settings, double dt)
    {
        canvas.Clear(settings.Background);
        if (canvas.Width < 4 || canvas.Height < 4) return;

        float seconds = SmoothedAudio.SafeSeconds(dt);
        _audio.Update(audio, seconds);
        _pulse.Update(audio, seconds);
        Advance(seconds);

        _camera.Zoom = Math.Min(canvas.Width, canvas.Height) * 0.19f;   // se adapta al tamano de la ventana
        DrawGrid(canvas, settings);
        DrawCubes(canvas, settings);
    }

    /// <summary>Giro en los tres ejes: Mid acelera y cada golpe de graves da un empujon breve.</summary>
    private void Advance(float seconds)
    {
        float speed = _audio.Motion * (0.35f + 0.8f * _audio.Mid + 0.9f * _pulse.Impact);
        _angleY = (_angleY + seconds * speed) % MathF.Tau;
        _angleX = (_angleX + seconds * speed * 0.6f) % MathF.Tau;
        _angleZ = (_angleZ + seconds * speed * 0.25f) % MathF.Tau;
        _scroll = (_scroll + seconds * speed * 1.5f) % 1;   // la reticula se repite cada unidad
    }

    private void DrawCubes(PixelCanvas canvas, VisualSettings s)
    {
        float glow = _audio.Glow;
        float size = 0.95f + 0.22f * _audio.Bass + 0.35f * _pulse.Drive;

        // Ecos: el mismo cubo mas grande, algo atrasado y tenue; los graves los separan.
        for (int echo = Echoes; echo >= 1; echo--)
        {
            float lag = echo * 0.09f;
            float echoSize = size * (1 + echo * (0.04f + 0.13f * _pulse.Drive));
            Color tint = ColorMix.Blend(s.Background, s.Secondary, glow * 0.36f / echo);
            _cube.Draw(canvas, Rotation(-lag) * Matrix4.Scale(echoSize, echoSize, echoSize), _camera, tint);
        }

        // Cubo interior en contrarrotacion
        float inner = size * (0.42f + 0.16f * _audio.Treble);
        Matrix4 innerMatrix = Matrix4.RotationY(-_angleY) * Matrix4.RotationX(_angleX)
            * Matrix4.RotationZ(-_angleZ) * Matrix4.Scale(inner, inner, inner);
        DrawThick(canvas, innerMatrix, z => Shade(s.Background, s.Secondary, s.Secondary, z, glow));

        // Cubo principal: escala, luego rotacion
        Matrix4 main = Rotation(0) * Matrix4.Scale(size, size, size);
        DrawThick(canvas, main, z => Shade(s.Background, s.Primary, s.Secondary, z, glow));
        DrawNodes(canvas, main, s, glow);
    }

    private Matrix4 Rotation(float lag) => Matrix4.RotationY(_angleY + lag)
        * Matrix4.RotationX(_angleX + lag * 0.6f) * Matrix4.RotationZ(_angleZ + lag * 0.25f);

    /// <summary>Repite el modelo desplazado un pixel en X e Y para engrosar el trazo.</summary>
    private void DrawThick(PixelCanvas canvas, Matrix4 transform, Func<float, Color> shade)
    {
        float pixel = 1 / _camera.Zoom;
        _cube.Draw(canvas, transform, _camera, shade);
        _cube.Draw(canvas, Matrix4.Translation(pixel, 0, 0) * transform, _camera, shade);
        _cube.Draw(canvas, Matrix4.Translation(0, pixel, 0) * transform, _camera, shade);
    }

    /// <summary>Lo cercano usa el color "near" y lo lejano se acerca a "far" y se atenua.</summary>
    private static Color Shade(Color background, Color near, Color far, float z, float glow)
    {
        float depth = Math.Clamp((z + 1.5f) / 3, 0, 1);
        return ColorMix.Blend(background, ColorMix.Blend(near, far, depth), glow * (1 - 0.45f * depth));
    }

    private void DrawNodes(PixelCanvas canvas, Matrix4 transform, VisualSettings s, float glow)
    {
        int radius = 1 + (int)(Math.Min(canvas.Width, canvas.Height) * (0.004f + 0.014f * _audio.Treble));
        foreach (Vector3 vertex in _cube.Vertices)
        {
            Vector3 world = transform.Transform(vertex);
            Vector2 p = _camera.Project(world, canvas.Width, canvas.Height);
            _node.Center = new Point((int)MathF.Round(p.X), (int)MathF.Round(p.Y));
            _node.Radius = radius;
            _node.Color = Shade(s.Background, s.Primary, s.Secondary, world.Z, glow);
            _node.Draw(canvas);
        }
    }

    /// <summary>Suelo y techo. Parte de la reticula queda detras de la camara y la corta el plano cercano.</summary>
    private void DrawGrid(PixelCanvas canvas, VisualSettings s)
    {
        float strength = _audio.Glow * (0.28f + 0.35f * _pulse.Drive);
        Color Fog(float z) => ColorMix.Blend(s.Background, s.Secondary,
            strength * (1 - (z - GridNear) / (GridFar - GridNear)));
        _grid.Draw(canvas, Matrix4.Translation(0, -GridHeight, -_scroll), _camera, Fog);
        _grid.Draw(canvas, Matrix4.Translation(0, GridHeight, -_scroll), _camera, Fog);
    }

    /// <summary>Reticula plana (y = 0) de celdas de lado 1, con aristas cortas para poder atenuarlas por tramo.</summary>
    private static WireframeModel BuildGrid()
    {
        var vertices = new List<Vector3>();
        var edges = new List<(int, int)>();
        void Add(Vector3 a, Vector3 b)
        {
            vertices.Add(a);
            vertices.Add(b);
            edges.Add((vertices.Count - 2, vertices.Count - 1));
        }
        for (float z = GridNear; z <= GridFar; z++)
        {
            Add(new(-GridHalfWidth, 0, z), new(GridHalfWidth, 0, z));
            if (z == GridFar) break;
            for (float x = -GridHalfWidth; x <= GridHalfWidth; x++) Add(new(x, 0, z), new(x, 0, z + 1));
        }
        return new WireframeModel { Vertices = vertices.ToArray(), Edges = edges.ToArray() };
    }
}
