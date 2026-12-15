using System;
using System.IO;
using System.Text;
using Rnnoise.Native;

namespace Rnnoise;

/// <summary>
/// A custom RNNoise model. The built-in default model is sufficient for
/// most uses; load a custom one only if you have a trained model file.
/// Must be disposed after every <see cref="Denoiser"/> created from it.
/// </summary>
public sealed unsafe class RnnoiseModel : IDisposable
{
    private RNNModel* _model;

    private RnnoiseModel(RNNModel* model)
    {
        _model = model;
    }

    internal RNNModel* Pointer => _model;

    /// <summary>Loads a model from a file. Throws FileNotFoundException if it does not exist.</summary>
    public static RnnoiseModel FromFile(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        // Upstream rnnoise_model_from_filename dereferences a NULL FILE*
        // when fopen fails, so check existence here instead of crashing.
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("RNNoise model file not found.", path);
        }
        byte[] bytes = new byte[Encoding.UTF8.GetByteCount(path) + 1];
        Encoding.UTF8.GetBytes(path, bytes);
        fixed (byte* ptr = bytes)
        {
            RNNModel* model = NativeMethods.rnnoise_model_from_filename((sbyte*)ptr);
            if (model == null)
            {
                throw new InvalidOperationException($"Failed to load RNNoise model from '{path}'.");
            }
            return new RnnoiseModel(model);
        }
    }

    /// <summary>
    /// Loads a model from a memory buffer. RNNoise keeps a reference to the
    /// buffer only during loading; freeing the span after this call is safe
    /// in current upstream versions, but keep it alive until the returned
    /// model is disposed to be safe against upstream changes.
    /// </summary>
    public static RnnoiseModel FromBuffer(ReadOnlySpan<byte> buffer)
    {
        if (buffer.IsEmpty)
        {
            throw new ArgumentException("Model buffer must not be empty.", nameof(buffer));
        }
        fixed (byte* ptr = buffer)
        {
            RNNModel* model = NativeMethods.rnnoise_model_from_buffer(ptr, buffer.Length);
            if (model == null)
            {
                throw new InvalidOperationException("Failed to load RNNoise model from buffer.");
            }
            return new RnnoiseModel(model);
        }
    }

    public void Dispose()
    {
        if (_model != null)
        {
            NativeMethods.rnnoise_model_free(_model);
            _model = null;
        }
    }
}
