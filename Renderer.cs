using System.Numerics;

namespace StrangeAttractors;

// Двухпроходный рендер: точки копятся аддитивно во float-буфер (RGBA16F),
// затем полноэкранный проход делает экспозицию, ACES и гамму. Без этого
// миллион аддитивных точек пересвечивает картинку в плоский белый.
internal sealed class Renderer : IDisposable
{
    private readonly uint _points;
    private readonly uint _tonemap;
    private readonly uint _emptyVao;
    private readonly int _uMvp, _uPointSize, _uPixelScale, _uSpeedScale, _uIntensity, _uExposure;

    private uint _fbo, _hdrTexture;
    private int _width, _height;

    public Renderer()
    {
        _points = Gl.BuildProgram(Shaders.RenderVs, Shaders.RenderFs);
        _tonemap = Gl.BuildProgram(Shaders.FullscreenVs, Shaders.TonemapFs);
        _emptyVao = Gl.GenVertexArray();

        _uMvp = Gl.GetUniformLocation(_points, "uMVP");
        _uPointSize = Gl.GetUniformLocation(_points, "uPointSize");
        _uPixelScale = Gl.GetUniformLocation(_points, "uPixelScale");
        _uSpeedScale = Gl.GetUniformLocation(_points, "uSpeedScale");
        _uIntensity = Gl.GetUniformLocation(_points, "uIntensity");
        _uExposure = Gl.GetUniformLocation(_tonemap, "uExposure");

        Gl.UseProgram(_tonemap);
        Gl.Uniform1(Gl.GetUniformLocation(_tonemap, "uHdr"), 0);   // текстурный блок 0
        Gl.UseProgram(0);

        Gl.Enable(Gl.PROGRAM_POINT_SIZE);
        Gl.BlendFunc(Gl.ONE, Gl.ONE);
        Gl.ClearColor(0f, 0f, 0f, 1f);
    }

    public float PointSize { get; set; } = 80f;
    public float Intensity { get; set; } = 0.10f;
    public float Exposure { get; set; } = 0.45f;

    // Полный кадр: частицы в HDR-буфер, затем тон-маппинг на экран.
    public void Draw(ParticleSystem particles, in Matrix4x4 viewProjection, float speedScale,
                     int width, int height, float pixelScale)
    {
        EnsureTarget(width, height);

        // Проход 1: аддитивное накопление точек в float-буфер.
        Gl.BindFramebuffer(Gl.FRAMEBUFFER, _fbo);
        Gl.Viewport(0, 0, width, height);
        Gl.Clear(Gl.COLOR_BUFFER_BIT);

        Gl.UseProgram(_points);
        Gl.UniformMatrix4(_uMvp, viewProjection);
        Gl.Uniform1(_uPointSize, PointSize);
        Gl.Uniform1(_uPixelScale, pixelScale);
        Gl.Uniform1(_uSpeedScale, speedScale);
        Gl.Uniform1(_uIntensity, Intensity);

        Gl.Enable(Gl.BLEND);
        Gl.BindVertexArray(particles.CurrentVao);
        Gl.DrawArrays(Gl.POINTS, 0, particles.Count);
        Gl.Disable(Gl.BLEND);

        // Проход 2: тон-маппинг на экран. Треугольник закрывает весь кадр,
        // поэтому очищать экран не нужно.
        Gl.BindFramebuffer(Gl.FRAMEBUFFER, 0);
        Gl.UseProgram(_tonemap);
        Gl.Uniform1(_uExposure, Exposure);
        Gl.ActiveTexture(Gl.TEXTURE0);
        Gl.BindTexture(Gl.TEXTURE_2D, _hdrTexture);
        Gl.BindVertexArray(_emptyVao);
        Gl.DrawArrays(Gl.TRIANGLES, 0, 3);
        Gl.BindVertexArray(0);
    }

    // Создаёт или пересоздаёт HDR-текстуру под размер окна.
    private void EnsureTarget(int width, int height)
    {
        if (_fbo != 0 && width == _width && height == _height)
            return;

        if (_hdrTexture != 0)
            Gl.DeleteTexture(_hdrTexture);
        _hdrTexture = Gl.GenTexture();
        Gl.BindTexture(Gl.TEXTURE_2D, _hdrTexture);
        Gl.TexImage2D(Gl.TEXTURE_2D, Gl.RGBA16F, width, height, Gl.RGBA, Gl.FLOAT);
        Gl.TexParameter(Gl.TEXTURE_2D, Gl.TEXTURE_MIN_FILTER, Gl.LINEAR);
        Gl.TexParameter(Gl.TEXTURE_2D, Gl.TEXTURE_MAG_FILTER, Gl.LINEAR);
        Gl.TexParameter(Gl.TEXTURE_2D, Gl.TEXTURE_WRAP_S, Gl.CLAMP_TO_EDGE);
        Gl.TexParameter(Gl.TEXTURE_2D, Gl.TEXTURE_WRAP_T, Gl.CLAMP_TO_EDGE);

        if (_fbo == 0)
            _fbo = Gl.GenFramebuffer();
        Gl.BindFramebuffer(Gl.FRAMEBUFFER, _fbo);
        Gl.FramebufferTexture2D(Gl.FRAMEBUFFER, Gl.COLOR_ATTACHMENT0, Gl.TEXTURE_2D, _hdrTexture, 0);
        uint status = Gl.CheckFramebufferStatus(Gl.FRAMEBUFFER);
        Gl.BindFramebuffer(Gl.FRAMEBUFFER, 0);
        if (status != Gl.FRAMEBUFFER_COMPLETE)
            throw new InvalidOperationException($"HDR-буфер {width}x{height} неполный (0x{status:X}).");

        (_width, _height) = (width, height);
    }

    public void Dispose()
    {
        Gl.DeleteProgram(_points);
        Gl.DeleteProgram(_tonemap);
        Gl.DeleteVertexArray(_emptyVao);
        if (_fbo != 0)
            Gl.DeleteFramebuffer(_fbo);
        if (_hdrTexture != 0)
            Gl.DeleteTexture(_hdrTexture);
    }
}
