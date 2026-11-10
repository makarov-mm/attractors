# Strange Attractors — GPU particle visualizer

[![GitHub Sponsors](https://img.shields.io/github/sponsors/makarov-mm?style=flat&logo=github)](https://github.com/sponsors/makarov-mm)
[![License](https://img.shields.io/badge/license-MIT-blue)](LICENSE)
![C#](https://img.shields.io/badge/C%23-239120)
![OpenGL](https://img.shields.io/badge/OpenGL-5586A4?logo=opengl&logoColor=white)
![Windows](https://img.shields.io/badge/Windows-0078D6?logo=windows&logoColor=white)
[![LinkedIn](https://img.shields.io/badge/LinkedIn-0A66C2?logo=linkedin&logoColor=white)](https://www.linkedin.com/in/makarov-mm/)
[![Threads](https://img.shields.io/badge/Threads-000000?logo=threads&logoColor=white)](https://www.threads.net/@m.m.makarov)
[![Instagram](https://img.shields.io/badge/Instagram-E4405F?logo=instagram&logoColor=white)](https://www.instagram.com/m.m.makarov/)

A real-time visualizer of chaotic dynamical systems. Roughly one million particles
are integrated **entirely on the GPU** through eight classic strange attractors
(Lorenz, Aizawa, Thomas, Halvorsen, Dadras, Chen-Lee, Rössler, Lorenz-84) and
rendered as additive point sprites coloured by velocity.

Written in pure C# with **zero external dependencies** — no OpenTK, no GLFW,
no GLM. The Win32 window, the WGL context and every OpenGL 3.3 Core entry point
are bound by hand via P/Invoke.

![attractor](screenshot.png)

## Highlights

- **GPU integration via transform feedback.** Each frame the update program reads
  particle states from one buffer, performs a classic 4th-order Runge–Kutta step
  of the selected ODE inside a vertex shader, and writes the new state into a
  second buffer. The two buffers ping-pong; the CPU never touches the particles —
  even the initial cloud is scattered on the GPU by the same program. This keeps
  ~1M particles animating at vsync with the integrator running on the GPU.
- **One specialised program per attractor.** Each system's right-hand side is a
  short GLSL snippet stored next to its parameters in `Attractors.All`; at start-up
  it is spliced into the RK4 template and compiled into its own program, with the
  step size, escape radius and seed cloud baked in as constants. No runtime
  `switch`, no index that has to match a shader branch.
- **Self-healing cloud.** Particles that leave the escape radius, overflow to
  infinity or hit `NaN` are respawned near the system's centre using an in-shader
  PCG hash, so the cloud stays alive indefinitely.
- **Raw WGL bootstrap.** A throwaway legacy context is created only to reach
  `wglCreateContextAttribsARB`, which then produces a 3.3 Core profile context.
  Modern entry points are resolved through `wglGetProcAddress` with a fallback to
  `GetProcAddress` on `opengl32.dll` and called through C# function pointers
  (`delegate* unmanaged`) — no delegates, no runtime marshalling.
- **AOT-ready interop.** All Win32/WGL calls are source-generated `LibraryImport`s
  with blittable structs, and the window procedure is an `[UnmanagedCallersOnly]`
  function pointer, so the app also publishes as a single native executable.
- **HDR rendering with ACES tone mapping.** Particles accumulate additively into
  an `RGBA16F` framebuffer; a full-screen pass then applies exposure, ACES filmic
  tone mapping and gamma. This is what keeps a million overlapping additive points
  from collapsing into a flat white blob — dense cores stay bright but keep their
  colour and structure. Exposure is adjustable live.
- **High-DPI aware.** Per-monitor DPI awareness (v2): the window opens at the same
  logical size on any display, follows monitor changes, and point sprites scale
  with the DPI.
- **Velocity-mapped palette** with additive (`GL_ONE, GL_ONE`) blending for a
  glowing, volumetric look.

## Architecture

| File | Responsibility |
|------|----------------|
| `Program.cs`        | Entry point: builds the window, context and renderers; reports fatal errors |
| `Visualizer.cs`     | Main loop, attractor selection, keyboard and camera control |
| `MainWindow.cs`     | Win32 window: message pump, mouse capture, wheel, DPI, minimise |
| `WglContext.cs`     | Pixel format and the OpenGL 3.3 Core context |
| `Gl.cs`             | OpenGL loader (function pointers) and shader/program building |
| `Win32.cs`          | Win32 / GDI / WGL `LibraryImport` declarations and structs |
| `ParticleSystem.cs` | Ping-pong particle buffers, per-attractor update programs, transform-feedback step and GPU seeding |
| `Renderer.cs`       | Point-sprite pass into the HDR target and the tone-map pass |
| `Shaders.cs`        | GLSL: the RK4 update template and the render / tone-map shaders |
| `Attractors.cs`     | The systems: equations (GLSL) and host-side parameters |
| `OrbitCamera.cs`    | Orbit camera; OpenGL-style projection on top of `System.Numerics` |

Adding a new attractor is a single row in `Attractors.All`: its equations as a GLSL
snippet plus step size, escape radius, seed cloud and camera framing.

## Controls

| Input | Action |
|-------|--------|
| `Space` / `Backspace` | next / previous attractor |
| `1` … `8` | select attractor directly |
| Left-drag | orbit camera |
| Mouse wheel | zoom |
| `A` | toggle auto-rotation |
| `R` | reseed the particle cloud |
| `P` | pause / resume integration |
| `+` / `-` | exposure |
| `Esc` | quit |

## Build & run

Requires the .NET 10 SDK and a Windows GPU/driver exposing OpenGL 3.3 Core.

```
dotnet run -c Release
```

or open `StrangeAttractors.slnx` in Visual Studio 2026 and run (x64).

Native AOT build (single self-contained executable; needs the C++ build tools):

```
dotnet publish -c Release -r win-x64 -p:PublishAot=true
```

## Notes on numerics

Each system uses a fixed RK4 step sized to its dynamics (`Attractor.Dt`), with two
sub-steps per frame for smoothness. Parameters are the canonical literature values.
Seeding is a uniform random box around each system's centre; for dissipative
chaotic flows nearly every trajectory is drawn onto the strange attractor within a
fraction of a second, which is what fills out the characteristic shapes.

## License

MIT License

Copyright (c) 2026 Mykhailo Makarov

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.

## Support

If you found this project interesting or useful, you can support my work:

[![GitHub Sponsors](https://img.shields.io/github/sponsors/makarov-mm?style=flat&logo=github)](https://github.com/sponsors/makarov-mm)
