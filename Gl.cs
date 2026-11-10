using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;

namespace StrangeAttractors;

// Загрузчик OpenGL 3.3 Core. Функции GL 1.1 экспортируются opengl32.dll
// напрямую; всё новее — указатели функций из wglGetProcAddress (с откатом на
// GetProcAddress). Вызов идёт через неуправляемые указатели функций C#
// (delegate* unmanaged) — без делегатов и маршалинга.
internal static unsafe partial class Gl
{
    public const uint COLOR_BUFFER_BIT = 0x4000;
    public const uint POINTS = 0x0000;
    public const uint TRIANGLES = 0x0004;
    public const uint ONE = 1;
    public const uint FLOAT = 0x1406;
    public const uint BLEND = 0x0BE2;
    public const uint RASTERIZER_DISCARD = 0x8C89;
    public const uint PROGRAM_POINT_SIZE = 0x8642;
    public const uint ARRAY_BUFFER = 0x8892;
    public const uint TRANSFORM_FEEDBACK_BUFFER = 0x8C8E;
    public const uint DYNAMIC_COPY = 0x88EA;
    public const uint VERTEX_SHADER = 0x8B31;
    public const uint FRAGMENT_SHADER = 0x8B30;
    public const uint COMPILE_STATUS = 0x8B81;
    public const uint LINK_STATUS = 0x8B82;
    public const uint INFO_LOG_LENGTH = 0x8B84;
    public const uint INTERLEAVED_ATTRIBS = 0x8C8C;
    public const uint FRAMEBUFFER = 0x8D40;
    public const uint COLOR_ATTACHMENT0 = 0x8CE0;
    public const uint FRAMEBUFFER_COMPLETE = 0x8CD5;
    public const uint TEXTURE_2D = 0x0DE1;
    public const uint TEXTURE0 = 0x84C0;
    public const uint RGBA = 0x1908;
    public const int RGBA16F = 0x881A;
    public const uint TEXTURE_MIN_FILTER = 0x2801;
    public const uint TEXTURE_MAG_FILTER = 0x2800;
    public const uint TEXTURE_WRAP_S = 0x2802;
    public const uint TEXTURE_WRAP_T = 0x2803;
    public const int LINEAR = 0x2601;
    public const int CLAMP_TO_EDGE = 0x812F;

    public const int WGL_CONTEXT_MAJOR_VERSION_ARB = 0x2091;
    public const int WGL_CONTEXT_MINOR_VERSION_ARB = 0x2092;
    public const int WGL_CONTEXT_PROFILE_MASK_ARB = 0x9126;
    public const int WGL_CONTEXT_CORE_PROFILE_BIT_ARB = 0x0001;

    // --- GL 1.1: экспорт opengl32.dll ---
    [LibraryImport("opengl32.dll", EntryPoint = "glClear")] public static partial void Clear(uint mask);
    [LibraryImport("opengl32.dll", EntryPoint = "glClearColor")] public static partial void ClearColor(float r, float g, float b, float a);
    [LibraryImport("opengl32.dll", EntryPoint = "glViewport")] public static partial void Viewport(int x, int y, int width, int height);
    [LibraryImport("opengl32.dll", EntryPoint = "glEnable")] public static partial void Enable(uint cap);
    [LibraryImport("opengl32.dll", EntryPoint = "glDisable")] public static partial void Disable(uint cap);
    [LibraryImport("opengl32.dll", EntryPoint = "glBlendFunc")] public static partial void BlendFunc(uint src, uint dst);
    [LibraryImport("opengl32.dll", EntryPoint = "glDrawArrays")] public static partial void DrawArrays(uint mode, int first, int count);
    [LibraryImport("opengl32.dll", EntryPoint = "glBindTexture")] public static partial void BindTexture(uint target, uint texture);
    [LibraryImport("opengl32.dll", EntryPoint = "glTexParameteri")] public static partial void TexParameter(uint target, uint name, int value);
    [LibraryImport("opengl32.dll", EntryPoint = "glTexImage2D")]
    private static partial void TexImage2D(uint target, int level, int internalFormat, int width, int height, int border, uint format, uint type, void* pixels);
    [LibraryImport("opengl32.dll", EntryPoint = "glGenTextures")] private static partial void GenTextures(int n, uint* textures);
    [LibraryImport("opengl32.dll", EntryPoint = "glDeleteTextures")] private static partial void DeleteTextures(int n, uint* textures);

    // --- GL 2.0+ и расширения WGL: указатели, заполняются в Load() ---
    private static delegate* unmanaged[Stdcall]<int, uint*, void> s_genBuffers;
    private static delegate* unmanaged[Stdcall]<int, uint*, void> s_deleteBuffers;
    private static delegate* unmanaged[Stdcall]<uint, uint, void> s_bindBuffer;
    private static delegate* unmanaged[Stdcall]<uint, nint, void*, uint, void> s_bufferData;
    private static delegate* unmanaged[Stdcall]<int, uint*, void> s_genVertexArrays;
    private static delegate* unmanaged[Stdcall]<int, uint*, void> s_deleteVertexArrays;
    private static delegate* unmanaged[Stdcall]<uint, void> s_bindVertexArray;
    private static delegate* unmanaged[Stdcall]<uint, void> s_enableVertexAttribArray;
    private static delegate* unmanaged[Stdcall]<uint, int, uint, byte, int, nint, void> s_vertexAttribPointer;
    private static delegate* unmanaged[Stdcall]<uint, uint> s_createShader;
    private static delegate* unmanaged[Stdcall]<uint, int, byte**, int*, void> s_shaderSource;
    private static delegate* unmanaged[Stdcall]<uint, void> s_compileShader;
    private static delegate* unmanaged[Stdcall]<uint, uint, int*, void> s_getShaderiv;
    private static delegate* unmanaged[Stdcall]<uint, int, int*, byte*, void> s_getShaderInfoLog;
    private static delegate* unmanaged[Stdcall]<uint, void> s_deleteShader;
    private static delegate* unmanaged[Stdcall]<uint> s_createProgram;
    private static delegate* unmanaged[Stdcall]<uint, uint, void> s_attachShader;
    private static delegate* unmanaged[Stdcall]<uint, uint, void> s_detachShader;
    private static delegate* unmanaged[Stdcall]<uint, void> s_linkProgram;
    private static delegate* unmanaged[Stdcall]<uint, uint, int*, void> s_getProgramiv;
    private static delegate* unmanaged[Stdcall]<uint, int, int*, byte*, void> s_getProgramInfoLog;
    private static delegate* unmanaged[Stdcall]<uint, void> s_deleteProgram;
    private static delegate* unmanaged[Stdcall]<uint, void> s_useProgram;
    private static delegate* unmanaged[Stdcall]<uint, byte*, int> s_getUniformLocation;
    private static delegate* unmanaged[Stdcall]<int, int, void> s_uniform1i;
    private static delegate* unmanaged[Stdcall]<int, uint, void> s_uniform1ui;
    private static delegate* unmanaged[Stdcall]<int, float, void> s_uniform1f;
    private static delegate* unmanaged[Stdcall]<int, int, byte, float*, void> s_uniformMatrix4fv;
    private static delegate* unmanaged[Stdcall]<uint, int, byte**, uint, void> s_transformFeedbackVaryings;
    private static delegate* unmanaged[Stdcall]<uint, uint, uint, void> s_bindBufferBase;
    private static delegate* unmanaged[Stdcall]<uint, void> s_beginTransformFeedback;
    private static delegate* unmanaged[Stdcall]<void> s_endTransformFeedback;
    private static delegate* unmanaged[Stdcall]<uint, void> s_activeTexture;
    private static delegate* unmanaged[Stdcall]<int, uint*, void> s_genFramebuffers;
    private static delegate* unmanaged[Stdcall]<int, uint*, void> s_deleteFramebuffers;
    private static delegate* unmanaged[Stdcall]<uint, uint, void> s_bindFramebuffer;
    private static delegate* unmanaged[Stdcall]<uint, uint, uint, uint, int, void> s_framebufferTexture2D;
    private static delegate* unmanaged[Stdcall]<uint, uint> s_checkFramebufferStatus;
    private static delegate* unmanaged[Stdcall]<int, int> s_swapIntervalEXT;

    private static nint s_opengl32;

    // Адрес функции GL. wglGetProcAddress у части драйверов возвращает
    // 1, 2, 3 или -1 вместо нуля; такие значения тоже считаются промахом.
    private static nint Resolve(string name)
    {
        nint p = Win32.wglGetProcAddress(name);
        if (p is 0 or 1 or 2 or 3 or -1)
        {
            if (s_opengl32 == 0)
                s_opengl32 = Win32.LoadLibrary("opengl32.dll");
            p = Win32.GetProcAddress(s_opengl32, name);
        }
        return p;
    }

    private static void* Require(string name)
    {
        nint p = Resolve(name);
        return p != 0 ? (void*)p : throw new InvalidOperationException($"Не найдена функция OpenGL: {name}");
    }

    // Core-контекст 3.3 поверх временного legacy-контекста, который должен
    // быть текущим: только через него доступна wglCreateContextAttribsARB.
    public static nint CreateCoreContext(nint hdc)
    {
        var create = (delegate* unmanaged[Stdcall]<nint, nint, int*, nint>)Resolve("wglCreateContextAttribsARB");
        if (create == null)
            throw new InvalidOperationException("Драйвер не поддерживает wglCreateContextAttribsARB (нужен OpenGL 3.3).");

        int* attribs = stackalloc int[]
        {
            WGL_CONTEXT_MAJOR_VERSION_ARB, 3,
            WGL_CONTEXT_MINOR_VERSION_ARB, 3,
            WGL_CONTEXT_PROFILE_MASK_ARB, WGL_CONTEXT_CORE_PROFILE_BIT_ARB,
            0,
        };
        nint context = create(hdc, 0, attribs);
        return context != 0 ? context : throw new InvalidOperationException("Не удалось создать контекст OpenGL 3.3 Core.");
    }

    // Вызывать при текущем core-контексте.
    public static void Load()
    {
        s_genBuffers = (delegate* unmanaged[Stdcall]<int, uint*, void>)Require("glGenBuffers");
        s_deleteBuffers = (delegate* unmanaged[Stdcall]<int, uint*, void>)Require("glDeleteBuffers");
        s_bindBuffer = (delegate* unmanaged[Stdcall]<uint, uint, void>)Require("glBindBuffer");
        s_bufferData = (delegate* unmanaged[Stdcall]<uint, nint, void*, uint, void>)Require("glBufferData");
        s_genVertexArrays = (delegate* unmanaged[Stdcall]<int, uint*, void>)Require("glGenVertexArrays");
        s_deleteVertexArrays = (delegate* unmanaged[Stdcall]<int, uint*, void>)Require("glDeleteVertexArrays");
        s_bindVertexArray = (delegate* unmanaged[Stdcall]<uint, void>)Require("glBindVertexArray");
        s_enableVertexAttribArray = (delegate* unmanaged[Stdcall]<uint, void>)Require("glEnableVertexAttribArray");
        s_vertexAttribPointer = (delegate* unmanaged[Stdcall]<uint, int, uint, byte, int, nint, void>)Require("glVertexAttribPointer");
        s_createShader = (delegate* unmanaged[Stdcall]<uint, uint>)Require("glCreateShader");
        s_shaderSource = (delegate* unmanaged[Stdcall]<uint, int, byte**, int*, void>)Require("glShaderSource");
        s_compileShader = (delegate* unmanaged[Stdcall]<uint, void>)Require("glCompileShader");
        s_getShaderiv = (delegate* unmanaged[Stdcall]<uint, uint, int*, void>)Require("glGetShaderiv");
        s_getShaderInfoLog = (delegate* unmanaged[Stdcall]<uint, int, int*, byte*, void>)Require("glGetShaderInfoLog");
        s_deleteShader = (delegate* unmanaged[Stdcall]<uint, void>)Require("glDeleteShader");
        s_createProgram = (delegate* unmanaged[Stdcall]<uint>)Require("glCreateProgram");
        s_attachShader = (delegate* unmanaged[Stdcall]<uint, uint, void>)Require("glAttachShader");
        s_detachShader = (delegate* unmanaged[Stdcall]<uint, uint, void>)Require("glDetachShader");
        s_linkProgram = (delegate* unmanaged[Stdcall]<uint, void>)Require("glLinkProgram");
        s_getProgramiv = (delegate* unmanaged[Stdcall]<uint, uint, int*, void>)Require("glGetProgramiv");
        s_getProgramInfoLog = (delegate* unmanaged[Stdcall]<uint, int, int*, byte*, void>)Require("glGetProgramInfoLog");
        s_deleteProgram = (delegate* unmanaged[Stdcall]<uint, void>)Require("glDeleteProgram");
        s_useProgram = (delegate* unmanaged[Stdcall]<uint, void>)Require("glUseProgram");
        s_getUniformLocation = (delegate* unmanaged[Stdcall]<uint, byte*, int>)Require("glGetUniformLocation");
        s_uniform1i = (delegate* unmanaged[Stdcall]<int, int, void>)Require("glUniform1i");
        s_uniform1ui = (delegate* unmanaged[Stdcall]<int, uint, void>)Require("glUniform1ui");
        s_uniform1f = (delegate* unmanaged[Stdcall]<int, float, void>)Require("glUniform1f");
        s_uniformMatrix4fv = (delegate* unmanaged[Stdcall]<int, int, byte, float*, void>)Require("glUniformMatrix4fv");
        s_transformFeedbackVaryings = (delegate* unmanaged[Stdcall]<uint, int, byte**, uint, void>)Require("glTransformFeedbackVaryings");
        s_bindBufferBase = (delegate* unmanaged[Stdcall]<uint, uint, uint, void>)Require("glBindBufferBase");
        s_beginTransformFeedback = (delegate* unmanaged[Stdcall]<uint, void>)Require("glBeginTransformFeedback");
        s_endTransformFeedback = (delegate* unmanaged[Stdcall]<void>)Require("glEndTransformFeedback");
        s_activeTexture = (delegate* unmanaged[Stdcall]<uint, void>)Require("glActiveTexture");
        s_genFramebuffers = (delegate* unmanaged[Stdcall]<int, uint*, void>)Require("glGenFramebuffers");
        s_deleteFramebuffers = (delegate* unmanaged[Stdcall]<int, uint*, void>)Require("glDeleteFramebuffers");
        s_bindFramebuffer = (delegate* unmanaged[Stdcall]<uint, uint, void>)Require("glBindFramebuffer");
        s_framebufferTexture2D = (delegate* unmanaged[Stdcall]<uint, uint, uint, uint, int, void>)Require("glFramebufferTexture2D");
        s_checkFramebufferStatus = (delegate* unmanaged[Stdcall]<uint, uint>)Require("glCheckFramebufferStatus");
        // Необязательное расширение: без него просто нет управления vsync.
        s_swapIntervalEXT = (delegate* unmanaged[Stdcall]<int, int>)Resolve("wglSwapIntervalEXT");
    }

    // --- управляемые обёртки ---

    public static uint GenBuffer() { uint id; s_genBuffers(1, &id); return id; }
    public static void DeleteBuffer(uint id) => s_deleteBuffers(1, &id);
    public static void BindBuffer(uint target, uint buffer) => s_bindBuffer(target, buffer);
    // Выделяет память буфера без начальных данных.
    public static void BufferData(uint target, long bytes, uint usage) => s_bufferData(target, (nint)bytes, null, usage);

    public static uint GenVertexArray() { uint id; s_genVertexArrays(1, &id); return id; }
    public static void DeleteVertexArray(uint id) => s_deleteVertexArrays(1, &id);
    public static void BindVertexArray(uint vao) => s_bindVertexArray(vao);
    public static void EnableVertexAttribArray(uint index) => s_enableVertexAttribArray(index);
    public static void VertexAttribPointer(uint index, int size, uint type, bool normalized, int stride, int offset) =>
        s_vertexAttribPointer(index, size, type, normalized ? (byte)1 : (byte)0, stride, offset);

    public static uint GenTexture() { uint id; GenTextures(1, &id); return id; }
    // Выделяет память текстуры без начальных данных.
    public static void TexImage2D(uint target, int internalFormat, int width, int height, uint format, uint type) =>
        TexImage2D(target, 0, internalFormat, width, height, 0, format, type, null);
    public static void DeleteTexture(uint id) => DeleteTextures(1, &id);
    public static void ActiveTexture(uint unit) => s_activeTexture(unit);

    public static uint GenFramebuffer() { uint id; s_genFramebuffers(1, &id); return id; }
    public static void DeleteFramebuffer(uint id) => s_deleteFramebuffers(1, &id);
    public static void BindFramebuffer(uint target, uint framebuffer) => s_bindFramebuffer(target, framebuffer);
    public static void FramebufferTexture2D(uint target, uint attachment, uint texTarget, uint texture, int level) =>
        s_framebufferTexture2D(target, attachment, texTarget, texture, level);
    public static uint CheckFramebufferStatus(uint target) => s_checkFramebufferStatus(target);

    public static void UseProgram(uint program) => s_useProgram(program);
    public static void DeleteProgram(uint program) => s_deleteProgram(program);
    public static void Uniform1(int location, int value) => s_uniform1i(location, value);
    public static void Uniform1(int location, uint value) => s_uniform1ui(location, value);
    public static void Uniform1(int location, float value) => s_uniform1f(location, value);
    public static void UniformMatrix4(int location, in Matrix4x4 m)
    {
        // Matrix4x4 хранится по строкам для вектора-строки; это та же раскладка,
        // что column-major для вектора-столбца, поэтому транспонировать не нужно.
        fixed (Matrix4x4* p = &m)
            s_uniformMatrix4fv(location, 1, 0, (float*)p);
    }

    public static int GetUniformLocation(uint program, string name)
    {
        byte[] bytes = Encoding.ASCII.GetBytes(name + "\0");
        fixed (byte* p = bytes)
            return s_getUniformLocation(program, p);
    }

    public static void BindBufferBase(uint target, uint index, uint buffer) => s_bindBufferBase(target, index, buffer);
    public static void BeginTransformFeedback(uint mode) => s_beginTransformFeedback(mode);
    public static void EndTransformFeedback() => s_endTransformFeedback();

    public static void SwapInterval(int interval)
    {
        if (s_swapIntervalEXT != null)
            s_swapIntervalEXT(interval);
    }

    // Сборка программы из вершинного и фрагментного шейдеров. Если задан
    // feedbackVarying, он регистрируется для transform feedback до линковки.
    public static uint BuildProgram(string vertexSource, string fragmentSource, string? feedbackVarying = null)
    {
        uint vs = CompileShader(VERTEX_SHADER, vertexSource);
        uint fs = CompileShader(FRAGMENT_SHADER, fragmentSource);
        uint program = s_createProgram();
        s_attachShader(program, vs);
        s_attachShader(program, fs);

        if (feedbackVarying != null)
        {
            byte[] name = Encoding.ASCII.GetBytes(feedbackVarying + "\0");
            fixed (byte* p = name)
            {
                byte* names = p;
                s_transformFeedbackVaryings(program, 1, &names, INTERLEAVED_ATTRIBS);
            }
        }

        s_linkProgram(program);
        s_detachShader(program, vs);
        s_detachShader(program, fs);
        s_deleteShader(vs);
        s_deleteShader(fs);

        int linked;
        s_getProgramiv(program, LINK_STATUS, &linked);
        if (linked == 0)
        {
            string log = InfoLog(program, s_getProgramiv, s_getProgramInfoLog);
            s_deleteProgram(program);
            throw new InvalidOperationException($"Ошибка линковки программы:\n{log}");
        }
        return program;
    }

    private static uint CompileShader(uint type, string source)
    {
        uint shader = s_createShader(type);
        byte[] bytes = Encoding.UTF8.GetBytes(source);
        fixed (byte* p = bytes)
        {
            byte* text = p;
            int length = bytes.Length;
            s_shaderSource(shader, 1, &text, &length);
        }
        s_compileShader(shader);

        int compiled;
        s_getShaderiv(shader, COMPILE_STATUS, &compiled);
        if (compiled == 0)
        {
            string log = InfoLog(shader, s_getShaderiv, s_getShaderInfoLog);
            s_deleteShader(shader);
            throw new InvalidOperationException($"Ошибка компиляции шейдера:\n{log}");
        }
        return shader;
    }

    private static string InfoLog(uint id,
        delegate* unmanaged[Stdcall]<uint, uint, int*, void> getParameter,
        delegate* unmanaged[Stdcall]<uint, int, int*, byte*, void> getLog)
    {
        int length;
        getParameter(id, INFO_LOG_LENGTH, &length);
        if (length <= 1)
            return "(пустой лог)";
        byte[] log = new byte[length];
        int written;
        fixed (byte* p = log)
            getLog(id, length, &written, p);
        return Encoding.UTF8.GetString(log, 0, Math.Clamp(written, 0, length));
    }
}
