using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;

namespace StrangeAttractors;

// Окно Win32 без WinForms: регистрация класса, создание, очередь сообщений,
// мышь (с захватом), колесо, клавиатура, DPI и сворачивание.
internal sealed unsafe class MainWindow : IDisposable
{
    private const string ClassName = "StrangeAttractorsWindow";
    private const uint WM_QUIT = 0x0012;

    // WndProc статический (указатель на функцию), а окно у приложения одно.
    private static MainWindow? s_current;

    private readonly nint _instance;
    private ExceptionDispatchInfo? _pendingError;   // исключение из WndProc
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
                throw new InvalidOperationException("RegisterClassEx не удался.");
        }

        // Клиентская область width x height в логических пикселях:
        // приложение DPI-aware (Per-Monitor V2, см. app.manifest).
        uint dpi = Win32.GetDpiForSystem();
        var rect = new Win32.RECT { Right = ScaleByDpi(width, dpi), Bottom = ScaleByDpi(height, dpi) };
        Win32.AdjustWindowRectExForDpi(ref rect, Win32.WS_OVERLAPPEDWINDOW, false, 0, dpi);

        Handle = Win32.CreateWindowEx(0, ClassName, title, Win32.WS_OVERLAPPEDWINDOW | Win32.WS_VISIBLE,
            Win32.CW_USEDEFAULT, Win32.CW_USEDEFAULT, rect.Width, rect.Height, 0, 0, _instance, 0);
        if (Handle == 0)
        {
            Win32.UnregisterClass(ClassName, _instance);
            throw new InvalidOperationException("CreateWindowEx не удался.");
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

    public event Action<int, bool>? KeyDown;    // виртуальный код, автоповтор
    public event Action<int, int>? MouseDrag;   // сдвиг в пикселях при зажатой левой кнопке
    public event Action<int>? MouseWheel;       // 120 = одна «зарубка» колеса

    public void Close() => IsOpen = false;

    // Обрабатывает накопившиеся сообщения. Исключение из обработчика
    // перебрасывается здесь, в обычном управляемом коде.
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

    // Спит до следующего сообщения (когда рисовать нечего).
    public static void WaitForMessage() => Win32.WaitMessage();

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static nint WndProc(nint hwnd, uint msg, nint wParam, nint lParam)
    {
        var window = s_current;
        if (window == null)
            return Win32.DefWindowProc(hwnd, msg, wParam, lParam);

        // Исключение не может пересечь границу неуправляемого вызова:
        // запоминаем его и перебрасываем в PumpMessages.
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

    // null — сообщение не обработано, отдать DefWindowProc.
    private nint? ProcessMessage(nint hwnd, uint msg, nint wParam, nint lParam)
    {
        switch (msg)
        {
            case Win32.WM_CLOSE:
                IsOpen = false;   // окно уничтожит Dispose после выхода из цикла
                return 0;

            case Win32.WM_DESTROY:
                Win32.PostQuitMessage(0);
                return 0;

            case Win32.WM_ERASEBKGND:
                return 1;         // фон целиком рисует OpenGL

            case Win32.WM_SIZE:
                IsMinimized = wParam == Win32.SIZE_MINIMIZED;
                if (!IsMinimized)
                {
                    ClientWidth = Math.Max(1, (int)(lParam & 0xFFFF));
                    ClientHeight = Math.Max(1, (int)((lParam >> 16) & 0xFFFF));
                }
                return 0;

            case Win32.WM_DPICHANGED:
                // Монитор с другим масштабом: система предлагает новый прямоугольник окна.
                PixelScale = (float)Win32.HiWord(wParam) / Win32.USER_DEFAULT_DPI;
                var suggested = *(Win32.RECT*)lParam;
                Win32.SetWindowPos(hwnd, 0, suggested.Left, suggested.Top, suggested.Width, suggested.Height,
                    Win32.SWP_NOZORDER | Win32.SWP_NOACTIVATE);
                return 0;

            case Win32.WM_LBUTTONDOWN:
                // Захват мыши: отпускание кнопки за пределами окна тоже придёт сюда.
                IsDragging = true;
                (_lastX, _lastY) = (Win32.LoWord(lParam), Win32.HiWord(lParam));
                Win32.SetCapture(hwnd);
                return 0;

            case Win32.WM_LBUTTONUP:
                Win32.ReleaseCapture();   // IsDragging сбросит WM_CAPTURECHANGED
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
                // Бит 30 lParam: клавиша уже была нажата (автоповтор).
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
