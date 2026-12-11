// Mr Oleksandr Duzhar licenses this file to you under the MIT license.
// If you need the License file, please send an email to duzhar@googlemail.com
//
namespace Il2Native.Logic.Properties
{
    using System.IO;
    using System.Text;

    /// <summary>
    /// Access to the C++ templates embedded into the assembly.
    /// </summary>
    internal static class Resources
    {
        internal static string c_declarations => GetText("c_declarations.c");

        internal static string c_definitions => GetText("c_definitions.c");

        internal static string c_forward_declarations => GetText("c_forward_declarations.c");

        internal static string c_include => GetText("c_include.c");

        internal static string c_template_definitions => GetText("c_template_definitions.c");

        internal static string decimals => GetText("decimals.cpp");

        internal static string intrin => GetText("intrin.cpp");

        internal static string intrin_template => GetText("intrin_template.h");

        internal static string overflow => GetText("overflow.h");

        /// <summary>
        /// Zip archive with the native implementation of an assembly, or null when there is none.
        /// </summary>
        internal static Stream GetNativeImplementation(string assemblyName)
        {
            return typeof(Resources).Assembly.GetManifestResourceStream(assemblyName + ".zip");
        }

        private static string GetText(string name)
        {
            using (var stream = typeof(Resources).Assembly.GetManifestResourceStream(name))
            using (var reader = new StreamReader(stream, Encoding.UTF8))
            {
                return reader.ReadToEnd();
            }
        }
    }
}
