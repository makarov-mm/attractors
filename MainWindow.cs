using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;

namespace StrangeAttractors;

// Native Win32 window and message pump, including mouse capture,
// keyboard input, DPI changes and minimization.
internal sealed unsafe class MainWindow : IDisposable
{
    private const string ClassName = "StrangeAttractorsWindow";
    private const uint WM_QUIT = 0x0012;

    // The static WndProc dispatches callbacks to the single application window.
    private static MainWindow? s_current;

    private readonly nint _instance;
    private ExceptionDispatchInfo? _pendingError;   // Exception captured by WndProc
    private int _lastX, _lastY;

    public MainWindow(string title, int width, int height)
    {
        _instance = Win32.GetModuleHandle(null);
        s_current = this;

        fixed (char* className = ClassName)
        {
            var wc = new Win32.WNDCLASSEXW
            {
                cbSize = (uint)sizeof(Win32.WNDCLASSEXW),
                style = Win32.CS_HREDRAW | Win32.CS_VREDRAW | Win32.CS_OWNDC,
                lpfnWndProc = &WndProc,
                hInstance = _instance,
                hCursor = Win32.LoadCursor(0, Win32.IDC_ARROW),
                lpszClassName = className,
            };
            if (Win32.RegisterClassEx(wc) == 0)
                throw new InvalidOperationException("RegisterClassEx failed.");
        }

        // The requested client size is in logical pixels. The manifest enables
        // per-monitor V2 DPI awareness.
        uint dpi = Win32.GetDpiForSystem();
        var rect = new Win32.RECT { Right = ScaleByDpi(width, dpi), Bottom = ScaleByDpi(height, dpi) };
        Win32.AdjustWindowRectExForDpi(ref rect, Win32.WS_OVERLAPPEDWINDOW, false, 0, dpi);

        Handle = Win32.CreateWindowEx(0, ClassName, title, Win32.WS_OVERLAPPEDWINDOW | Win32.WS_VISIBLE,
            Win32.CW_USEDEFAULT, Win32.CW_USEDEFAULT, rect.Width, rect.Height, 0, 0, _instance, 0);
        if (Handle == 0)
        {
            Win32.UnregisterClass(ClassName, _instance);
            throw new InvalidOperationException("CreateWindowEx failed.");
        }
        PixelScale = (float)Win32.GetDpiForWindow(Handle) / Win32.USER_DEFAULT_DPI;
    }

    public nint Handle { get; }
    public bool IsOpen { get; private set; } = true;
    public bool IsMinimized { get; private set; }
    public bool IsDragging { get; private set; }
    public int ClientWidth { get; private set; } = 1;
    public int ClientHeight { get; private set; } = 1;
    public float PixelScale { get; private set; } = 1f;   // DPI / 96

    public string Title { set => Win32.SetWindowText(Handle, value); }

    public event Action<int, bool>? KeyDown;    // Virtual key code and repeat flag
    public event Action<int, int>? MouseDrag;   // Pixel delta while the left button is down
    public event Action<int>? MouseWheel;       // 120 units per wheel detent

    public void Close() => IsOpen = false;

    // Drain queued messages and rethrow callback exceptions
    // after returning to managed code.
    public void PumpMessages()
    {
        while (Win32.PeekMessage(out var msg, 0, 0, 0, Win32.PM_REMOVE))
        {
            if (msg.message == WM_QUIT)
                IsOpen = false;
            Win32.TranslateMessage(msg);
            Win32.DispatchMessage(msg);
        }
        var error = _pendingError;
        _pendingError = null;
        error?.Throw();
    }

    // Wait for the next message while rendering is idle.
    public static void WaitForMessage() => Win32.WaitMessage();

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static nint WndProc(nint hwnd, uint msg, nint wParam, nint lParam)
    {
        var window = s_current;
        if (window == null)
            return Win32.DefWindowProc(hwnd, msg, wParam, lParam);

        // Exceptions cannot cross the native callback boundary.
        // Capture the exception here and rethrow it in PumpMessages.
        try
        {
            if (window.ProcessMessage(hwnd, msg, wParam, lParam) is { } result)
                return result;
        }
        catch (Exception e)
        {
            window._pendingError ??= ExceptionDispatchInfo.Capture(e);
            window.IsOpen = false;
            return 0;
        }
        return Win32.DefWindowProc(hwnd, msg, wParam, lParam);
    }

    // Return null to let DefWindowProc handle the message.
    private nint? ProcessMessage(nint hwnd, uint msg, nint wParam, nint lParam)
    {
        switch (msg)
        {
            case Win32.WM_CLOSE:
                IsOpen = false;   // Dispose destroys the window after the loop exits.
                return 0;

            case Win32.WM_DESTROY:
                Win32.PostQuitMessage(0);
                return 0;

            case Win32.WM_ERASEBKGND:
                return 1;         // OpenGL paints the background.

            case Win32.WM_SIZE:
                IsMinimized = wParam == Win32.SIZE_MINIMIZED;
                if (!IsMinimized)
                {
                    ClientWidth = Math.Max(1, (int)(lParam & 0xFFFF));
                    ClientHeight = Math.Max(1, (int)((lParam >> 16) & 0xFFFF));
                }
                return 0;

            case Win32.WM_DPICHANGED:
                // Use the suggested window bounds when the monitor scale changes.
                PixelScale = (float)Win32.HiWord(wParam) / Win32.USER_DEFAULT_DPI;
                var suggested = *(Win32.RECT*)lParam;
                Win32.SetWindowPos(hwnd, 0, suggested.Left, suggested.Top, suggested.Width, suggested.Height,
                    Win32.SWP_NOZORDER | Win32.SWP_NOACTIVATE);
                return 0;

            case Win32.WM_LBUTTONDOWN:
                // Capture ensures button releases outside the window reach this handler.
                IsDragging = true;
                (_lastX, _lastY) = (Win32.LoWord(lParam), Win32.HiWord(lParam));
                Win32.SetCapture(hwnd);
                return 0;

            case Win32.WM_LBUTTONUP:
                Win32.ReleaseCapture();   // WM_CAPTURECHANGED resets IsDragging.
                return 0;

            case Win32.WM_CAPTURECHANGED:
                IsDragging = false;
                return 0;

            case Win32.WM_MOUSEMOVE:
                if (IsDragging)
                {
                    int x = Win32.LoWord(lParam), y = Win32.HiWord(lParam);
                    MouseDrag?.Invoke(x - _lastX, y - _lastY);
                    (_lastX, _lastY) = (x, y);
                }
                return 0;

            case Win32.WM_MOUSEWHEEL:
                MouseWheel?.Invoke(Win32.HiWord(wParam));
                return 0;

            case Win32.WM_KEYDOWN:
                // Bit 30 of lParam indicates that the key was already down.
                KeyDown?.Invoke((int)wParam, (lParam & (1 << 30)) != 0);
                return 0;
        }
        return null;
    }

    private static int ScaleByDpi(int value, uint dpi) => (int)(value * dpi / Win32.USER_DEFAULT_DPI);

    public void Dispose()
    {
        if (Handle != 0)
            Win32.DestroyWindow(Handle);
        Win32.UnregisterClass(ClassName, _instance);
        s_current = null;
    }
}
