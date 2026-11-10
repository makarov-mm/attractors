using System.Globalization;
using System.Numerics;

namespace StrangeAttractors;

// Все шейдеры в одном месте.
internal static class Shaders
{
    // Программа интегрирования для конкретного аттрактора. Работает при
    // включённом RASTERIZER_DISCARD: читает частицу, делает шаг RK4 и пишет
    // результат через transform feedback (w = модуль скорости, для цвета).
    // Параметры системы вшиты константами, правая часть ОДУ — функцией deriv.
    public static string Update(Attractor a) => $$"""
        #version 330 core
        layout(location = 0) in vec4 inData;   // xyz — позиция, w — скорость (на входе не нужна)

        uniform uint uSeed;     // меняется каждый шаг: развязывает случайные перерождения
        uniform bool uReseed;   // true — игнорировать вход и рассыпать частицы заново

        out vec4 vOut;          // transform feedback varying

        const float DT         = {{Glsl(a.Dt)}};
        const float MAX_R      = {{Glsl(a.MaxR)}};
        const float SEED_SCALE = {{Glsl(a.SeedScale)}};
        const vec3  CENTER     = {{Glsl(a.Center)}};

        // {{a.Name}}
        vec3 deriv(vec3 p)
        {
            float x = p.x, y = p.y, z = p.z;
        {{Indent(a.Derivative, "    ")}}
        }

        // PCG-хеш: дешёвый и без заметных корреляций между соседними id.
        uint pcg(uint v)
        {
            uint state = v * 747796405u + 2891336453u;
            uint word = ((state >> ((state >> 28u) + 4u)) ^ state) * 277803737u;
            return (word >> 22u) ^ word;
        }

        // Случайная точка в кубе SEED_SCALE вокруг центра системы.
        vec3 spawn()
        {
            uint h = pcg(uint(gl_VertexID) ^ pcg(uSeed));
            vec3 r;
            r.x = float(h) * (1.0 / 4294967296.0); h = pcg(h);
            r.y = float(h) * (1.0 / 4294967296.0); h = pcg(h);
            r.z = float(h) * (1.0 / 4294967296.0);
            return CENTER + (r - 0.5) * SEED_SCALE;
        }

        void main()
        {
            vec3 p = inData.xyz;
            vec3 np;
            float speed = 0.0;

            if (uReseed) {
                np = spawn();
            } else {
                // Классический Рунге-Кутта 4-го порядка.
                vec3 k1 = deriv(p);
                vec3 k2 = deriv(p + 0.5 * DT * k1);
                vec3 k3 = deriv(p + 0.5 * DT * k2);
                vec3 k4 = deriv(p + DT * k3);
                np = p + (DT / 6.0) * (k1 + 2.0 * k2 + 2.0 * k3 + k4);
                speed = length(np - p) / DT;

                // Улетела, разошлась в бесконечность или NaN — перерождаем.
                if (any(isnan(np)) || any(isinf(np)) || distance(np, CENTER) >= MAX_R) {
                    np = spawn();
                    speed = 0.0;
                }
            }

            vOut = vec4(np, speed);
            gl_Position = vec4(0.0);   // не используется: растеризация выключена
        }
        """;

    // Фрагментный шейдер программы интегрирования: при RASTERIZER_DISCARD
    // не выполняется, но некоторые драйверы требуют его при линковке.
    public const string UpdateFs = """
        #version 330 core
        out vec4 frag;
        void main() { frag = vec4(0.0); }
        """;

    // Рендер: точка-спрайт, размер с учётом расстояния, цвет от скорости.
    public const string RenderVs = """
        #version 330 core
        layout(location = 0) in vec4 inData;   // xyz — позиция, w — скорость

        uniform mat4  uMVP;
        uniform float uPointSize;    // размер в пикселях на единичной глубине
        uniform float uPixelScale;   // DPI / 96: на HiDPI точки крупнее в пикселях
        uniform float uSpeedScale;   // 1 / характерная скорость системы

        out float vT;

        void main()
        {
            vec4 clip = uMVP * vec4(inData.xyz, 1.0);
            gl_Position = clip;
            vT = clamp(inData.w * uSpeedScale, 0.0, 1.0);
            gl_PointSize = clamp(uPointSize / max(clip.w, 0.001), 1.0, 2.5) * uPixelScale;
        }
        """;

    public const string RenderFs = """
        #version 330 core
        in float vT;
        out vec4 frag;

        uniform float uIntensity;

        // Палитра холодный -> горячий по скорости.
        vec3 palette(float t)
        {
            const vec3 c0 = vec3(0.10, 0.20, 0.70);
            const vec3 c1 = vec3(0.10, 0.75, 0.85);
            const vec3 c2 = vec3(0.95, 0.85, 0.25);
            const vec3 c3 = vec3(1.00, 0.30, 0.18);
            vec3 col = mix(c0, c1, smoothstep(0.0, 0.40, t));
            col = mix(col, c2, smoothstep(0.40, 0.72, t));
            return mix(col, c3, smoothstep(0.72, 1.0, t));
        }

        void main()
        {
            vec2 d = gl_PointCoord * 2.0 - 1.0;
            float r2 = dot(d, d);
            if (r2 > 1.0) discard;
            float a = 1.0 - r2;
            // Мягкое гало; линейный HDR копится аддитивно (ONE, ONE),
            // тон-маппинг — отдельным проходом.
            frag = vec4(palette(vT) * (a * a * uIntensity), 1.0);
        }
        """;

    // Полноэкранный треугольник из gl_VertexID (VBO не нужен).
    public const string FullscreenVs = """
        #version 330 core
        out vec2 vUv;
        void main()
        {
            vec2 p = vec2(float((gl_VertexID << 1) & 2), float(gl_VertexID & 2));
            vUv = p;
            gl_Position = vec4(p * 2.0 - 1.0, 0.0, 1.0);
        }
        """;

    // Тон-маппинг: экспозиция, ACES filmic (аппроксимация Narkowicz) и гамма.
    // ACES мягко сворачивает пересветы и сохраняет цвет в плотных областях
    // вместо плоского белого.
    public const string TonemapFs = """
        #version 330 core
        in vec2 vUv;
        out vec4 frag;

        uniform sampler2D uHdr;
        uniform float uExposure;

        vec3 aces(vec3 x)
        {
            const float a = 2.51, b = 0.03, c = 2.43, d = 0.59, e = 0.14;
            return clamp((x * (a * x + b)) / (x * (c * x + d) + e), 0.0, 1.0);
        }

        void main()
        {
            vec3 col = aces(texture(uHdr, vUv).rgb * uExposure);
            frag = vec4(pow(col, vec3(1.0 / 2.2)), 1.0);   // в sRGB
        }
        """;

    private static string Glsl(float v) => v.ToString("0.0########", CultureInfo.InvariantCulture);

    private static string Glsl(Vector3 v) => $"vec3({Glsl(v.X)}, {Glsl(v.Y)}, {Glsl(v.Z)})";

    private static string Indent(string code, string prefix) =>
        string.Join('\n', code.Split('\n').Select(line => line.Length > 0 ? prefix + line : line));
}
