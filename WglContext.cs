namespace StrangeAttractors;

// Create an OpenGL 3.3 core context through WGL. A temporary legacy
// context provides access to wglCreateContextAttribsARB.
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
            throw new InvalidOperationException("GetDC returned NULL.");

        try
        {
            Initialize();
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    private void Initialize()
    {
        // Additive points use neither a depth test nor a stencil buffer.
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
            throw new InvalidOperationException("Could not set the OpenGL pixel format.");

        nint legacy = Win32.wglCreateContext(_hdc);
        if (legacy == 0)
            throw new InvalidOperationException("Could not initialize the legacy OpenGL context.");
        try
        {
            if (!Win32.wglMakeCurrent(_hdc, legacy))
                throw new InvalidOperationException("Could not activate the legacy OpenGL context.");
            _context = Gl.CreateCoreContext(_hdc);
        }
        finally
        {
            Win32.wglMakeCurrent(0, 0);
            Win32.wglDeleteContext(legacy);
        }

        if (!Win32.wglMakeCurrent(_hdc, _context))
            throw new InvalidOperationException("Could not activate the OpenGL 3.3 core context.");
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
