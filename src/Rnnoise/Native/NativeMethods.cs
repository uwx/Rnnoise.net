using System.Runtime.InteropServices;

namespace Rnnoise.Native
{
    public partial struct DenoiseState
    {
    }

    public partial struct RNNModel
    {
    }

    public static unsafe partial class NativeMethods
    {
        [DllImport("rnnoise", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        public static extern int rnnoise_get_size();

        [DllImport("rnnoise", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        public static extern int rnnoise_get_frame_size();

        [DllImport("rnnoise", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        public static extern int rnnoise_init(DenoiseState* st, RNNModel* model);

        [DllImport("rnnoise", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        public static extern DenoiseState* rnnoise_create(RNNModel* model);

        [DllImport("rnnoise", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        public static extern void rnnoise_destroy(DenoiseState* st);

        [DllImport("rnnoise", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        public static extern float rnnoise_process_frame(DenoiseState* st, float* @out, [NativeTypeName("const float *")] float* @in);

        [DllImport("rnnoise", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        public static extern RNNModel* rnnoise_model_from_buffer([NativeTypeName("const void *")] void* ptr, int len);

        [DllImport("rnnoise", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        public static extern RNNModel* rnnoise_model_from_filename([NativeTypeName("const char *")] sbyte* filename);

        [DllImport("rnnoise", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        public static extern void rnnoise_model_free(RNNModel* model);
    }
}
