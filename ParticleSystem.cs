namespace StrangeAttractors;

// Transform feedback integrates particles entirely on the GPU.
// Each pass reads from one buffer and writes to the other, then swaps them.
// The same pass seeds the cloud when uReseed is set, avoiding an initial
// upload of particle positions.
internal sealed class ParticleSystem : IDisposable
{
    private const int FloatsPerParticle = 4;   // xyz = position, w = speed

    private readonly uint[] _buffers = new uint[2];
    private readonly uint[] _vaos = new uint[2];
    private readonly UpdateProgram[] _programs;
    private int _src;
    private uint _seed;

    // Each attractor has its own compiled equations and cached uniform locations.
    private readonly record struct UpdateProgram(uint Id, int Seed, int Reseed);

    public ParticleSystem(int count, IReadOnlyList<Attractor> attractors)
    {
        Count = count;
        _programs = [.. attractors.Select(CompileUpdate)];

        for (int i = 0; i < 2; i++)
        {
            _buffers[i] = Gl.GenBuffer();
            _vaos[i] = Gl.GenVertexArray();
            Gl.BindVertexArray(_vaos[i]);
            Gl.BindBuffer(Gl.ARRAY_BUFFER, _buffers[i]);
            Gl.BufferData(Gl.ARRAY_BUFFER, (long)count * FloatsPerParticle * sizeof(float), Gl.DYNAMIC_COPY);
            Gl.EnableVertexAttribArray(0);
            Gl.VertexAttribPointer(0, FloatsPerParticle, Gl.FLOAT, false, 0, 0);
        }
        Gl.BindVertexArray(0);
    }

    public int Count { get; }

    // VAO containing the current particle state.
    public uint CurrentVao => _vaos[_src];

    // Redistribute particles inside a cube around the system center.
    public void Reseed(int attractor) => Run(attractor, reseed: true);

    // Advance every particle by one RK4 step.
    public void Step(int attractor) => Run(attractor, reseed: false);

    private void Run(int attractor, bool reseed)
    {
        var program = _programs[attractor];
        int dst = 1 - _src;

        Gl.UseProgram(program.Id);
        Gl.Uniform1(program.Seed, ++_seed);
        Gl.Uniform1(program.Reseed, reseed ? 1 : 0);

        Gl.Enable(Gl.RASTERIZER_DISCARD);
        Gl.BindVertexArray(_vaos[_src]);
        Gl.BindBufferBase(Gl.TRANSFORM_FEEDBACK_BUFFER, 0, _buffers[dst]);
        Gl.BeginTransformFeedback(Gl.POINTS);
        Gl.DrawArrays(Gl.POINTS, 0, Count);
        Gl.EndTransformFeedback();
        Gl.BindBufferBase(Gl.TRANSFORM_FEEDBACK_BUFFER, 0, 0);
        Gl.BindVertexArray(0);
        Gl.Disable(Gl.RASTERIZER_DISCARD);

        _src = dst;
    }

    private static UpdateProgram CompileUpdate(Attractor a)
    {
        uint id = Gl.BuildProgram(Shaders.Update(a), Shaders.UpdateFs, feedbackVarying: "vOut");
        return new UpdateProgram(id, Gl.GetUniformLocation(id, "uSeed"), Gl.GetUniformLocation(id, "uReseed"));
    }

    public void Dispose()
    {
        foreach (var program in _programs)
            Gl.DeleteProgram(program.Id);
        foreach (uint vao in _vaos)
            Gl.DeleteVertexArray(vao);
        foreach (uint buffer in _buffers)
            Gl.DeleteBuffer(buffer);
    }
}
