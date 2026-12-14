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

    // TODO Persona 3: llenar cada fabrica con su matriz
    public static Matrix3 Translation(float tx, float ty) => throw new NotImplementedException();
    public static Matrix3 Scale(float sx, float sy) => throw new NotImplementedException();
    public static Matrix3 Rotation(float radians) => throw new NotImplementedException();

    /// <summary>Composicion: (a * b) aplica primero b y luego a.</summary>
    public static Matrix3 operator *(Matrix3 a, Matrix3 b) => throw new NotImplementedException();

    /// <summary>Aplica la matriz al punto (x, y, 1).</summary>
    public Vector2 Transform(Vector2 p) => throw new NotImplementedException();
}
