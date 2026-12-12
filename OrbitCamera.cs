using System.Numerics;

namespace StrangeAttractors;

// Drag to orbit the target and use the wheel to zoom.
internal sealed class OrbitCamera
{
    private const float FovY = 50f * MathF.PI / 180f;
    private const float MaxPitch = 1.5f;      // Just short of vertical
    private const float DragSpeed = 0.005f;   // Radians per pixel

    public Vector3 Target { get; set; }
    public float Distance { get; set; } = 1f;
    public float Yaw { get; set; } = 0.7f;
    public float Pitch { get; private set; } = 0.35f;

    public void Orbit(int dxPixels, int dyPixels)
    {
        Yaw += dxPixels * DragSpeed;
        Pitch = Math.Clamp(Pitch + dyPixels * DragSpeed, -MaxPitch, MaxPitch);
    }

    // Scale distance exponentially per wheel detent (120 units).
    public void Zoom(int wheelDelta, float minDistance, float maxDistance) =>
        Distance = Math.Clamp(Distance * MathF.Pow(0.9f, wheelDelta / 120f), minDistance, maxDistance);

    public Matrix4x4 ViewProjection(float aspect, float near, float far)
    {
        var eye = Target + Distance * new Vector3(
            MathF.Cos(Pitch) * MathF.Sin(Yaw),
            MathF.Sin(Pitch),
            MathF.Cos(Pitch) * MathF.Cos(Yaw));
        var view = Matrix4x4.CreateLookAt(eye, Target, Vector3.UnitY);
        // System.Numerics uses row vectors, so apply view before projection.
        return view * PerspectiveGl(FovY, aspect, near, far);
    }

    // OpenGL maps depth to [-1, 1]. Matrix4x4.CreatePerspectiveFieldOfView
    // uses the Direct3D depth range [0, 1].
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
