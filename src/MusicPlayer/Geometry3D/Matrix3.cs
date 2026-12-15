using System.Numerics;

namespace MusicPlayer.Geometry3D;

/// <summary>
/// PERSONA 3. Matriz 3x3 en coordenadas homogeneas para transformaciones 2D.
/// PROPIA: no usar System.Numerics.Matrix3x2; la multiplicacion se implementa a mano.
/// </summary>
public sealed class Matrix3
{
    private readonly float[,] _m = new float[3, 3];

    public float this[int row, int col]
    {
        get => _m[row, col];
        set => _m[row, col] = value;
    }

    public static Matrix3 Identity()
    {
        var r = new Matrix3();
        for (int i = 0; i < 3; i++) r[i, i] = 1;
        return r;
    }

    // Convencion: puntos como vectores columna, p' = M * p. La traslacion va en la ultima columna.

    /// <summary>Desplaza tx en X y ty en Y.</summary>
    public static Matrix3 Translation(float tx, float ty)
    {
        var r = Identity();
        r[0, 2] = tx;
        r[1, 2] = ty;
        return r;
    }

    /// <summary>Escala respecto al origen, con un factor por eje.</summary>
    public static Matrix3 Scale(float sx, float sy)
    {
        var r = Identity();
        r[0, 0] = sx;
        r[1, 1] = sy;
        return r;
    }

    /// <summary>
    /// Gira alrededor del origen llevando +X hacia +Y. Como en pantalla la Y crece hacia abajo,
    /// un angulo positivo se ve en sentido horario.
    /// </summary>
    public static Matrix3 Rotation(float radians)
    {
        float cos = MathF.Cos(radians), sin = MathF.Sin(radians);
        var r = Identity();
        r[0, 0] = cos; r[0, 1] = -sin;
        r[1, 0] = sin; r[1, 1] = cos;
        return r;
    }

    /// <summary>Composicion: (a * b) aplica primero b y luego a.</summary>
    public static Matrix3 operator *(Matrix3 a, Matrix3 b)
    {
        var r = new Matrix3();
        for (int row = 0; row < 3; row++)
            for (int col = 0; col < 3; col++)
            {
                // Fila de a por columna de b
                float sum = 0;
                for (int k = 0; k < 3; k++) sum += a[row, k] * b[k, col];
                r[row, col] = sum;
            }
        return r;
    }

    /// <summary>Aplica la matriz al punto (x, y, 1). La fila inferior es (0, 0, 1), asi que w sigue siendo 1.</summary>
    public Vector2 Transform(Vector2 p) => new(
        _m[0, 0] * p.X + _m[0, 1] * p.Y + _m[0, 2],
        _m[1, 0] * p.X + _m[1, 1] * p.Y + _m[1, 2]);
}
