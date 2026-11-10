namespace StrangeAttractors;

// OpenGL 3.3 Core контекст на окне через WGL. Временный legacy-контекст
// создаётся только чтобы добраться до wglCreateContextAttribsARB.
internal sealed unsafe class WglContext : IDisposable
{
    private readonly nint _hwnd;
    private nint _hdc;
    private nint _context;

    public WglContext(nint hwnd)
    {
        _hwnd = hwnd;
        _hdc = Win32.GetDC(hwnd);
        if (_hdc == 0)
            throw new InvalidOperationException("GetDC вернул NULL.");

        // Глубина и трафарет не нужны: точки копятся аддитивно без depth-теста.
        var pfd = new Win32.PIXELFORMATDESCRIPTOR
        {
            nSize = (ushort)sizeof(Win32.PIXELFORMATDESCRIPTOR),
            nVersion = 1,
            dwFlags = Win32.PFD_DRAW_TO_WINDOW | Win32.PFD_SUPPORT_OPENGL | Win32.PFD_DOUBLEBUFFER,
            iPixelType = Win32.PFD_TYPE_RGBA,
            cColorBits = 32,
            iLayerType = Win32.PFD_MAIN_PLANE,
        };
        int format = Win32.ChoosePixelFormat(_hdc, pfd);
        if (format == 0 || !Win32.SetPixelFormat(_hdc, format, pfd))
            throw new InvalidOperationException("Не удалось выбрать формат пикселей OpenGL.");

        nint legacy = Win32.wglCreateContext(_hdc);
        if (legacy == 0 || !Win32.wglMakeCurrent(_hdc, legacy))
            throw new InvalidOperationException("Не удалось создать контекст OpenGL.");
        try
        {
            _context = Gl.CreateCoreContext(_hdc);
        }
        finally
        {
            Win32.wglMakeCurrent(0, 0);
            Win32.wglDeleteContext(legacy);
        }

        if (!Win32.wglMakeCurrent(_hdc, _context))
            throw new InvalidOperationException("Не удалось активировать контекст OpenGL 3.3 Core.");
        Gl.Load();
    }

    public void SwapBuffers() => Win32.SwapBuffers(_hdc);

    public void Dispose()
    {
        if (_context != 0)
        {
            Win32.wglMakeCurrent(0, 0);
            Win32.wglDeleteContext(_context);
            _context = 0;
        }
        if (_hdc != 0)
        {
            _ = Win32.ReleaseDC(_hwnd, _hdc);
            _hdc = 0;
        }
    }
}
