C# to C++ transpiler (Cs2Cpp)
===========================

The Cs2Cpp repo contains the complete source code implementation for Cs2Cpp. It includes CoreLib, and many other components. It is cross-platform.

Chat Room
---------

Want to chat with other members of the Cs2Cpp community?

[![Join the chat at https://gitter.im/ASDAlexander77/cs2cpp](https://badges.gitter.im/Join%20Chat.svg)](https://gitter.im/ASDAlexander77/cs2cpp?utm_source=badge&utm_medium=badge&utm_campaign=pr-badge&utm_content=badge)

Engage, Contribute and Provide Feedback
---------------------------------------

Some of the best ways to contribute are to try things out, file bugs, and join in design conversations.


License
-------

Cs2Cpp is licensed under the MIT license.

Quick Start
-----------

Prerequisites:

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Git (the build scripts download the [Boehm GC](https://github.com/ivmai/bdwgc))
- Windows: Visual Studio 2019 or later with the "Desktop development with C++" workload (CMake 3.21+ comes with Visual Studio 2022 and later)
- Linux: CMake 3.21+ and GCC or Clang

1) Build Project

```
dotnet build Il2Native.slnx -c Release
```

or open Il2Native.slnx in Visual Studio 2026 and compile it. It builds CoreLib (aka mscorlib) as well.

2) Create a temporary folder to build projects/files

```
mkdir playground
cd playground
```

3) Generate CoreLib C++ project

```
..\Il2Native\bin\Release\Cs2Cpp.exe /release ..\CoreLib\CoreLib.csproj
```

4) Compile it

```
CoreLib\build_prerequisite_vs_release.bat
CoreLib\build_vs_release.bat
```

Now you have compiled CoreLib (mscorlib)

5) Compile HelloWorld.cs

create file HelloWorld.cs

```C#
using System;

class X {
	public static int Main (string [] args)
	{
		Console.WriteLine ("Hello, World!");
		return 0;
	}
}
```

```
..\Il2Native\bin\Release\Cs2Cpp.exe /release HelloWorld.cs /corelib:..\CoreLib\bin\Release\CoreLib.dll
HelloWorld\build_vs_release.bat
HelloWorld\__build_win32_release\Release\HelloWorld.exe
```

On Linux use `build_gcc_*.sh` or `build_clang_*.sh` (run them with `sh`) instead of `build_vs_*.bat`.

Tests
-----

Self-contained tests: they transpile CoreLib and HelloWorld, build them with the C++ compiler and run the result

```
dotnet test Ll2NativeTests/Ll2NativeTests.csproj -c Release --filter "FullyQualifiedName~SmokeTests"
```

All other tests download the Mono, SSCLI and CoreCLR test suites, so running them without a filter takes a very long time.

How to compile CoreCLR and CoreFX projects
-----------

1) Build Core Lib

```
Cs2Cpp.exe /release <path_to_git>\coreclr\src\mscorlib\System.Private.CoreLib.csproj
```

2) Build any Library project, for example System.Private.Uri

```
Cs2Cpp.exe /release <path_to_git>\corefx\src\System.Private.Uri\src\System.Private.Uri.csproj /corelib:System.Private.CoreLib.dll /p:Configuration=netstandard2.0-Windows_NT-Release
```

3) Compile it

First Core library

```
cd System_Private_CoreLib
build_prerequisite_vs_release.bat 
build_vs_release.bat
```

Then your targeted library

```
cd System_Private_Uri
build_vs_release.bat
```

How to compile CoreFX Console project
-----------

1) Generating source code for each reference

```
Cs2Cpp.exe /release <path_to_git>\coreclr\src\mscorlib\System.Private.CoreLib.csproj
Cs2Cpp.exe /release <path_to_git>\corefx\src\System.Collections\src\System.Collections.csproj /p:Configuration=netstandard2.0-Windows_NT-Release
Cs2Cpp.exe /release <path_to_git>\corefx\src\System.Diagnostics.Contracts\src\System.Diagnostics.Contracts.csproj /p:Configuration=netstandard2.0-Windows_NT-Release
Cs2Cpp.exe /release <path_to_git>\corefx\src\System.Diagnostics.Tools\src\System.Diagnostics.Tools.csproj /p:Configuration=netstandard2.0-Windows_NT-Release
Cs2Cpp.exe /release <path_to_git>\corefx\src\System.Resources.ResourceManager\src\System.Resources.ResourceManager.csproj /p:Configuration=netstandard2.0-Windows_NT-Release
Cs2Cpp.exe /release <path_to_git>\corefx\src\System.Runtime.Extensions\src\System.Runtime.Extensions.csproj /p:Configuration=netstandard2.0-Windows_NT-Release /corelib:System.Private.CoreLib.dll
Cs2Cpp.exe /release <path_to_git>\corefx\src\System.Runtime.InteropServices\src\System.Runtime.InteropServices.csproj /p:Configuration=netstandard2.0-Windows_NT-Release
Cs2Cpp.exe /release <path_to_git>\corefx\src\System.Text.Encoding.Extensions\src\System.Text.Encoding.Extensions.csproj /p:Configuration=netstandard2.0-Windows_NT-Release
Cs2Cpp.exe /release <path_to_git>\corefx\src\System.Threading\src\System.Threading.csproj /p:Configuration=netstandard2.0-Windows_NT-Release
Cs2Cpp.exe /release <path_to_git>\corefx\src\System.Threading.Tasks\src\System.Threading.Tasks.csproj /p:Configuration=netstandard2.0-Windows_NT-Release
Cs2Cpp.exe /release <path_to_git>\corefx\src\System.Console\src\System.Console.csproj /p:Configuration=netstandard2.0-Windows_NT-Release /corelib:System.Private.CoreLib.dll
```

2) Generate source code for "Hello World" executable 

```
Cs2Cpp.exe /release helloworld.cs /ref:System.Console /corelib:System.Private.CoreLib
```

3) Compile all projects one by one calling

```
cd <System.*>
build_vs_release.bat
```

How to compile CoreRT project
-----------

0) Prepare CoreRT to build, run 

```
init-tools.cmd
build.cmd
```

This should generate 'AsmOffsets.cs'. Ensure it is placed into folder <path_to_git>\corert\bin\obj\Native\Windows_NT.x64.Release\Runtime\Full\ 

1) Build Core Lib

```
Cs2Cpp.exe /release <path_to_git>\corert\src\System.Private.CoreLib\src\System.Private.CoreLib.csproj /p:Platform=x64
```

2) Compile it

```
cd System_Private_CoreLib
build_prerequisite_vs_release.bat 
build_vs_release.bat
```