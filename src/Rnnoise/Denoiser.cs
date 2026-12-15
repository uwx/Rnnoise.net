using System;
using Rnnoise.Native;

namespace Rnnoise;

/// <summary>
/// A stateful RNNoise denoiser. Processes fixed-size frames of 48 kHz
/// mono float samples (see <see cref="FrameSize"/>).
/// Not thread-safe: use one instance per thread, or serialize calls.
/// Dispose before disposing any <see cref="RnnoiseModel"/> it was created with.
/// </summary>
public sealed unsafe class Denoiser : IDisposable
{
    private static readonly int cachedFrameSize = NativeMethods.rnnoise_get_frame_size();

    private DenoiseState* _state;

    /// <summary>Number of float samples in one frame (480 at 48 kHz).</summary>
    public static int FrameSize => cachedFrameSize;

    /// <summary>Creates a denoiser using RNNoise's built-in default model.</summary>
    public Denoiser() : this(null)
    {
    }

    /// <summary>Creates a denoiser using a custom model. The model must outlive this instance.</summary>
    public Denoiser(RnnoiseModel? model)
    {
        _state = NativeMethods.rnnoise_create(model == null ? null : model.Pointer);
        if (_state == null)
        {
            throw new InvalidOperationException("rnnoise_create failed (out of memory?).");
        }
    }

    /// <summary>
    /// Denoises one frame. Both spans must be exactly <see cref="FrameSize"/> long.
    /// </summary>
    /// <returns>Voice probability in the range [0, 1].</returns>
    public float ProcessFrame(ReadOnlySpan<float> input, Span<float> output)
    {
        ThrowIfDisposed();
        if (input.Length != FrameSize)
        {
            throw new ArgumentException($"Input must be exactly FrameSize ({FrameSize}) samples, got {input.Length}.", nameof(input));
        }
        if (output.Length != FrameSize)
        {
            throw new ArgumentException($"Output must be exactly FrameSize ({FrameSize}) samples, got {output.Length}.", nameof(output));
        }
        fixed (float* inPtr = input)
        fixed (float* outPtr = output)
        {
            return NativeMethods.rnnoise_process_frame(_state, outPtr, inPtr);
        }
    }

    /// <summary>Denoises one frame in place. The span must be exactly <see cref="FrameSize"/> long.</summary>
    /// <returns>Voice probability in the range [0, 1].</returns>
    public float ProcessFrameInPlace(Span<float> frame)
    {
        ThrowIfDisposed();
        if (frame.Length != FrameSize)
        {
            throw new ArgumentException($"Frame must be exactly FrameSize ({FrameSize}) samples, got {frame.Length}.", nameof(frame));
        }
        fixed (float* ptr = frame)
        {
            return NativeMethods.rnnoise_process_frame(_state, ptr, ptr);
        }
    }

    public void Dispose()
    {
        if (_state != null)
        {
            NativeMethods.rnnoise_destroy(_state);
            _state = null;
        }
    }

    private void ThrowIfDisposed()
    {
        if (_state == null)
        {
            throw new ObjectDisposedException(nameof(Denoiser));
        }
    }
}
