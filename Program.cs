using StrangeAttractors;

// Примерно миллион частиц (2^20), интегрируемых на GPU.
const int ParticleCount = 1 << 20;

try
{
    // using-объявления освобождают ресурсы в обратном порядке, в том числе
    // если упал конструктор одного из следующих объектов.
    using var window = new MainWindow("Strange Attractors", 1280, 800);
    using var context = new WglContext(window.Handle);
    Gl.SwapInterval(1);   // vsync
    using var particles = new ParticleSystem(ParticleCount, Attractors.All);
    using var renderer = new Renderer();
    new Visualizer(window, context, particles, renderer).Run();
    return 0;
}
catch (Exception e)
{
    // WinExe без консоли: без окна с ошибкой приложение просто исчезло бы.
    Win32.MessageBox(0, e.Message, "Strange Attractors", Win32.MB_ICONERROR);
    return 1;
}
