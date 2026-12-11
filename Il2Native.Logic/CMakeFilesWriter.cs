// Mr Oleksandr Duzhar licenses this file to you under the MIT license.
// If you need the License file, please send an email to duzhar@googlemail.com
//
namespace Il2Native.Logic
{
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using Microsoft.CodeAnalysis;

    /// <summary>
    /// Writes CMake projects and the scripts to build them.
    /// </summary>
    public class CMakeFilesWriter
    {
        private const string BdwgcVersion = "v8.2.12";

        private const string LibAtomicOpsVersion = "v7.8.4";

        private const string CMakeLists = @"cmake_minimum_required(VERSION 3.21)

project(<%target%> LANGUAGES CXX)

if (NOT CMAKE_BUILD_TYPE AND NOT CMAKE_CONFIGURATION_TYPES)
    set(CMAKE_BUILD_TYPE ""Release"")
endif()

if (CMAKE_BUILD_TYPE STREQUAL ""Debug"")
    set(BUILD_TYPE ""debug"")
else()
    set(BUILD_TYPE ""release"")
endif()

if (MSVC)
    set(BUILD_ARCH ""win32"")
elseif (WIN32)
    set(BUILD_ARCH ""mingw32"")
else()
    set(BUILD_ARCH ""linux"")
endif()

set(CMAKE_CXX_STANDARD 14)
set(CMAKE_CXX_STANDARD_REQUIRED ON)

file(GLOB_RECURSE SOURCES CONFIGURE_DEPENDS
    ""${PROJECT_SOURCE_DIR}/src/*.cpp""
    ""${PROJECT_SOURCE_DIR}/impl/*.cpp""
)

link_directories(<%links%>)

<%add_target%>

target_include_directories(<%target%> PRIVATE ""${PROJECT_SOURCE_DIR}/src"" ""${PROJECT_SOURCE_DIR}/impl"" <%include%>)

target_precompile_headers(<%target%> PRIVATE ""${PROJECT_SOURCE_DIR}/src/<%header%>.h"")

target_compile_definitions(<%target%> PRIVATE $<$<CONFIG:Debug>:DEBUG>)

if (MSVC)
    target_compile_options(<%target%> PRIVATE /MP /bigobj /wd4250 /wd4200 /wd4291 /wd4996 /wd4800)
else()
    target_compile_options(<%target%> PRIVATE -Wno-invalid-offsetof)
endif()
<%libraries%>";

        private const string LinkLibraries = @"
target_link_libraries(<%target%> PRIVATE <%references%> gc)
if (MSVC)
    target_link_options(<%target%> PRIVATE /ignore:4006 /ignore:4049 /ignore:4217)
else()
    set(THREADS_PREFER_PTHREAD_FLAG ON)
    find_package(Threads REQUIRED)
    target_link_libraries(<%target%> PRIVATE Threads::Threads ${CMAKE_DL_LIBS})
endif()
";

        private const string BatHeader = @"@echo off
setlocal
cd /d ""%~dp0""
";

        // uses cmake from PATH, or the one which comes with Visual Studio
        private const string BatFindVisualStudio = @"where cmake >nul 2>nul && goto :build
set ""VSWHERE=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe""
if not exist ""%VSWHERE%"" (echo CMake and Visual Studio are not found & exit /b 1)
set ""VSPATH=""
for /f ""usebackq delims="" %%i in (`""%VSWHERE%"" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath`) do set ""VSPATH=%%i""
if not defined VSPATH (echo Visual Studio with C++ tools is not found & exit /b 1)
call ""%VSPATH%\Common7\Tools\VsDevCmd.bat"" -no_logo -arch=x86 -host_arch=amd64 || exit /b 1
:build
";

        private const string BatVisualStudio = BatHeader + BatFindVisualStudio + @"cmake -S . -B __build_win32_<%type%> -A Win32 -DCMAKE_BUILD_TYPE=<%Type%> || exit /b 1
cmake --build __build_win32_<%type%> --config <%Type%> --parallel || exit /b 1
";

        private const string BatMinGw = BatHeader + @"cmake -S . -B __build_mingw32_<%type%> -G ""MinGW Makefiles"" -DCMAKE_BUILD_TYPE=<%Type%> || exit /b 1
cmake --build __build_mingw32_<%type%> --parallel || exit /b 1
";

        private const string ShHeader = @"#!/bin/sh
set -e
cd ""$(dirname ""$0"")""
";

        private const string ShBuild = ShHeader + @"<%compiler%>cmake -S . -B __build_linux_<%type%> -DCMAKE_BUILD_TYPE=<%Type%>
cmake --build __build_linux_<%type%> --parallel 8
";

        private const string BdwgcClone = "git clone -c advice.detachedHead=false -b " + BdwgcVersion + " --depth 1 https://github.com/ivmai/bdwgc.git bdwgc";

        private const string BdwgcOptions = "-DBUILD_SHARED_LIBS=OFF -Denable_docs=OFF -Dbuild_cord=OFF -Dinstall_headers=OFF -DCMAKE_POSITION_INDEPENDENT_CODE=ON -DCMAKE_BUILD_TYPE=<%Type%>";

        private const string BatBdwgcClone = "if not exist bdwgc (" + BdwgcClone + @" || exit /b 1)
";

        // MSVC does not have the atomic intrinsics required by bdwgc
        private const string BatLibAtomicOpsClone = "if not exist bdwgc/libatomic_ops (git clone -c advice.detachedHead=false -b " + LibAtomicOpsVersion + @" --depth 1 https://github.com/ivmai/libatomic_ops.git bdwgc/libatomic_ops || exit /b 1)
";

        private const string BatVisualStudioBdwgc = BatHeader + BatBdwgcClone + BatLibAtomicOpsClone + BatFindVisualStudio + "cmake -S bdwgc -B __build_win32_<%type%>_bdwgc -A Win32 " + BdwgcOptions + @" || exit /b 1
cmake --build __build_win32_<%type%>_bdwgc --config <%Type%> --target gc --parallel || exit /b 1
";

        private const string BatMinGwBdwgc = BatHeader + BatBdwgcClone + "cmake -S bdwgc -B __build_mingw32_<%type%>_bdwgc -G \"MinGW Makefiles\" " + BdwgcOptions + @" || exit /b 1
cmake --build __build_mingw32_<%type%>_bdwgc --target gc --parallel || exit /b 1
";

        private const string ShBdwgc = ShHeader + "[ -d bdwgc ] || " + BdwgcClone + @"
<%compiler%>cmake -S bdwgc -B __build_linux_<%type%>_bdwgc " + BdwgcOptions + @"
cmake --build __build_linux_<%type%>_bdwgc --target gc --parallel 8
";

        private readonly string folder;

        public CMakeFilesWriter(string folder)
        {
            this.folder = folder;
        }

        public void Write(AssemblyIdentity identity, ISet<AssemblyIdentity> references, bool executable, AssemblyIdentity coreLibIdentity)
        {
            this.WriteFile("CMakeLists.txt", GetCMakeLists(identity, references, executable, coreLibIdentity, false));
            this.WriteFile("CMakeLists_Dll.txt", GetCMakeLists(identity, references, executable, coreLibIdentity, true));

            // CoreLib does not have references, and it is responsible for building GC
            var isCoreLib = !references.Any();
            foreach (var type in new[] { "Debug", "Release" })
            {
                this.WriteScript("build_vs", ".bat", type, BatVisualStudio);
                this.WriteScript("build_mingw32", ".bat", type, BatMinGw);
                this.WriteScript("build_gcc", ".sh", type, ShBuild);
                this.WriteScript("build_clang", ".sh", type, ShBuild, "CC=clang CXX=clang++ ");

                if (isCoreLib)
                {
                    this.WriteScript("build_prerequisite_vs", ".bat", type, BatVisualStudioBdwgc);
                    this.WriteScript("build_prerequisite_mingw32", ".bat", type, BatMinGwBdwgc);
                    this.WriteScript("build_prerequisite_gcc", ".sh", type, ShBdwgc);
                    this.WriteScript("build_prerequisite_clang", ".sh", type, ShBdwgc, "CC=clang CXX=clang++ ");
                }
            }
        }

        private static string GetCMakeLists(AssemblyIdentity identity, ISet<AssemblyIdentity> references, bool executable, AssemblyIdentity coreLibIdentity, bool shared)
        {
            const string BuildFolder = "__build_${BUILD_ARCH}_${BUILD_TYPE}";

            var names = references.Select(a => a.Name.CleanUpNameAllUnderscore()).ToList();
            var gcOwner = coreLibIdentity != null ? "/../" + coreLibIdentity.Name.CleanUpNameAllUnderscore() : string.Empty;

            var include = names.SelectMany(n => new[] { "/../" + n + "/src", "/../" + n + "/impl" }).ToList();
            var links = names.Select(n => "/../" + n + "/" + BuildFolder).ToList();
            if (coreLibIdentity != null || !names.Any())
            {
                include.Add(gcOwner + "/bdwgc/include");
                links.Add(gcOwner + "/" + BuildFolder + "_bdwgc");
            }

            var isSharedLibrary = shared && !executable;
            var addTarget = executable
                ? "add_executable(<%target%> ${SOURCES})"
                : "add_library(<%target%> " + (isSharedLibrary ? "SHARED" : "STATIC") + " ${SOURCES})";

            var libraries = LinkLibraries.Replace("<%references%>", string.Join(" ", names.Select(n => shared ? n + "Shared" : n)));

            return CMakeLists.Replace("<%libraries%>", executable || shared ? libraries : string.Empty)
                             .Replace("<%add_target%>", addTarget)
                             .Replace("<%target%>", identity.Name.CleanUpNameAllUnderscore() + (isSharedLibrary ? "Shared" : string.Empty))
                             .Replace("<%header%>", identity.Name)
                             .Replace("<%include%>", ToProjectPaths(include))
                             .Replace("<%links%>", ToProjectPaths(links));
        }

        private static string ToProjectPaths(IEnumerable<string> paths)
        {
            return string.Join(" ", paths.Select(p => "\"${PROJECT_SOURCE_DIR}" + p + "\""));
        }

        private void WriteScript(string name, string ext, string type, string template, string compiler = "")
        {
            var typeLowerCase = type.ToLowerInvariant();
            var text = template.Replace("<%Type%>", type).Replace("<%type%>", typeLowerCase).Replace("<%compiler%>", compiler);
            this.WriteFile(name + "_" + typeLowerCase + ext, text, ext == ".bat" ? "\r\n" : "\n");
        }

        private void WriteFile(string fileName, string text, string newLine = "\n")
        {
            text = text.Replace("\r\n", "\n").Replace("\n", newLine);

            var path = Path.Combine(this.folder, fileName);

            // keep the timestamp if nothing is changed: CMakeLists.txt causes the project to be regenerated
            if (!File.Exists(path) || File.ReadAllText(path) != text)
            {
                File.WriteAllText(path, text);
            }
        }
    }
}
