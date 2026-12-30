# Architecture

The [Scraper](#scraper) layer is responsible for traversing header files and generating C# files.

The [Emitter](#emitter) layer is responsible for traversing the generated C# files and generating Windows.Win32.winmd.

The [WinmdGenerator](#winmdgenerator) packages the Scraper and Emitter tooling into an [MSBuild project SDK](https://learn.microsoft.com/visualstudio/msbuild/how-to-use-project-sdk) that acts as the interface for converting C/C++ projects to winmds for use with language projections.

## Scraper

The Scraper layer is responsible for traversing header files and generating C# files.

### ClangSharp

[ClangSharp](https://github.com/dotnet/ClangSharp) traverses header files as defined within [Partitions](../generation/WinSDK/Partitions) and generates C# files within [generated](../generation/WinSDK/obj/generated).

The base settings passed into ClangSharp are defined within [baseSettings.rsp](../sources/GeneratorSdk/tools/assets/scraper/baseSettings.rsp) along with adjacent architecture-specific response files.

Project-specific settings are included within [scraper.settings.rsp](../generation/WinSDK/scraper.settings.rsp) along with adjacent domain-specific response files like [libMappings.rsp](../generation/WinSDK/libMappings.rsp), [supportedOS.rsp](../generation/WinSDK/supportedOS.rsp), and [WithSetLastError.rsp](../generation/WinSDK/WithSetLastError.rsp).

[scraper.header.txt](../generation/WinSDK/scraper.header.txt) includes using statements that are added to the generated C# files to resolve cross-namespace dependencies.

The [scraper](../sources/Win32MetadataScraper) reads [header annotations](copilot/plans/shift-left-annotation-spec.md),
native typedefs and callback signatures from the same Clang translation unit used
by `PInvokeGenerator`. `DeclarationPrefixTokens` indexes physical tokens once per
translation unit, including expansion offsets for macro-backed declarations.
It releases native token buffers after copying. Only PCH consumption and explicit
macro binding requests enable detailed preprocessing records.

The WinSDK build defines `WIN32METADATA` to read explicit annotations alongside
existing settings. It enables `native-string-inference`, `native-enum-inference`,
`native-callback-inference` and `native-midl-retval-inference` under `--config`
to read double-null termination, enum scoping, Clang flags, callback aliases,
pointer depth and MIDL `[retval]` comments.
The scraper enables none of these rules by default; `native-header-inference`
enables all four. Explicit annotations and `--native-typedef` are independent.

Cleanup validation normally requires an exact canonical type match. An explicit
`AlsoUsableFor` can also connect a strict record-pointer handle to a named
`void*`-backed handle (for example, `HRGN` to `HGDIOBJ`). This requires the
declared typedef relationship, not just equal pointer widths. See the
[producer rules](copilot/plans/shift-left-annotation-spec.md#transport-and-vocabulary).

WinSDK separately enables `native-supported-os-inference`. The scraper uses the
physical token index to find [native version guards](copilot/plans/shift-left-annotation-spec.md#supported-windows-versions-from-native-guards)
around declarations. It adds `SupportedOSPlatform` through the existing attribute
path only where `supportedOS.rsp` or another explicit setting has no minimum.
The scraper does not accept custom availability annotations.

### ConstantsScraper

[ConstantsScraper](../sources/MetadataUtils/ConstantsScraper.cs) walks the header files included within [Partitions](../generation/WinSDK/Partitions) and generates C# constants based on regular expression pattern matching.

The header scraper also supplies compiler-evaluated constants:

* `.headerBindings.cs` stores native types and values for loose constants associated
  with enums. It is not a public compilation input. Each constants scrape regenerates
  `.headerGlobals.cs` fallbacks from it. If ordinary scraping also declares a constant,
  that declaration supplies the public type, including for forward alias chains.
  Root and `common` inputs are shared; each of `x86`, `x64` and `arm64` projects
  and validates its bindings independently against them. Shared declarations must
  project identically across architectures. Conversion from the native value is
  checked. Overlaps must agree in bound type,
  value and all required annotations, including constructor and typed arguments.
* `.headerConstants.cs` supplies native values for binding `.headerEnums.cs` members,
  not additional public constants. A backing value alone cannot make an alias public.
  Aliases of public enum members use the native backing type, not the enum's storage.
  Cross-partition aliases require an unambiguous defining directive in the traversed
  physical header. Private `.headerConstantOrigins.json` records its path and content
  identity. Missing or stale versioned companions fail validation against the header,
  backing and enum hashes. Legacy unmarked inputs only support same-namespace lookup.

The base settings passed into ConstantsScraper are defined within [baseSettings.ConstantsScraper.rsp](../sources/GeneratorSdk/tools/assets/scraper/baseSettings.ConstantsScraper.rsp).

Project-specific settings are included within [ConstantsScraper.settings.rsp](../generation/WinSDK/ConstantsScraper.settings.rsp).

[ConstantsScraper.header.txt](../generation/WinSDK/ConstantsScraper.header.txt) includes using statements that are added to the generated C# files to resolve cross-namespace dependencies.

## Emitter

The Emitter layer is responsible for traversing the generated C# files and generating Windows.Win32.winmd.

[ECMA-335](https://www.ecma-international.org/publications-and-standards/standards/ecma-335/) defines the format of winmd files. ECMA-335 is the binary format used by .NET binaries.

* WinRT winmd files use this format
* Many Win32 concepts already supported from .NET interop
* Reflection-based APIs provide a simple interface for parsing the metadata directly
* Reflection-based APIs provide a simple means to convert winmd to other formats like JSON

The Emitter layer augments ECMA-335 by applying additional patterns and custom attributes that allow language projections to understand Win32-specific semantics and provide an improved developer experience. See [PROJECTIONS.md](projections.md).

### ClangSharpSourceCompilation

This class orchestrates the manipulation and compilation of the generated C# files.

Before namespace movement or syntax cleanup, the emitter checks and removes
duplicate `.headerGlobals.cs` declarations only in its per-architecture compilation
copies. This preserves ordinary declaration order, unmatched fallbacks and the
original inputs for subsequent scrapes. Ambiguous or conflicting definitions fail.

Project-specific settings are included within [emitter.settings.rsp](../generation/WinSDK/emitter.settings.rsp).

ClangSharp was designed to create C#-compilable code from Win32 headers. Because its goal is to create C#-compilable code while also preserving pointers, it can't always express things in the way we would like for metadata, which is meant to be language-agnostic. For example, the CLR will not allow managed types such as "interface" or "delegate" to be on an unsafe struct (a struct that gets pointed to or includes pointers). This means ClangSharp emits COM objects as structs instead of interfaces, so that a COM object can exist on an unsafe struct. A .winmd does not have such restrictions, so ClangSharpSourceCompilation handles manipulating the generated CLR-compliant C# files into the language-agnostic metadata representation.

#### NamesToCorrectNamespacesMover

This class moves APIs to namespaces based on [requiredNamespacesForNames.rsp](../generation/WinSDK/requiredNamespacesForNames.rsp).

#### MetadataSyntaxTreeCleaner

This class visits each node in the C# abstract syntax trees (AST) and applies modifications such as remaps and custom attributes.

The scraper marks MIDL `[retval][out]` parameters without `[in]` with a temporary
`MidlOut` attribute. The cleaner consumes it after SAL and remaps, adding `[Out]`
only if no direction is present. This prevents the emitter from defaulting a
mutable output pointer to `[In, Out]`.

#### CrossArchTreeMerger

This class handles merging C# files from multiple architectures to identify architecture-specific APIs.

### ClangSharpSourceWinmdGenerator

This class walks the final C# abstract syntax trees (AST) and writes each node to Windows.Win32.winmd.

## Validation

Run `.\scripts\TestTooling.ps1` for the three tooling suites or `.\scripts\DoTests.ps1`
to also check the emitted WinMDs. In [PR validation](../.github/workflows/pr-validation.yml),
tooling tests run in parallel with architecture scrapes. SDK patch application tests
run separately for ingestion changes. The build job runs
`.\scripts\TestWinmdBinary.ps1 -SkipInstallTools` without repeating the tooling
suites. It retains `Windows.Win32.winmd` and the separate Direct3D12 namespace
output, `Microsoft.Direct3D.D3D12.winmd`. The required comparison job,
`Build, test, package`, passes only if all selected checks pass. API comparison
prefers the target commit's `main` push or, for a stacked PR, the same-repository
parent PR build at that exact head commit. If unavailable, it tries the latest
successful `main` builds, then the pinned NuGet package. The API diff artifact
and PR comment identify the baseline used.

## WinmdGenerator

The WinmdGenerator packages the Scraper and Emitter tooling into an [MSBuild project SDK](https://learn.microsoft.com/visualstudio/msbuild/how-to-use-project-sdk) that acts as the interface for converting C/C++ projects to winmds for use with language projections.

The WinmdGenerator tooling is published to nuget.org as [Microsoft.Windows.WinmdGenerator](https://www.nuget.org/packages/Microsoft.Windows.WinmdGenerator/). As an MSBuild project SDK, it enables a no-code project file based configuration interface for generating winmd files from arbitrary C/C++ projects.

[win32metadata](https://github.com/microsoft/win32metadata/blob/main/generation/WinSDK/Windows.Win32.proj) and [wdkmetadata](https://github.com/microsoft/wdkmetadata/blob/main/generation/WDK/Windows.Wdk.proj) both demonstrate WinmdGenerator project files. The WinmdGenerator version can be controlled as described [here](https://learn.microsoft.com/visualstudio/msbuild/how-to-use-project-sdk#reference-a-project-sdk).