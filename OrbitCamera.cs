using System.Numerics;

namespace StrangeAttractors;

// Камера на сфере вокруг цели: перетаскивание вращает, колесо приближает.
internal sealed class OrbitCamera
{
    private const float FovY = 50f * MathF.PI / 180f;
    private const float MaxPitch = 1.5f;      // чуть меньше вертикали
    private const float DragSpeed = 0.005f;   // радиан на пиксель

    public Vector3 Target { get; set; }
    public float Distance { get; set; } = 1f;
    public float Yaw { get; set; } = 0.7f;
    public float Pitch { get; private set; } = 0.35f;

    public void Orbit(int dxPixels, int dyPixels)
    {
        Yaw += dxPixels * DragSpeed;
        Pitch = Math.Clamp(Pitch + dyPixels * DragSpeed, -MaxPitch, MaxPitch);
    }

    // Шаг колеса (120 = одна «зарубка») — экспоненциальный зум.
    public void Zoom(int wheelDelta, float minDistance, float maxDistance) =>
        Distance = Math.Clamp(Distance * MathF.Pow(0.9f, wheelDelta / 120f), minDistance, maxDistance);

    public Matrix4x4 ViewProjection(float aspect, float near, float far)
    {
        var eye = Target + Distance * new Vector3(
            MathF.Cos(Pitch) * MathF.Sin(Yaw),
            MathF.Sin(Pitch),
            MathF.Cos(Pitch) * MathF.Cos(Yaw));
        var view = Matrix4x4.CreateLookAt(eye, Target, Vector3.UnitY);
        // System.Numerics перемножает в порядке вектора-строки: view, затем проекция.
        return view * PerspectiveGl(FovY, aspect, near, far);
    }

    // Перспектива в соглашении OpenGL (глубина в [-1, 1]). Встроенная
    // Matrix4x4.CreatePerspectiveFieldOfView отображает глубину в [0, 1], как Direct3D.
    private static Matrix4x4 PerspectiveGl(float fovY, float aspect, float near, float far)
    {
        float f = 1f / MathF.Tan(fovY * 0.5f);
        return new Matrix4x4(
            f / aspect, 0, 0, 0,
            0, f, 0, 0,
            0, 0, (far + near) / (near - far), -1,
            0, 0, 2f * far * near / (near - far), 0);
    }
}
