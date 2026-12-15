using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Rnnoise;

/// <summary>
/// On WebAssembly the native code is statically linked into the app
/// (see buildTransitive/Rnnoise.targets), so the library to load is
/// "__Internal" rather than the on-disk name "rnnoise". Everywhere else
/// there is no such library, the load fails, and default probing of
/// runtimes/&lt;rid&gt;/native/ applies.
/// This avoids OperatingSystem.IsWasm()/IsWasi(), which are not in the
/// net8.0 reference assemblies this library targets.
/// </summary>
internal static class NativeLibraryResolver
{
    [ModuleInitializer]
    internal static void Initialize()
    {
        try
        {
            NativeLibrary.SetDllImportResolver(
                typeof(Denoiser).Assembly,
                static (string libraryName, Assembly assembly, DllImportSearchPath? searchPath) =>
                {
                    if (libraryName == "rnnoise")
                    {
                        try
                        {
                            return NativeLibrary.Load("__Internal");
                        }
                        catch (Exception)
                        {
                            return IntPtr.Zero;
                        }
                    }
                    return IntPtr.Zero;
                });
        }
        catch (Exception)
        {
            // Resolver registration is best-effort; default DllImport
            // probing still applies afterwards.
        }
    }
}
