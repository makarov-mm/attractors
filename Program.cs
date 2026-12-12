using StrangeAttractors;

// Integrate roughly one million particles (2^20) on the GPU.
const int ParticleCount = 1 << 20;

try
{
    // Dispose resources in reverse order, including when a later constructor throws.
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
    // Show failures in a dialog because this executable has no console.
    Win32.MessageBox(0, e.Message, "Strange Attractors", Win32.MB_ICONERROR);
    return 1;
}
