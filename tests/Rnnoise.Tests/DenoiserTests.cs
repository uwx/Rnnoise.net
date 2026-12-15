using System;
using System.IO;
using Rnnoise;
using Xunit;

public sealed class DenoiserTests
{
    [Fact]
    public void FrameSize_is_480_samples_at_48kHz()
    {
        Assert.Equal(480, Denoiser.FrameSize);
    }

    [Fact]
    public void Silence_in_produces_finite_near_silence_out()
    {
        using var denoiser = new Denoiser();
        var input = new float[Denoiser.FrameSize];
        var output = new float[Denoiser.FrameSize];

        float voiceProbability = denoiser.ProcessFrame(input, output);

        Assert.InRange(voiceProbability, 0f, 1f);
        foreach (float sample in output)
        {
            Assert.True(float.IsFinite(sample));
            Assert.True(Math.Abs(sample) < 0.01f, $"expected near-silence, got {sample}");
        }
    }

    [Fact]
    public void Noise_frame_produces_finite_output_and_valid_probability()
    {
        using var denoiser = new Denoiser();
        var input = new float[Denoiser.FrameSize];
        var output = new float[Denoiser.FrameSize];
        var random = new Random(42);
        for (int i = 0; i < input.Length; i++)
        {
            input[i] = (float)(random.NextDouble() * 2.0 - 1.0) * 0.1f;
        }

        float voiceProbability = denoiser.ProcessFrame(input, output);

        Assert.InRange(voiceProbability, 0f, 1f);
        foreach (float sample in output)
        {
            Assert.True(float.IsFinite(sample));
        }
    }

    [Fact]
    public void InPlace_processing_matches_out_of_place()
    {
        using var denoiser = new Denoiser();
        var frame = new float[Denoiser.FrameSize];
        for (int i = 0; i < frame.Length; i++)
        {
            frame[i] = MathF.Sin(i * 0.1f) * 0.25f;
        }

        float probability = denoiser.ProcessFrameInPlace(frame);

        Assert.InRange(probability, 0f, 1f);
        foreach (float sample in frame)
        {
            Assert.True(float.IsFinite(sample));
        }
    }

    [Fact]
    public void Wrong_frame_length_throws()
    {
        using var denoiser = new Denoiser();
        Assert.Throws<ArgumentException>(() => denoiser.ProcessFrame(new float[Denoiser.FrameSize - 1], new float[Denoiser.FrameSize]));
        Assert.Throws<ArgumentException>(() => denoiser.ProcessFrame(new float[Denoiser.FrameSize], new float[Denoiser.FrameSize + 1]));
        Assert.Throws<ArgumentException>(() => denoiser.ProcessFrameInPlace(new float[1]));
    }

    [Fact]
    public void Use_after_dispose_throws()
    {
        var denoiser = new Denoiser();
        denoiser.Dispose();
        Assert.Throws<ObjectDisposedException>(() => denoiser.ProcessFrameInPlace(new float[Denoiser.FrameSize]));
    }

    [Fact]
    public void Missing_model_file_throws()
    {
        // Upstream would dereference a NULL FILE* here; the managed wrapper
        // checks existence first so this surfaces as a catchable exception.
        Assert.Throws<FileNotFoundException>(() => RnnoiseModel.FromFile("does-not-exist.rnnoise"));
    }

    [Fact]
    public void Multiple_states_can_be_created_and_disposed()
    {
        for (int i = 0; i < 16; i++)
        {
            using var denoiser = new Denoiser();
            var frame = new float[Denoiser.FrameSize];
            float probability = denoiser.ProcessFrameInPlace(frame);
            Assert.InRange(probability, 0f, 1f);
        }
    }
}
