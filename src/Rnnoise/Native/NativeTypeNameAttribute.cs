// NativeTypeNameAttribute is emitted by ClangSharpPInvokeGenerator to record
// the original C type spelling. It is a compile-time annotation only and has
// no runtime effect. Defined here because it is not present in the net8.0
// reference assemblies this project targets.
using System;

namespace System.Runtime.InteropServices
{
    [AttributeUsage(AttributeTargets.All)]
    internal sealed class NativeTypeNameAttribute(string name) : Attribute
    {
        public string Name { get; } = name;
    }
}
