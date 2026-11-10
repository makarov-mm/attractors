using System.Diagnostics;

namespace StrangeAttractors;

// Логика приложения: выбор аттрактора, камера, управление, главный цикл.
internal sealed class Visualizer
{
    private const int StepsPerFrame = 2;          // подшагов RK4 на кадр
    private const float AutoRotateSpeed = 0.21f;  // рад/с (как прежние 0.0035 рад/кадр при 60 Гц)

    private readonly MainWindow _window;
    private readonly WglContext _context;
    private readonly ParticleSystem _particles;
    private readonly Renderer _renderer;
    private readonly OrbitCamera _camera = new();

    private int _current;
    private bool _paused;
    private bool _autoRotate = true;

    public Visualizer(MainWindow window, WglContext context, ParticleSystem particles, Renderer renderer)
    {
        (_window, _context, _particles, _renderer) = (window, context, particles, renderer);
        _window.KeyDown += OnKey;
        _window.MouseDrag += _camera.Orbit;
        _window.MouseWheel += delta => _camera.Zoom(delta, Current.ViewRadius * 0.02f, Current.ViewRadius * 20f);
        Select(0);
    }

    private Attractor Current => Attractors.All[_current];

    public void Run()
    {
        var clock = Stopwatch.StartNew();
        var last = clock.Elapsed;
        while (true)
        {
            _window.PumpMessages();
            if (!_window.IsOpen)
                break;
            if (_window.IsMinimized)
            {
                MainWindow.WaitForMessage();   // свёрнуто — не крутим цикл впустую
                continue;
            }

            var now = clock.Elapsed;
            float dt = (float)Math.Min((now - last).TotalSeconds, 0.1);   // без скачка после паузы
            last = now;

            if (!_paused)
                for (int i = 0; i < StepsPerFrame; i++)
                    _particles.Step(_current);

            if (_autoRotate && !_window.IsDragging)
                _camera.Yaw += AutoRotateSpeed * dt;

            DrawFrame();
        }
    }

    private void DrawFrame()
    {
        var a = Current;
        float aspect = (float)_window.ClientWidth / _window.ClientHeight;
        var viewProjection = _camera.ViewProjection(aspect, near: a.ViewRadius * 0.02f, far: a.ViewRadius * 40f);
        // Шкала скорости для палитры — под характерный размер системы.
        float speedScale = 1f / (a.ViewRadius * 0.6f);
        _renderer.Draw(_particles, viewProjection, speedScale, _window.ClientWidth, _window.ClientHeight, _window.PixelScale);
        _context.SwapBuffers();
    }

    private void Select(int index)
    {
        int count = Attractors.All.Length;
        _current = (index % count + count) % count;
        var a = Current;
        _particles.Reseed(_current);
        _camera.Target = a.Center;
        _camera.Distance = a.ViewRadius * 2.4f;
        _window.Title = $"Strange Attractors — [{_current + 1}/{count}] {a.Name}   " +
                        $"(Space next, 1-{Math.Min(count, 9)} select, R reseed, A auto-rot, P pause, +/- exposure, drag/wheel camera)";
    }

    private void OnKey(int key, bool repeat)
    {
        // Экспозиция меняется плавно при удержании клавиши.
        switch (key)
        {
            case Win32.VK_OEM_PLUS or Win32.VK_ADD:
                _renderer.Exposure = Math.Min(8f, _renderer.Exposure * 1.15f);
                return;
            case Win32.VK_OEM_MINUS or Win32.VK_SUBTRACT:
                _renderer.Exposure = Math.Max(0.05f, _renderer.Exposure / 1.15f);
                return;
        }

        // Остальное — переключатели: автоповтор их не дёргает.
        if (repeat)
            return;
        switch (key)
        {
            case Win32.VK_ESCAPE: _window.Close(); break;
            case Win32.VK_SPACE: Select(_current + 1); break;
            case Win32.VK_BACK: Select(_current - 1); break;
            case 'R': Select(_current); break;
            case 'A': _autoRotate = !_autoRotate; break;
            case 'P': _paused = !_paused; break;
            case >= '1' and <= '9' when key - '1' < Attractors.All.Length: Select(key - '1'); break;
        }
    }
}
