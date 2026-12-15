using System.Numerics;

namespace MusicPlayer.Geometry3D;

/// <summary>
/// PERSONA 3. Matriz 4x4 en coordenadas homogeneas para transformaciones 3D.
/// PROPIA: no usar System.Numerics.Matrix4x4; la multiplicacion se implementa a mano.
/// </summary>
public sealed class Matrix4
{
    private readonly float[,] _m = new float[4, 4];

    public float this[int row, int col]
    {
        get => _m[row, col];
        set => _m[row, col] = value;
    }

    public static Matrix4 Identity()
    {
        var r = new Matrix4();
        for (int i = 0; i < 4; i++) r[i, i] = 1;
        return r;
    }

    // Misma convencion que Matrix3: vectores columna, p' = M * p, traslacion en la ultima columna.
    // Los angulos van en radianes.

    /// <summary>Desplaza tx, ty y tz en cada eje.</summary>
    public static Matrix4 Translation(float tx, float ty, float tz)
    {
        var r = Identity();
        r[0, 3] = tx;
        r[1, 3] = ty;
        r[2, 3] = tz;
        return r;
    }

    /// <summary>Escala respecto al origen, con un factor por eje.</summary>
    public static Matrix4 Scale(float sx, float sy, float sz)
    {
        var r = Identity();
        r[0, 0] = sx;
        r[1, 1] = sy;
        r[2, 2] = sz;
        return r;
    }

    /// <summary>Gira alrededor del eje X (lleva +Y hacia +Z).</summary>
    public static Matrix4 RotationX(float radians)
    {
        float cos = MathF.Cos(radians), sin = MathF.Sin(radians);
        var r = Identity();
        r[1, 1] = cos; r[1, 2] = -sin;
        r[2, 1] = sin; r[2, 2] = cos;
        return r;
    }

    /// <summary>Gira alrededor del eje Y (lleva +Z hacia +X).</summary>
    public static Matrix4 RotationY(float radians)
    {
        float cos = MathF.Cos(radians), sin = MathF.Sin(radians);
        var r = Identity();
        r[0, 0] = cos;  r[0, 2] = sin;
        r[2, 0] = -sin; r[2, 2] = cos;
        return r;
    }

    /// <summary>Gira alrededor del eje Z (lleva +X hacia +Y).</summary>
    public static Matrix4 RotationZ(float radians)
    {
        float cos = MathF.Cos(radians), sin = MathF.Sin(radians);
        var r = Identity();
        r[0, 0] = cos; r[0, 1] = -sin;
        r[1, 0] = sin; r[1, 1] = cos;
        return r;
    }

    /// <summary>Composicion: (a * b) aplica primero b y luego a.</summary>
    public static Matrix4 operator *(Matrix4 a, Matrix4 b)
    {
        var r = new Matrix4();
        for (int row = 0; row < 4; row++)
            for (int col = 0; col < 4; col++)
            {
                // Fila de a por columna de b
                float sum = 0;
                for (int k = 0; k < 4; k++) sum += a[row, k] * b[k, col];
                r[row, col] = sum;
            }
        return r;
    }

    /// <summary>
    /// Aplica la matriz al punto (x, y, z, 1). La fila inferior es (0, 0, 0, 1), asi que w sigue siendo 1;
    /// la division de perspectiva la hace Camera.
    /// </summary>
    public Vector3 Transform(Vector3 p) => new(
        _m[0, 0] * p.X + _m[0, 1] * p.Y + _m[0, 2] * p.Z + _m[0, 3],
        _m[1, 0] * p.X + _m[1, 1] * p.Y + _m[1, 2] * p.Z + _m[1, 3],
        _m[2, 0] * p.X + _m[2, 1] * p.Y + _m[2, 2] * p.Z + _m[2, 3]);
}
