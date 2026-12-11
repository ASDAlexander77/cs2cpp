namespace Ll2NativeTests
{
    using System;
    using System.Diagnostics;
    using System.IO;
    using Il2Native.Logic;
    using Microsoft.VisualStudio.TestTools.UnitTesting;

    /// <summary>
    /// Tests which do not need anything but this repository
    /// </summary>
    [TestClass]
    public class SmokeTests
    {
        private const string HelloWorld = @"
using System;

class X {
    public static int Main (string [] args)
    {
        Console.WriteLine (""Hello, World!"");
        return 0;
    }
}";

        private static string output;

        [ClassInitialize]
        public static void Initialize(TestContext context)
        {
            output = Path.Combine(AppContext.BaseDirectory, "SmokeTests");
            Directory.CreateDirectory(output);

            var coreLibProject = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "CoreLib", "CoreLib.csproj"));
            Assert.IsTrue(Il2Converter.Convert(coreLibProject, output, new[] { "release" }));

            var helloWorld = Path.Combine(output, "HelloWorld.cs");
            File.WriteAllText(helloWorld, HelloWorld);
            Assert.IsTrue(Il2Converter.Convert(helloWorld, output, new[] { "release", "corelib:CoreLib" }));
        }

        [TestMethod]
        public void Generates_Cpp()
        {
            foreach (var path in new[] { "CoreLib/src/CoreLib.h", "CoreLib/src/System/Int32.cpp", "CoreLib/impl/System/GC.cpp", "CoreLib/CMakeLists.txt", "HelloWorld/src/X.cpp", "HelloWorld/CMakeLists.txt" })
            {
                Assert.IsTrue(File.Exists(Path.Combine(output, path)), path);
            }
        }

        /// <summary>
        /// Requires Visual Studio with C++ tools on Windows, or CMake and GCC
        /// </summary>
        [TestMethod]
        [TestCategory("Native")]
        public void Builds_And_Runs_HelloWorld()
        {
            var windows = OperatingSystem.IsWindows();
            var script = windows ? "_vs_release.bat" : "_gcc_release.sh";
            Run("CoreLib", "build_prerequisite" + script);
            Run("CoreLib", "build" + script);
            Run("HelloWorld", "build" + script);

            var exe = windows ? "__build_win32_release/Release/HelloWorld.exe" : "__build_linux_release/HelloWorld";
            Assert.AreEqual("Hello, World!", Execute(Path.Combine(output, "HelloWorld", exe), string.Empty).Trim());
        }

        private static void Run(string project, string script)
        {
            var path = Path.Combine(output, project, script);
            if (OperatingSystem.IsWindows())
            {
                Execute("cmd.exe", "/c \"" + path + "\"");
            }
            else
            {
                Execute("sh", "\"" + path + "\"");
            }
        }

        private static string Execute(string fileName, string arguments)
        {
            var info = new ProcessStartInfo(fileName, arguments) { RedirectStandardOutput = true, UseShellExecute = false };

            // these are set by the test host and break the build of C++ projects
            info.Environment.Remove("MSBuildSDKsPath");
            info.Environment.Remove("MSBuildExtensionsPath");
            info.Environment.Remove("MSBUILD_EXE_PATH");
            info.Environment.Remove("MSBuildLoadMicrosoftTargetsReadOnly");

            using (var process = Process.Start(info))
            {
                var text = process.StandardOutput.ReadToEnd();
                process.WaitForExit();
                Assert.AreEqual(0, process.ExitCode, text);
                return text;
            }
        }
    }
}
