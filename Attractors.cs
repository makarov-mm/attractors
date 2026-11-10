using System.Numerics;

namespace StrangeAttractors;

// Описание одного аттрактора: уравнения и параметры живут рядом.
// Derivative — тело GLSL-функции vec3 deriv(vec3 p), где уже объявлены
// x, y, z; из него собирается отдельная программа интегрирования для
// каждой системы (см. Shaders.Update).
internal sealed record Attractor(
    string Name,
    float Dt,           // шаг интегрирования RK4
    float MaxR,         // частица дальше MaxR от центра перерождается
    float SeedScale,    // размер стартового облака
    Vector3 Center,     // центр системы: цель камеры и центр облака
    float ViewRadius,   // характерный радиус: зум, клиппинг, шкала цвета
    string Derivative);

internal static class Attractors
{
    // Параметры систем — канонические значения из литературы.
    public static readonly Attractor[] All =
    [
        new("Lorenz", Dt: 0.0050f, MaxR: 200f, SeedScale: 30f, Center: new(0, 0, 25f), ViewRadius: 38f,
            Derivative: """
                return vec3(10.0 * (y - x),
                            x * (28.0 - z) - y,
                            x * y - (8.0 / 3.0) * z);
                """),

        new("Aizawa", Dt: 0.0100f, MaxR: 20f, SeedScale: 1.5f, Center: new(0, 0, 0.4f), ViewRadius: 2f,
            Derivative: """
                const float a = 0.95, b = 0.7, c = 0.6, d = 3.5, e = 0.25, f = 0.1;
                return vec3((z - b) * x - d * y,
                            d * x + (z - b) * y,
                            c + a * z - z * z * z / 3.0 - (x * x + y * y) * (1.0 + e * z) + f * z * x * x * x);
                """),

        new("Thomas", Dt: 0.0200f, MaxR: 60f, SeedScale: 6f, Center: new(0, 0, 0), ViewRadius: 7f,
            Derivative: """
                const float b = 0.208186;
                return vec3(sin(y) - b * x,
                            sin(z) - b * y,
                            sin(x) - b * z);
                """),

        new("Halvorsen", Dt: 0.0050f, MaxR: 120f, SeedScale: 8f, Center: new(-2, -2, -2), ViewRadius: 16f,
            Derivative: """
                const float a = 1.89;
                return vec3(-a * x - 4.0 * y - 4.0 * z - y * y,
                            -a * y - 4.0 * z - 4.0 * x - z * z,
                            -a * z - 4.0 * x - 4.0 * y - x * x);
                """),

        new("Dadras", Dt: 0.0100f, MaxR: 300f, SeedScale: 6f, Center: new(0, 0, 0), ViewRadius: 22f,
            Derivative: """
                const float a = 3.0, b = 2.7, c = 1.7, d = 2.0, e = 9.0;
                return vec3(y - a * x + b * y * z,
                            c * y - x * z + z,
                            d * x * y - e * z);
                """),

        new("Chen-Lee", Dt: 0.0030f, MaxR: 300f, SeedScale: 12f, Center: new(0, 0, 0), ViewRadius: 30f,
            Derivative: """
                const float a = 5.0, b = -10.0, c = -0.38;
                return vec3(a * x - y * z,
                            b * y + x * z,
                            c * z + x * y / 3.0);
                """),

        new("Rössler", Dt: 0.0120f, MaxR: 300f, SeedScale: 12f, Center: new(0, 0, 6f), ViewRadius: 22f,
            Derivative: """
                const float a = 0.2, b = 0.2, c = 5.7;
                return vec3(-y - z,
                            x + a * y,
                            b + z * (x - c));
                """),

        new("Lorenz-84", Dt: 0.0120f, MaxR: 60f, SeedScale: 2f, Center: new(1f, 0, 0), ViewRadius: 4f,
            Derivative: """
                const float a = 0.25, b = 4.0, f = 8.0, g = 1.0;
                return vec3(-a * x - y * y - z * z + a * f,
                            -y + x * y - b * x * z + g,
                            -z + b * x * y + x * z);
                """),
    ];
}
