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

    // TODO Persona 3: llenar cada fabrica con su matriz
    public static Matrix4 Translation(float tx, float ty, float tz) => throw new NotImplementedException();
    public static Matrix4 Scale(float sx, float sy, float sz) => throw new NotImplementedException();
    public static Matrix4 RotationX(float radians) => throw new NotImplementedException();
    public static Matrix4 RotationY(float radians) => throw new NotImplementedException();
    public static Matrix4 RotationZ(float radians) => throw new NotImplementedException();

    /// <summary>Composicion: (a * b) aplica primero b y luego a.</summary>
    public static Matrix4 operator *(Matrix4 a, Matrix4 b) => throw new NotImplementedException();

    /// <summary>Aplica la matriz al punto (x, y, z, 1).</summary>
    public Vector3 Transform(Vector3 p) => throw new NotImplementedException();
}
