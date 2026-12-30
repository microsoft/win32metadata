# Shift-Left Win32 Metadata Annotation Specification

## Status

This document defines how Windows SDK C/C++ headers represent win32metadata semantics
for the C# and windows-rs toolchains. Check the [windows-rs annotation catalog](https://github.com/microsoft/windows-rs/blob/master/docs/header-annotations.md)
for reader support before migrating a declaration. Its proposed annotations
are not implemented syntax, and this specification does not adopt its
proposed SupportedOS macros.

Metadata is generated from Windows SDKs that ship. The SDK selected for a metadata
release defines its API surface. Headers and APIs absent from that SDK, including
deprecated or experimental surfaces removed from the SDK, are omitted from the
generated metadata. Consumers that require those surfaces must continue using metadata
generated from an older SDK.

The C# generator reads explicit `Win32Metadata.*` annotations and `--native-typedef`
independently of native inference. The scraper enables inference only when requested
under `--config`. The WinSDK build selects the following rules in `scraper.settings.rsp`:

| Setting | Native input | WinSDK |
| --- | --- | --- |
| `native-string-inference` | `_NullNull_terminated_` SAL, including typedef chains used by fields, parameters and returns on functions and callbacks | Enabled |
| `native-enum-inference` | `enum class` and Clang `flag_enum` attributes | Enabled |
| `native-callback-inference` | Callback aliases and pointer depth | Enabled |
| `native-midl-retval-inference` | MIDL `[retval]` comments | Enabled |
| `native-supported-os-inference` | Build-specific `NTDDI_VERSION` lower bounds | Enabled separately |

A partition can add rules in its `settings.rsp`. `native-header-inference` remains
shorthand for the first four. Version inference requires its own switch. Review
the resulting API diff even when headers are unchanged.

## SDK ingestion patches

Under `generation/WinSDK/patches`, name each patch `<owner>.patch`. Start with
`# SDK-Version: 10.0.28000.3231` (use the exact `Microsoft.Windows.SDK.CPP` package
version), followed by a single-file Git diff against the unpatched input at
`generation/WinSDK/RecompiledIdlHeaders/...`. [Windows.Win32.proj](../../../generation/WinSDK/Windows.Win32.proj)
selects both wildcards by default:

* `pre-midl/*.patch` runs before SAL conversion and MIDL. Patch the owning IDL,
  never its regenerated `.h`.
* `post-midl/*.patch` runs after MIDL for headers consumed directly.

SDK refresh uses the same standard SAL conversion for every IDL, including
files included by other IDLs. Retiring a patch after the SDK ships the same
IDL bytes leaves the generated header unchanged. MIDL runs with `/sal`,
which preserves explicit `annotation(...)` on local methods. Adding
`/sal_local` would also infer input direction for unannotated COM outputs
such as `IDirectDrawMediaSampleAllocator::GetDirectDraw`'s `ppDirectDraw`.

MIDL `[unique]` lets RPC marshal a null pointer. The converter preserves it
without inferring that the API accepts `NULL`. If the API accepts `NULL`,
write the complete SAL contract on the parameter in the owning IDL, for example
`[in, unique, annotation("_In_opt_")] IFoo *pFoo`. For an optional counted
input, use `[in, unique, size_is(count), annotation("_In_reads_opt_(count)")]`
to preserve the element count as well. MIDL `[optional]` describes an omitted
Automation argument and does not express pointer nullability.

`.\scripts\UpdateSDK.ps1 -Version <version>` selects both patch directories by default. Adding
`-SelectedPatches 'post-midl/combaseapi.h.patch'` replaces it with just the
listed paths; `-SelectedPatches @()` applies none. On SDK upgrades, a version
mismatch or stale hunk fails ingestion. Delete patches for fixes now shipped,
regenerate the rest against the new inputs, then rerun with the default selection.
Run the separate patch tests from the repository root:

```powershell
dotnet test tests\ClangSharpSourceToWinmdTests -c Release --filter 'FullyQualifiedName~ClangSharpSourceToWinmdTests.SdkPatchTests'
```

## Non-negotiable rules

1. Metadata must not change the native ABI: no layout, calling convention, mangling,
   parameter count, native type, vtable, or exported symbol changes.
2. Ordinary SDK compilation sees every annotation macro as empty.
3. Metadata-only declarations are guarded by `WIN32METADATA`.
4. Existing genuine SDK typedefs may be annotated. New API-specific pseudo handles
   such as `PRINTER_HANDLE` must not be introduced.
5. Resource producers carry cleanup and invalid-value metadata only on their return or
   output parameter. Plain `HANDLE` and handle typedefs do not imply automatic cleanup.
6. Header import-library annotations are authoritative. Import-library scanning remains
   the default.
7. Keep each [SDK ingestion patch](#sdk-ingestion-patches) focused on one owning
   file and one reason for the change.
8. Use existing C/C++, SAL and MIDL semantics first. Correct inaccurate SAL in
   the owning header instead of adding a competing `_Win32_` annotation.
   Missing SAL does not establish a direction, extent or nullability guarantee.
   Review any projection changes when enabling inference.
9. Logical equivalence to the NuGet winmd is the target only where the NuGet metadata is
   correct. Direct windows-rs fixes for native alignment, compiler-typed constants,
   `EnumWindows`, and `LocalFree` must not be regressed.
10. The selected shipped SDK is authoritative for API availability. Do not carry
    forward copied headers or declarations removed from that SDK. Metadata-only
    declarations may represent macros, inline helpers, constants, or exports that are
    part of the selected SDK, but they must not resurrect APIs absent from it.

## Transport and vocabulary

The ingested SDK defines the vocabulary in
`RecompiledIdlHeaders/shared/win32metadata_annotations.h`:

```cpp
#if defined(WIN32METADATA) && defined(__clang__)
#define _WIN32META_ANNOTATION_(...) __attribute__((annotate("Win32Metadata." __VA_ARGS__)))
#else
#define _WIN32META_ANNOTATION_(...)
#endif
```

The C# scraper reads these attributes during the existing Clang AST walk. For
example, `Win32Metadata.SetLastError` feeds `PInvokeGenerator`'s `WithSetLastErrors`
configuration without reparsing the translation unit.

Lifecycle metadata carries typed operands rather than a stringified argument list:

```cpp
#define _Win32_RAIIFree_(cleanup, ...) \
    _WIN32META_ANNOTATION_("RAIIFree", sizeof(&(cleanup)), sizeof((0, ##__VA_ARGS__)))
#define _Win32_RAIIFree_Handle_(cleanup) _Win32_RAIIFree_(cleanup, -1, 0)
```

The first argument identifies the cleanup function and the optional remaining arguments
identify invalid values:

```cpp
_Win32_RAIIFree_(SysFreeString)
_Win32_RAIIFree_(CloseHandle, 0, INVALID_HANDLE_VALUE)
```

The unevaluated `sizeof` operands retain the cleanup declaration and invalid
expressions in their original context, including pointer sentinels that Clang
rejects as direct `annotate` arguments. The reader uses the operands, not their
sizes. It emits one `RAIIFreeAttribute` on the producer return (sequence zero) or
explicit SAL output pointer, plus one `InvalidHandleValueAttribute(long)` per
value in source order. An empty list emits no invalid values; the handle shorthand
emits `-1, 0`. Existing type-level attributes remain supported for compatibility.

* Cleanup must name a non-member, non-variadic function. Its first parameter
  normally matches the produced integer or non-callback pointer's canonical type.
  Further arguments must be non-function pointers with the native `_Reserved_`
  SAL contract requiring NULL. Optionality or a parameter name alone is insufficient.
* An explicit `_Win32_AlsoUsableFor_` also permits an unqualified record-pointer
  handle such as `HRGN` to use cleanup accepting a named, unqualified `void*`-backed
  handle such as `HGDIOBJ`. Native aliases of either endpoint qualify. This does
  not permit the reverse conversion, raw `void*`, dropping qualifiers or unrelated
  same-width handles. Explicitly associated complete strict-handle records retain
  nominal pointer storage.
* Clang evaluates integer constants up to 64 bits and integer-to-pointer casts
  at the target width. For example, `(HANDLE)0xffffffffUL` is `-1` on x86 and
  `4294967295` on x64/ARM64. Nonconstant expressions, unsupported casts and
  unsigned values outside `Int64` are errors. Matching legacy facts emit once;
  conflicting cleanup functions or invalid-value lists fail validation.

windows-rs enables `WIN32METADATA` while scraping annotated headers. Unknown,
malformed, valued-versus-valueless, and incorrectly placed annotations are errors with
source locations.

Custom names use an explicit `_Win32_` owner prefix and PascalCase semantic names. For
example, use `_Win32_SetLastError_`, `_Win32_ImportLibrary_(...)`,
`_Win32_Retval_`, and `_Win32_Retained_`.

MIDL preserves `[retval]` in generated header comments such as `/* [retval] */`.
Only use `_Win32_Retval_` with ordinary direction SAL on hand-authored C/C++
declarations that lack an authoritative IDL source:

```cpp
virtual HRESULT STDMETHODCALLTYPE GetDesc(
    _Out_ _Win32_Retval_ DXGI_ADAPTER_DESC* pDesc) = 0;
```

MIDL `annotation(...)` can **replace** generated SAL. When adding metadata to
IDL, preserve direction, nullability, buffer extents, `[retval]` and RPC
semantics through regeneration, including for `[local]` methods. For example,
plain `_Out_` loses the returned-pointer contract of `__RPC__deref_out_opt`.
Use the `cpp_quote` helpers below for additional facts without replacing SAL.

With native inference enabled, the C# reader recognizes `[retval]` on the
corresponding parameter of a method, callback or
C-vtable slot. When `[out]` accompanies `[retval]` without `[in]`, the reader
supplies output direction if SAL and existing settings leave it unspecified.
`[RetVal]` alone does not change direction. Matching legacy annotations emit once.

Where a separate annotation is needed, `_Win32_AnnotateMethod_`,
`_Win32_AnnotateParameter_` and `_Win32_AnnotateField_` pass it through `cpp_quote`.
Clang resolves the qualified C++ member and, where applicable, the exact parameter
name. These helpers add no projected members; method and parameter helpers are
inactive under `CINTERFACE`.

## Declaration placement

### Functions and methods

Function metadata and metadata describing the return value precede the complete
declaration. Clang attaches a prefix `annotate` attribute to the `FunctionDecl`; the
windows-rs consumer maps return-oriented annotations from that declaration to the
metadata return parameter. The annotation must not be inserted between `WINAPI` and
the function name.

```cpp
_Win32_SetLastError_
_Win32_ImportLibrary_("correct.dll")
BOOL WINAPI Example(void);
```

Return annotations use the same prefix position. Prefix placement is accepted by Clang
and preserves the complete calling-convention declarator while matching normal SAL
reading order.

```cpp
_Win32_RAIIFree_(CloseHandle, 0, INVALID_HANDLE_VALUE)
HANDLE WINAPI OpenThing(void);
```

### Parameters and fields

Parameter and field annotations precede the declaration type, alongside SAL. This is
supported by Clang and matches the established SDK annotation style. Keep distinct
annotations on separate source lines when that improves readability; keep cleanup and
invalid-value metadata together in `_Win32_RAIIFree_`.

```cpp
BOOL WINAPI CreateThing(
    _Out_ _Win32_RAIIFree_(CloseThing, 0, INVALID_HANDLE_VALUE)
    HANDLE* result);
```

Buffer counts, capacities, and byte sizes use existing SAL rather than parallel Win32
metadata annotations:

```cpp
BOOL WINAPI ReadThings(
    _Out_writes_(count)
    THING* items,
    _In_ DWORD count);
```

`_Out_writes_bytes_(cbBuf)` describes a buffer capacity of `cbBuf` bytes.
`_Out_writes_bytes_to_(cbBuf, *pcbWritten)` additionally describes the initialized
byte extent returned in `*pcbWritten`. The optional-buffer spellings are
`_Out_writes_bytes_opt_` and `_Out_writes_bytes_to_opt_`, respectively. For an
illustrative API with a byte-count output:

```cpp
BOOL WINAPI ReadBytes(
    _Out_writes_bytes_to_(cbBuf, *pcbWritten) BYTE* buffer,
    _In_ DWORD cbBuf,
    _Out_ DWORD* pcbWritten);
```

`NativeArrayInfo` and `MemorySize` encode the count or capacity, not a second
initialized extent. A nullable result does not make the caller's storage optional.

Do not place custom return annotations after the closing parenthesis.

`_Win32_ContainsInteriorPointers_` is valid only on a caller-owned buffer parameter,
before its type alongside ordinary output/inout SAL. Clang attaches it to the
`ParmVarDecl`, not to the containing function or the buffer's record type:

```cpp
BOOL WINAPI EnumPrinterDriversW(
    _In_opt_ LPWSTR pName,
    _In_opt_ LPWSTR pEnvironment,
    _In_ DWORD Level,
    _Out_writes_bytes_opt_(cbBuf) _Win32_ContainsInteriorPointers_
    LPBYTE pDriverInfo,
    _In_ DWORD cbBuf,
    _Out_ LPDWORD pcbNeeded,
    _Out_ LPDWORD pcReturned);
```

The selected SDK declares `pDriverInfo` with `_Out_writes_bytes_opt_(cbBuf)`;
the example preserves that SAL spelling. `pcReturned` counts `DRIVER_INFO` records,
not bytes. For [EnumPrinterDrivers](https://learn.microsoft.com/windows/win32/printdocs/enumprinterdrivers),
`pcbNeeded` receives bytes copied on success or the required byte size when the
buffer is too small. Neither output is renamed or given a different unit here;
the illustrative `ReadBytes` declaration above is not a replacement printer
signature.

Consumers reject values, arguments, duplicates, and placement on functions, return
values, fields, records, or typedefs with source-located diagnostics. A parameter must
be a pointer to caller-owned output/inout buffer storage; authors must verify the
same-allocation relationship from the API contract, not infer it from pointer fields.

### Records, interfaces, and enums

When required, attributes appear between the declaration keyword and name.

```cpp
struct DESCRIPTION {
    DWORD cbSize;
};
```

```cpp
enum class [[clang::flag_enum]] OPTION : unsigned long {
    OPTION_NONE = 0,
};
```

### Typedefs and callback aliases

Typedefs retain their native form; any required type metadata precedes the typedef.

```cpp
typedef BOOL(WINAPI *PUBLIC_CALLBACK)(DWORD value);
```

With native inference enabled, the C# reader recovers the defining prototype,
calling convention and parameter SAL for global pointer-to-function aliases,
including alias chains. Each same-level
alias keeps its public name unless explicitly remapped. Parameters, fields, returns
and fixed arrays retain the selected name, array bounds and extra indirection.
For example, `RPC_DISPATCH_FUNCTION` already denotes a function pointer, so
`RPC_DISPATCH_TABLE.DispatchTable` retains its `RPC_DISPATCH_FUNCTION*` type.
An emitter `--reducePointerLevel` entry for that typedef would drop the pointer
to the first table entry.
An emitted alias can recover its signature from the native prototype even when
the defining delegate is not emitted locally.

An unaliased global bare function typedef keeps its name when its declaration
is in the partition's traversal and not excluded or remapped. Its address loses
only the pointer represented by the delegate. Transitive includes alone do not
select a new local delegate. For scalar or opaque-pointer typedefs, see
[compiler-backed nominal typedefs](../../generationOptions.md#compiler-backed-nominal-typedefs).

Use native conditional compilation guards for version availability, as described
below. Do not add declaration annotations for this purpose.

## Attribute solution matrix

| winmd semantic | Header syntax | Valid target and consumer behavior |
| --- | --- | --- |
| `SetLastError` / P/Invoke `SupportsLastError` | `_Win32_SetLastError_` | Function. No existing SAL annotation means that an API sets thread last error; sets the ECMA-335 P/Invoke flag. |
| P/Invoke module override | `_Win32_ImportLibrary_("name.dll")` | Function. Overrides import-library scan results. |
| `SupportedOSPlatform("windows...")` | Existing native version guards: `NTDDI_VERSION`, `_WIN32_WINNT`, `WINVER`, and related macros | Associate declarations with their [preprocessor conditions](#supported-windows-versions-from-native-guards). Emit only justified Windows-version information; correct inaccurate or missing guards in SDK headers. No custom SupportedOS input annotation or scoped default. |
| preserve exact return/result | `_Win32_PreserveResult_` | Function, method or defining callback typedef. Preserve the exact result; COM methods and callback `Invoke` use `MethodImplAttributes.PreserveSig`. |
| `RAIIFree("CloseX")` and repeated `InvalidHandleValue(value)` | `_Win32_RAIIFree_(CloseX, invalid...)` | Producer function/method return or output parameter only. Clang resolves the cleanup function and optional invalid values in the declaration's context. See [operand rules](#transport-and-vocabulary). |
| `NullNullTerminated` | Existing SAL `_NullNull_terminated_` | Return, parameter, field, or typedef. No custom annotation is required. |
| `Retained` | `_Win32_Retained_` | Pointer parameter retained by the API beyond the function call. The caller must follow the API documentation to determine when the referenced storage may be released. Absence does not remove the address-stability requirement for consuming `ContainsInteriorPointers` output. |
| `ContainsInteriorPointers` | `_Win32_ContainsInteriorPointers_`, expanding to `_WIN32META_ANNOTATION_("ContainsInteriorPointers")` | Caller-owned output/inout buffer parameter only. Emits `Windows.Win32.Foundation.Metadata.ContainsInteriorPointersAttribute()` with no arguments or values. Returned data may contain absolute native pointers borrowing storage within that same allocation. The allocation must remain alive and at a stable address continuously through native production and all pointer consumption/copying. Valueless, non-repeatable, not inherited. |
| array count/capacity/byte size | Existing SAL and native array declarations | Use `_In_reads_`, `_Out_writes_`, `_Inout_updates_`, their byte-count variants, and related standard forms. Do not define parallel Win32 annotations. |
| `AlsoUsableFor("TYPE")` | `_Win32_AlsoUsableFor_(TYPE)` | Typedef. |
| `AssociatedEnum("TYPE")` | `_Win32_AssociatedEnum_(TYPE)` | Integer parameter, return value or field, optionally through pointers. Preserve native storage and pointer depth. `__typefix` is analyzer metadata, not a projection contract. |
| `AssociatedConstant("NAME")` | `_Win32_AssociatedConstant_(NAME)` | Native enum or metadata-only group. Associates a loose SDK constant without changing its existing global spelling. Repeatable. |
| input/output/optional/reserved | Existing SAL/MIDL | Use `_In_`, `_Out_`, `_Inout_`, `_Reserved_`, and their standard variants; no custom duplicates. |
| `RetVal` | MIDL `[retval]` or existing direction SAL plus `_Win32_Retval_` | Parameter. windows-rs parses `[retval]` from MIDL-generated header comments; C/C++-only declarations use the custom annotation. |
| `ComOutPtr` | `_COM_Outptr_` and standard SAL variants | Parameter. No new Win32 metadata annotation is required; shape-based inference is compatibility-only. |
| native constness | Native C/C++ `const` | Parameter or field. Const loss is a windows-rs RDL/winmd fidelity bug, not a header-annotation requirement. |
| scoped enum | Native `enum class` | Emitted as `ScopedEnum`. Existing scoped SDK enums are supported, but synthetic bags of constants use ordinary unscoped enums. |
| flags enum | `[[clang::flag_enum]]` | Enum. Emitted with flags semantics. |

### Supported Windows versions from native guards

Drop custom SupportedOS input annotations. Neither the per-declaration
`_Win32_SupportedOS_*_` vocabulary nor the proposed
`_Win32_SupportedOS_BEGIN_` / `_Win32_SupportedOS_END_` scopes are part of the future
authoring strategy. Infer version scopes from existing native `#if` / `#ifdef`
conditions involving `NTDDI_VERSION`, `_WIN32_WINNT`, `WINVER`, and related SDK macros.
When those guards disagree with documented actual availability, review and correct
the SDK header guards. Do not introduce a replacement annotation or API-specific
availability sidecar.

This changes the source of availability facts, not the generated metadata contract.
Retain `SupportedOSPlatform` output where the inferred Windows-version information
can be represented accurately. Preserve native declarations and ABI. Guard corrections
intentionally affect declaration visibility for the corrected targets and require
native compilation review; they must not rewrite signatures or layouts.

The WinSDK build enables `native-supported-os-inference` for global imported
functions and COM interfaces. Callback signatures do not require the OS that
introduced an API that accepts them. Existing
`SupportedOSPlatform` settings take precedence during migration. For example,
removing the `VirtualAlloc2` entry from `supportedOS.rsp` lets the enclosing
`NTDDI_VERSION >= NTDDI_WIN10_RS4` guard supply `windows10.0.17134`.

The [scraper](../../../sources/Win32MetadataScraper/NativeVersionGuards.cs)
reads `NTDDI_VERSION >= release` comparisons (or reversed `<=`) in the declaration's
physical header. It takes the strongest nested or `&&` lower bound and the earliest
minimum across active redeclarations. A matching `defined` check is allowed.
Older lower bounds and family checks such as `WINVER >= 0x0500` allow a nested
build-specific check but supply no minimum by themselves. An unguarded
redeclaration, alternate version arms, upper bounds or `||` prevent inference.
If the same prototype appears under different bounds in separate architecture
branches, the scraper leaves the shared import unannotated. For example, only
the x86 declaration of `RtlRestoreContext` has an FE guard.

#### Mapping SDK releases to builds

[WindowsSdkReleases](../../../sources/Win32MetadataScraper/WindowsSdkReleases.cs)
reads constants and their numeric order from the first `sdkddkver.h` on the
configured include path. A new Windows 10+ release breaks the build until it
has a reviewed table entry. A guard naming an undefined release produces a
source-located warning and no inferred minimum. Never interpret it as zero.

Use the lower verified shipping build when client and Server differ. The single
`windows` value cannot distinguish editions, optional features or every backport.
Consult the API documentation for those restrictions. The [current WDK table](https://learn.microsoft.com/windows-hardware/drivers/other-wdk-downloads)
and [historical releases](https://learn.microsoft.com/windows-hardware/drivers/legacy-wdk-downloads)
identify the main releases, including FE (Server 2022, 20348) and BR (28000).
The other cases need additional evidence:

| SDK release | Build | Evidence |
| --- | --- | --- |
| MN | 20348 | Windows 10 20H2 [shares the 2004 platform](https://support.microsoft.com/help/4562830). Server 2022 [SDK 20348](https://www.nuget.org/packages/Microsoft.Windows.SDK.CPP.x64/10.0.20348.19) import libraries already expose `QueueUserAPC2` and `ProcessSocketNotifications`. |
| CU | Unresolved | `WldpCanExecuteFileFromDetachedSignature` is present in 26100, but an earlier Server introduction is unverified. Skip CU-only guards and report them. |
| ZN | 25398 | [Server 23H2](https://support.microsoft.com/help/5039236) shipped the Zinc platform. Client 23H2 [uses the 22H2 core](https://support.microsoft.com/help/5027397); its ICU 68 DLL lacks the ZN additions that appear in client 24H2. |
| GA | 26100 | The 24H2 base binaries expose `AddPackageDependency2` and `PowerGetUserConfiguredACPowerMode`. The 22621 client servicing branch lacks them. |
| DT | 26100.7019 | [KB5067036](https://support.microsoft.com/help/5067036) introduced the four guarded CNG imports on 24H2 and 25H2. Keep the revision because the original 26100 DLLs lack them. |

The temporary ICU entries in `supportedOS.rsp` cover split-DLL imports until the
SDK headers have accurate guards. The [combined header arrived after the split DLLs](https://learn.microsoft.com/windows/win32/intl/international-components-for-unicode--icu-).
Matching each import to its x86 and x64 exports gives 944 in 1703, 11 more in
1709, and three `ubiditransform_*` functions in 1809. The last three already
have the correct guard. No override applies to `icu.dll`.

#### What Clang and ClangSharp expose

An ordinary Clang AST contains declarations from the active preprocessing path.
`#if` expressions and declarations in skipped branches are not ordinary AST nodes.
Walking the AST alone cannot recover their version scopes.

The current [scraper](../../../sources/Win32MetadataScraper/Program.cs) parses one
translation unit, walks its declarations, and passes it to `PInvokeGenerator`.
Ordinary parses enable attributed types and implicit attributes. PCH consumption
and explicit macro bindings also enable detailed preprocessing records, but no
parse collects complete conditional provenance. The
[project references](../../../sources/Win32MetadataScraper/Win32MetadataScraper.csproj)
pin ClangSharp 21.1.8.4 and libclang 21.1.8. These APIs provide useful building blocks:

| Interface | Available information and limit |
| --- | --- |
| [libclang `Index.h`][clang-index] and [preprocessing record][clang-pp-record] | `CXTranslationUnit_DetailedPreprocessingRecord` retains macro definitions/expansions and includes. `clang_getSkippedRanges` / `clang_getAllSkippedRanges` expose skipped source ranges when a preprocessing record exists. Neither is a complete tree of conditional expressions or inactive declarations. |
| [ClangSharp translation-unit wrappers][clangsharp-tu] and [source locations][clangsharp-locations] | `GetFileContents`, `Tokenize`, `GetSkippedRanges`, `AllSkippedRanges`, and spelling/expansion locations allow source inspection and association with declaration locations. They do not resolve a declaration's version predicate automatically. |
| [Clang C++ `PPCallbacks`][clang-pp-callbacks] | `If` / `Elif` provide condition source ranges and evaluated or not-evaluated status; `Ifdef`, `Ifndef`, `Else`, `Endif`, macro, inclusion, and skipped-range callbacks provide preprocessing events. A native collector can track encountered conditions alongside AST construction. This requires integration beyond the current managed `TryParse` call. |
| `CXTranslationUnit_RetainExcludedConditionalBlocks` | This flag is exposed, but [Clang 21's implementation][clang-pp-directives] restricts retention to the main file. It is not a solution for the included SDK header tree or a complete symbolic conditional model. |

Build declaration-to-preprocessor provenance rather than treating directives as AST
attributes. A concrete route is a native `PPCallbacks` collector joined to AST source
locations, with a directive lexer over original source buffers to retain nested
conditions inside skipped regions. A libclang-only alternative can build that
unevaluated directive model from `GetFileContents` and source ranges, but must also
resolve macros with preprocessing semantics. The current implementation uses a
subset of the source-model approach. It does not follow include-site guards,
expand version aliases, or reconstruct inactive declarations.
A regex over preprocessed output cannot recover discarded conditions.

Retain the original predicates and their file offsets, include instances, macro
definitions/redefinitions, and spelling/expansion provenance. Associate both the
owning declaration's conditions and relevant conditions on the include path or
declaration-producing macro. Do not leak conditions between unrelated include
instances or use presumed locations changed by `#line` as physical file identities.
File/offset-only joins are insufficient for repeated inclusion; preserve native
source-manager or include-stack identity.
Callbacks from one configuration are not evidence that every nested skipped
directive or inactive declaration was visited.

#### Resolving version conditions

| Case | Required interpretation |
| --- | --- |
| Nested conditions | Conjoin enclosing predicates. An inner version check does not replace an outer check. |
| `#elif` / `#else` | Retain exclusions from earlier arms. For parent `P`, `#if A`, `#elif B`, `#else` means `P && A`, `P && !A && B`, and `P && !A && !B`, respectively. |
| Aliases and boolean expressions | Resolve object-like aliases and relevant function-like macros, including SDK `OSVER` / `SPVER` helpers, in their original macro context. Preserve `&&`, `\|\|`, `!`, comparisons, masks, and `defined` semantics. Keep the target version symbolic; substituting the scraper's current target value loses the boundary. An unresolved expression stays unresolved. |
| Lower and upper bounds | Preserve inclusive/exclusive endpoints and unions of intervals. `V >= A && V < B` is bounded, not simply minimum `A`. Union equivalent redeclaration paths; do not choose the greatest encountered version. Conditions that only change SAL or declaration shape do not establish an API's introduction or removal. |
| Windows release mapping | Use the selected SDK's constants from [sdkddkver.h](../../../generation/WinSDK/RecompiledIdlHeaders/shared/sdkddkver.h) and a reviewed global mapping to output version strings. NTDDI subversion ordinals are not Windows build numbers. `_WIN32_WINNT == 0x0A00` alone cannot distinguish Windows 10 builds or Windows 11; shared client/server values do not prove separate product minima. No API-specific mapping fallback. |
| Architecture, API family, and features | Keep `_M_*`, `WINAPI_FAMILY_PARTITION`, feature flags, compiler modes, and similar dimensions separate from Windows-version bounds. An OR between a version and a feature check may not reduce to one OS minimum. Include guards and `defined(WINVER)` alone are not version floors. |
| Missing or ambiguous version guards | Record unknown availability with source-located diagnostics for review; do not invent a minimum, assume oldest-OS support, or use the parse target, SDK release, neighboring API, or old sidecar value as the answer. Establish actual availability and correct the native header guard. |
| Output cannot express the predicate | Do not silently flatten upper bounds, disjoint ranges, or non-version conditions into `SupportedOSPlatform` minima. Define and test the output policy before claiming those cases are covered. |

An unevaluated conditional model is needed to preserve the predicates. Additional
coherent macro configurations are also needed wherever required declarations or
versioned native shapes are absent from the initial AST. Cover relevant version
boundaries, x86/x64/arm64, and API families without brute-forcing every macro
combination. Keep `NTDDI_VERSION`, `_WIN32_WINNT`, and `WINVER` consistent with SDK
rules. Merge by native declaration identity and configuration; do not combine
incompatible layouts or count one successful parse as proof of all-version coverage.
Source predicates alone cannot provide the typed AST for an inactive declaration.

#### Representative native SDK declarations

These are observations from the checked-in headers, not newly assigned OS versions:

| Declaration | Existing source and implication |
| --- | --- |
| `InitializeCriticalSectionEx` | [synchapi.h, lines 145-156](../../../generation/WinSDK/RecompiledIdlHeaders/um/synchapi.h#L145-L156) uses `_WIN32_WINNT >= 0x0600` inside an API-family guard. The version bound and family restriction are distinct facts. |
| `InitializeCriticalSection` | [synchapi.h, lines 101-120](../../../generation/WinSDK/RecompiledIdlHeaders/um/synchapi.h#L101-L120) declares the same native function in both arms of `_WIN32_WINNT < 0x0600`, with different SAL. The `#else` arm does not mean the function first exists at Vista, nor does the earlier arm prove removal there. |
| `QueueUserAPC2` and its supporting types | [processthreadsapi.h, lines 87-132](../../../generation/WinSDK/RecompiledIdlHeaders/um/processthreadsapi.h#L87-L132) nests `NTDDI_VERSION >= NTDDI_WIN10_MN` inside a family partition. The function receives the MN minimum. |
| `WaitOnAddress` | [synchapi.h, lines 695-720](../../../generation/WinSDK/RecompiledIdlHeaders/um/synchapi.h#L695-L720) has a family guard but no enclosing Windows-version guard. Its [documentation](https://learn.microsoft.com/windows/win32/api/synchapi/nf-synchapi-waitonaddress#requirements) specifies Windows 8 / Windows Server 2012. Flag the missing version guard for SDK correction; the unguarded AST declaration does not prove that floor. |

#### Remaining implementation questions and acceptance

Extend the source model or add native callbacks to capture macro history and
declarations produced by macros. Establish
include/PCH reuse behavior and the cost of the required parse configurations. Review
the global SDK-version-to-output mapping, client/server distinctions, and the output
policy for predicates beyond a single lower bound. Define actionable diagnostics and
coverage accounting for unresolved declarations before retiring `supportedOS.rsp`.
Existing sidecar values and documentation can identify discrepancies during review,
but must not become fallback inputs to the new inference path.

Acceptance requires nested and skipped conditions, all branch arms, aliases,
redefinitions, mixed version/feature predicates, bounded/disjoint ranges, unguarded
declarations, repeated includes/PCH, macro-generated declarations, and versioned
redeclarations. Verify functions, COM methods, records, enums, and typedefs through
final x86/x64/arm64 metadata, including required absence of unjustified version
attributes and native compilation after guard corrections. Until that work is
complete, this is a source-policy decision, not a claim of sidecar-removal readiness.

[clang-index]: https://github.com/llvm/llvm-project/blob/llvmorg-21.1.8/clang/include/clang-c/Index.h
[clang-pp-record]: https://github.com/llvm/llvm-project/blob/llvmorg-21.1.8/clang/include/clang/Lex/PreprocessingRecord.h
[clang-pp-callbacks]: https://github.com/llvm/llvm-project/blob/llvmorg-21.1.8/clang/include/clang/Lex/PPCallbacks.h
[clang-pp-directives]: https://github.com/llvm/llvm-project/blob/llvmorg-21.1.8/clang/lib/Lex/PPDirectives.cpp
[clangsharp-tu]: https://github.com/dotnet/ClangSharp/blob/v21.1.8.4/sources/ClangSharp.Interop/Extensions/CXTranslationUnit.cs
[clangsharp-locations]: https://github.com/dotnet/ClangSharp/blob/v21.1.8.4/sources/ClangSharp.Interop/Extensions/CXSourceLocation.cs

### Vocabulary not included in the initial implementation

| Semantic | Decision |
| --- | --- |
| custom SupportedOS annotations, including scoped defaults | Not included. Infer supported Windows-version scopes from native preprocessing guards and correct inaccurate guards in the SDK. Generated `SupportedOSPlatform` output remains a separate concern. |
| `IgnoreIfReturn` | Not included. Neither CsWin32 nor windows-rs consumes it, including the `CreatePipe` sidecars. |
| `FreeWith` | Not included. Allocated producer outputs use `RAIIFree`; cleanup is not attached to pointer typedefs. |
| `DoNotRelease` | Not included. Missing producer-site `RAIIFree` does not authorize automatic cleanup or establish that a handle is borrowed or has no documented caller cleanup obligation. |
| `Agile` | Intentionally jettisoned. Existing annotations asserted that selected non-WinRT COM interfaces were always thread-safe, but that guarantee was repeatedly violated. COM does not have WinRT's exclusive/agile interface contract, so no `_Win32_Agile_` replacement is defined. |
| custom COM out-pointer annotation | Not included. Use `_COM_Outptr_`, its standard variants, IID/PPV conventions, or explicit existing SAL. |
| `NotNullTerminated` | Not included. Declarations that use a string typedef for non-string data require an appropriately typed pointer plus ordinary SAL count/byte-count annotations. |
| `NativeArrayInfo` and `MemorySize` fallbacks | Not included. SAL expresses buffer counts, capacities, and byte sizes; the consumer must preserve that SAL instead of introducing duplicate metadata annotations. |
| `NativeArrayInfo.CountFieldName` | Deferred with field-array projection. `CERT_INFO::rgExtension` is descriptive metadata, but neither CsWin32 nor windows-rs provides a field-array projection. |
| `NativeInheritance` | Not included for `MONITORINFOEXW`; the SDK expresses the C++ base and equivalent C layout prefix, and both metadata baselines preserve it. Add this vocabulary only if a separate, proven source gap requires it. |
| `ProjectAs` | Not included. Preserve native typedef identity and use `AssociatedEnum` for the proven enum-specific use-site relationship. |
| `StructSizeField` | Deferred. No equivalent SAL annotation exists, and neither CsWin32 nor windows-rs consumes the metadata. Add it only with concrete projection behavior and tests. |
| `NativeEncoding` | Not included. Declare guarded constants with their real `char`/`wchar_t` type. |
| `Ansi` / `Unicode` | Not included. No projection behavior in scope requires these attributes. |
| `CanonicalName` | Not a header annotation. Resolve the public callback name from the native typedef-alias graph. |
| `ReducePointerLevel` | Not a header annotation. Correct callback/pointer parsing or use the correct typedef in a guarded metadata declaration. |
| `StaticLibrary` | Deferred until a canonical use and functional consumer behavior are defined. |

## Enum and constant migration

Reuse genuine SDK enums. For a set of integer constants without an enum,
use `_Win32_Enum_` or `_Win32_FlagsEnum_` in native declaration order:

```cpp
_Win32_Enum_(WINHTTP_ACCESS_TYPE, DWORD,
    WINHTTP_ACCESS_TYPE_DEFAULT_PROXY,
    WINHTTP_ACCESS_TYPE_NO_PROXY,
    WINHTTP_ACCESS_TYPE_NAMED_PROXY,
    WINHTTP_ACCESS_TYPE_AUTOMATIC_PROXY);
```

Rules:

- In metadata-enabled Clang, each helper declares an annotated storage typedef.
  Otherwise it expands to nothing. Do not undefine macros or introduce native
  enumerators. Clang evaluates the constituents and converts them to the group's
  8-, 16-, 32- or 64-bit integer storage. Preserve full names in the unscoped
  projected enum; only `_Win32_FlagsEnum_` adds flags semantics to a group.
- `_Win32_AssociatedEnum_` references a group or native enum without substituting
  it for an integer parameter, return or field. Preserve native storage, pointer
  depth, direction and layout even if the types match. Width and signedness may
  differ; [projections](../../projections.md#scenarios) handle conversions.
  Redundant associations on enum-typed declarations, unknown enums and legacy
  remaps that replace the native storage are errors.
- Use the bare enum name in C++. For example, `VARTYPE` is an `unsigned short`
  typedef, not the enum `VARENUM`. Use `_Win32_AssociatedEnum_(VARENUM)` at a
  `VARTYPE` use site to describe the values without widening the storage.
  Include only constants for that use site: `GR_GLOBAL` is a `HANDLE` sentinel
  for `GetGuiResources`'s `hProcess`, not a member of its `uiFlags` group.
- Matching legacy groups emit once. Conflicting storage, flags, members or values
  are errors. The scraper emits `.headerEnums.cs` and separate compiler-typed
  backing values for binding, not duplicate public constants. Cross-partition
  aliases require a verified [defining header](../../architecture.md#constantsscraper),
  not just a matching filename or public enum namespace.
- Keep loose constants such as `SERVICE_NO_CHANGE` global and use repeatable
  `AssociatedConstant` annotations on each related enum. Do not duplicate the same
  unscoped enumerator name in multiple enums.
- Use `enum class` only when the SDK declaration is already scoped or a new native API
  intentionally defines scoped semantics; do not use it merely to wrap constants.
- Metadata-only constants use guarded annotated `constexpr`/`const` declarations while
  preserving the ordinary macro.

## HANDLE ownership

Handle typedefs do not carry cleanup ownership or automatic-close behavior. APIs that
natively use `HANDLE` remain `HANDLE`, and ownership is attached only to a producer
return or output parameter:

```cpp
BOOL WINAPI OpenPrinterW(
    _In_ LPWSTR name,
    _Out_ _Win32_RAIIFree_(ClosePrinter, 0, INVALID_HANDLE_VALUE)
    HANDLE* printer);
```

Do not create `PRINTER_HANDLE`, `HEAP_HANDLE`, or similar metadata-only pseudo types.
Absence of `RAIIFree` does not authorize automatic cleanup. It also does not establish
that a handle is borrowed or that the caller has no documented cleanup obligation.
Follow the API's documented ownership contract. `GetProcessHeap`, for example, requires
no custom annotation because its returned `HANDLE` must not be closed.

Invalid values are API-specific. Use the SDK spelling that expresses the API
contract, such as `0` and `INVALID_HANDLE_VALUE`. Clang expands these expressions
at the declaration; the reader evaluates the resulting typed operands.

Consumer/freeing APIs such as `LocalFree` retain their raw native signature. Do not use
generic invalid-handle success logic for them: `LocalFree` returns `NULL` on success and
the still-valid input handle on failure.

## Import-library precedence

1. `_Win32_ImportLibrary_` on the declaration.
2. Import-library scanning.
3. Configured default.

Rely on scanning across all headers. Prefer fixing an incorrect import library.
Use an override when the scan cannot supply the correct module, for example
for an intentional omission. Spell the module as a lower-case basename with
its actual extension, such as `webauthn.dll` or `hhctrl.ocx`. The C# helper
accepts only the module name. It does not encode an export name or ordinal.

## Source ownership

API-specific metadata belongs in the owning SDK header or authoritative IDL.
API-specific sidecars may remain only as temporary migration bridges. Retire a bridge
only after its replacement reaches the final WinMD with the required semantics.
Global generation settings and genuine parser/tooling fixups remain separate from
API-specific semantic data; they must not hide permanent per-API contract overrides.

For MIDL-generated declarations, change the authoritative pre-MIDL IDL and preserve
the semantics through header regeneration. Patch a directly consumed header at its
owning declaration. If the authoritative IDL is unavailable in the selected SDK,
explicitly defer that source migration and retain any existing sidecar only as a
temporary bridge. Do not patch generated output or add a permanent semantic sidecar
to work around the missing source.

## Sidecar migration matrix

| Existing source | Header representation |
| --- | --- |
| `WithSetLastError.rsp` | `_Win32_SetLastError_` on each function. |
| `supportedOS.rsp` | [Native version-guard inference](#supported-windows-versions-from-native-guards), associated with AST declarations through preprocessor/source provenance. Correct inaccurate or missing SDK guards; do not migrate entries to custom availability annotations. Retire the existing sidecar only after inference and discrepancy review are ready. |
| `libMappingsManual.rsp` | `_Win32_ImportLibrary_`; scanning remains default. |
| `libMappings.rsp` | Import-library scan, with header override only where needed. |
| `autoTypes.json` | Move cleanup and invalid-value semantics to producer returns/output parameters; no typedef ownership and no pseudo handles. |
| `enums.json` | Unscoped `_Win32_Enum_` / `_Win32_FlagsEnum_` groups with native integer storage at associated use sites; preserve loose constants with `_Win32_AssociatedConstant_`. |
| `functionPointerFixups.json` | Replace with callback typedef-alias resolution and correct pointer-depth handling in the generator; use a guarded corrected declaration only when the SDK declaration itself is unsuitable for metadata. |
| `emitter.settings.rsp --memberRemap` | Correct guarded declaration/name in the header; use an annotation only when the native spelling must remain different. |
| `emitter.settings.rsp --memberRemap` entries using `[ContainsInteriorPointers]` | Prefix the same caller-owned buffer parameter with `_Win32_ContainsInteriorPointers_`, preserving native types and SAL. Keep these sidecars as the bridge until the header transport and consumer support ship; do not silently drop them. |
| scraper type/tag remaps | Correct typedef/tag relationship in headers; namespace-qualified C++ types remain native. |
| exclusions | Correct header guards or metadata-only exclusion annotation if the declaration truly must not be emitted. No silent consumer list. |
| array/string/size overrides | Correct the declaration type and existing SAL/MIDL contract; do not add parallel Win32 buffer annotations. |
| COM/manual metadata | Guarded declarations and method/parameter annotations in the authoritative header. |
| documentation mappings | Documentation tooling concern; not required for functional winmd equivalence. |
| APIs absent from the selected SDK | Omit them from that metadata release. Consumers that require them use metadata generated from an SDK that still contains them. |

### Macro-only and non-owning declarations

Declaration annotations cannot attach to a preprocessor macro or to a header that merely
references a declaration owned elsewhere.

- For object-like constant macros, add a guarded annotated constant declaration when the
  value and native type are authoritative.
- For function-like macros, preserve the macro for normal compilation and represent
  functional metadata through a guarded metadata-only function/constant declaration or
  an explicit annotated-macro construct consumed before Clang declaration traversal.
- Correct version guards in the header that owns the complete declaration. Put
  ownership annotations there as well, not on aliases or references.
- Do not synthesize declarations or values absent from the selected SDK.
- Pointer aliases such as `PSECURITY_DESCRIPTOR` do not own pointed-to memory. Use
  producer-specific return/parameter ownership.

## Reviewed semantic decisions

### Caller-owned buffers containing interior pointers

This use-site contract addresses
[microsoft/CsWin32#1839](https://github.com/microsoft/CsWin32/issues/1839).
It is not a blanket assertion that a structure has pointer fields. The same record
may be used by APIs with different storage and ownership rules.

The caller must keep the containing allocation alive and continuously at the address
used by native code, from the call that produces the pointers until the last
dereference or copy of their pointed-to data. Pinning only for the native call or
using `GC.KeepAlive` is insufficient for movable managed buffers. Copying a native
record copies its addresses, not its pointees; moving the bytes and re-pinning later
does not repair those addresses. Stable storage can be caller-pinned, stack, or
unmanaged storage, subject to the API's lifetime and alignment requirements.

`ContainsInteriorPointers` does not mean that native code retains the input buffer
(`Retained`), that an allocation is owned or needs cleanup (`RAIIFree`), or that data
is offset-based/self-relative. A self-relative security descriptor alone is not a
reason to annotate a buffer. A returned absolute pointer into a containing allocation
is, even when its pointee is itself self-relative.

The annotation is conservative across supported information levels/discriminators:
at least one supported result layout may contain such pointers. It neither asserts
that every result or every pointer field has that provenance nor describes record
types, counts, byte extents, success conditions, encodings, alignment, or bounds.
Keep existing SAL and consult each API's documentation for these details. In
particular, `EnumServicesStatusEx.pcbBytesNeeded` reports space needed for remaining
entries, not a universal success-time valid byte extent. Projection consumers should
preserve the native pointer parameter and suppress convenience span/ref overloads
that pin movable storage only during the call. No custom stable-span type is required.

The current winmd bridge uses the existing emitter response-file mechanism:

```text
--memberRemap
EnumPrinterDriversW::pDriverInfo=[ContainsInteriorPointers]
```

The attribute is declared in `generation/WinSDK/manual/Metadata.cs`, with
`AttributeUsage(AttributeTargets.Parameter, AllowMultiple = false, Inherited = false)`.
Its parameterless constructor and lack of named arguments encode a valueless custom
attribute on the parameter. The C# scraper also accepts the explicit header
annotation. Remove the corresponding sidecar entry when the SDK supplies it.
Do not infer the relationship from a pointer-bearing record.

#### Verified initial sidecar inventory

`A/W` below means both declarations. Only the specified buffer parameters are
annotated; their record types, input parameters, size outputs, and return values are
not. The printer function/record documentation and `winspool.h`, the token
documentation and `securitybaseapi.h`/`winnt.h`, and the package documentation and
`appmodel.h` define the output layouts. Parameter names below use the selected SDK
header spellings, even where the documentation uses a different name.

| API | Parameter | Contract basis |
| --- | --- | --- |
| [AddJobA/W](https://learn.microsoft.com/windows/win32/printdocs/addjob) | `pData` | `ADDJOB_INFO_1` and its pointed-to path string share the supplied buffer. |
| [EnumFormsA/W](https://learn.microsoft.com/windows/win32/printdocs/enumforms), [GetFormA/W](https://learn.microsoft.com/windows/win32/printdocs/getform) | `pForm` | Returned `FORM_INFO_1/2` records include name/string pointers; the caller supplies the result storage. No separately owned string allocation is returned. |
| [EnumJobsA/W](https://learn.microsoft.com/windows/win32/printdocs/enumjobs), [GetJobA/W](https://learn.microsoft.com/windows/win32/printdocs/getjob) | `pJob` | The buffer includes `JOB_INFO` records and the strings/data their members point to. Scalar-only job information levels remain conservatively covered. |
| [EnumMonitorsA/W](https://learn.microsoft.com/windows/win32/printdocs/enummonitors) | `pMonitor` | The buffer includes `MONITOR_INFO_1/2` records and their strings. Documentation calls this parameter `pMonitors`. |
| [EnumPortsA/W](https://learn.microsoft.com/windows/win32/printdocs/enumports) | `pPort` | The buffer includes `PORT_INFO_1/2` records and their strings. Documentation calls this parameter `pPorts`. |
| [EnumPrinterDataExA/W](https://learn.microsoft.com/windows/win32/printdocs/enumprinterdataex) | `pEnumValues` | Returned [PRINTER_ENUM_VALUES](https://learn.microsoft.com/windows/win32/printdocs/printer-enum-values) records point to retrieved names and value data in the result storage. |
| [EnumPrinterDriversA/W](https://learn.microsoft.com/windows/win32/printdocs/enumprinterdrivers), [GetPrinterDriverA/W](https://learn.microsoft.com/windows/win32/printdocs/getprinterdriver), [GetPrinterDriver2W](https://learn.microsoft.com/windows/win32/printdocs/getprinterdriver2) | `pDriverInfo` | The buffer includes `DRIVER_INFO` records and their strings/other pointed-to data. |
| [EnumPrintersA/W](https://learn.microsoft.com/windows/win32/printdocs/enumprinters) | `pPrinterEnum` | The buffer includes `PRINTER_INFO` records and pointed-to strings/data. |
| [GetPrinterA/W](https://learn.microsoft.com/windows/win32/printdocs/getprinter) | `pPrinter` | The buffer includes the selected `PRINTER_INFO` record and pointed-to strings/data, including absolute pointers to DEVMODE/security-descriptor storage where present. |
| [EnumPrintProcessorDatatypesA/W](https://learn.microsoft.com/windows/win32/printdocs/enumprintprocessordatatypes) | `pDatatypes` | The buffer includes `DATATYPES_INFO_1` records and their strings. |
| [EnumPrintProcessorsA/W](https://learn.microsoft.com/windows/win32/printdocs/enumprintprocessors) | `pPrintProcessorInfo` | The buffer includes `PRINTPROCESSOR_INFO_1` records and their strings. |
| [EnumServicesStatusExA/W](https://learn.microsoft.com/windows/win32/api/winsvc/nf-winsvc-enumservicesstatusexw) | `lpServices` | The documentation explicitly includes `ENUM_SERVICE_STATUS_PROCESS` records and the strings their members point to in this buffer. |
| [GetTokenInformation](https://learn.microsoft.com/windows/win32/api/securitybaseapi/nf-securitybaseapi-gettokeninformation) | `TokenInformation` | Information-class-dependent records such as `TOKEN_USER`, `TOKEN_GROUPS`, `TOKEN_OWNER`, and `TOKEN_DEFAULT_DACL` point to SID/ACL storage in the supplied result buffer. Scalar-only classes remain conservatively covered. |
| [GetCurrentPackageId](https://learn.microsoft.com/windows/win32/api/appmodel/nf-appmodel-getcurrentpackageid), [GetPackageId](https://learn.microsoft.com/windows/win32/api/appmodel/nf-appmodel-getpackageid), [PackageIdFromFullName](https://learn.microsoft.com/windows/win32/api/appmodel/nf-appmodel-packageidfromfullname) | `buffer` | The buffer contains a `PACKAGE_ID` and its pointed-to identity strings, rather than an independent allocation. |
| [GetCurrentPackageInfo](https://learn.microsoft.com/windows/win32/api/appmodel/nf-appmodel-getcurrentpackageinfo), [GetCurrentPackageInfo2](https://learn.microsoft.com/windows/win32/api/appmodel/nf-appmodel-getcurrentpackageinfo2), [GetPackageInfo](https://learn.microsoft.com/windows/win32/api/appmodel/nf-appmodel-getpackageinfo), [GetPackageInfo2](https://learn.microsoft.com/windows/win32/api/appmodel/nf-appmodel-getpackageinfo2) | `buffer` | The buffer contains `PACKAGE_INFO` records with path/identity strings and nested `PACKAGE_ID` string pointers. |
| [GetPackageApplicationIds](https://learn.microsoft.com/windows/win32/api/appmodel/nf-appmodel-getpackageapplicationids) | `buffer` | This single byte buffer contains the array of app-ID string pointers and the strings they reference; `count` counts entries in that pointer table. It has no separate pointer-array output parameter. |

#### Exclusions and relationship limitations

[GetPackagesByPackageFamily](https://learn.microsoft.com/windows/win32/api/appmodel/nf-appmodel-getpackagesbypackagefamily)
and [FindPackagesByPackageFamily](https://learn.microsoft.com/windows/win32/api/appmodel/nf-appmodel-findpackagesbypackagefamily)
return `packageFullNames` as a separate caller-supplied pointer array whose elements
point into the companion `buffer` of UTF-16 characters. The string buffer itself does
not contain pointers, and the pointer array does not point into its own allocation.
Annotating either parameter with this single-buffer marker would be false. A future
cross-parameter provenance relationship must identify both the pointer-bearing output
and its borrowed-storage parameter so consumers can suppress unsafe projections of the
companion buffer too. These APIs remain an explicitly uncovered projection hazard,
not a declaration that their current convenience overloads are safe.

Do not annotate flat package full-name/family-name/path outputs, the independent
string outputs of `PackageNameAndPublisherIdFromFamilyName`, or package dependency
outputs allocated with `HeapAlloc` merely because the API is in `appmodel.h`.
`PackageFullNameFromId`/`PackageFamilyNameFromId` consume pointer-bearing input records
but return flat strings. Separately owned allocations and offset-only data require
their own contracts, not this marker.

`GetPackageInfo3` and numbered `FindPackagesByPackageFamily` variants are not declared
in the selected headers; do not invent annotations or declarations for them.
[GetCurrentPackageInfo3](https://learn.microsoft.com/windows/win32/appxpkg/appmodel/nf-appmodel-getcurrentpackageinfo3)
is not annotated: its currently declared discriminator is
`PackageInfo3Type_PackageInfoGeneration`, and its public documentation mixes a
generation-ID description with `PACKAGE_INFO` array wording. A clarified, supported
pointer-bearing result contract is required before adding a sidecar.

`GetPrinterDriver2A` is declared but documented to always return
`ERROR_NOT_SUPPORTED`, so only `GetPrinterDriver2W` has an annotated output contract.
Flat printer directory/name/registry-data outputs, `EnumPrinterKey` MULTI_SZ output,
separately allocated printer notification data, and pointer-bearing printer input
records are not blanket-annotated. This inventory is reviewed coverage, not exhaustive
discovery of every Win32 interior-pointer-producing API.

### COM outputs

Use standard `_COM_Outptr_` SAL variants where present. Eligible IID/PPV pairs may be
recognized by convention. Do not introduce a custom Win32 COM-out-pointer annotation.

### String termination

- `WAVEHDR::lpData` is binary data and should not use a string typedef. In the
  `WIN32METADATA` declaration, spell it as an appropriately typed character/byte
  pointer and preserve its byte-count relationship with SAL.
- `GetVolumePathNamesForVolumeNameW` already carries `_NullNull_terminated_`. Fix the
  SAL-to-RDL-to-winmd preservation path; do not modify the SDK declaration.
- Classify the remaining NuGet `NotNullTerminated` occurrences as incorrect string
  typedefs, counted buffers, or double-NUL strings. Correct the declaration type or SAL
  rather than preserving `NotNullTerminated` as a custom annotation.

### Return and success behavior

- `RetVal` identifies the output parameter selected as the friendly projected return.
  Both CsWin32 and windows-rs consume it.
- `Retained` identifies a pointer that the API may use after the function returns. The
  caller follows the API documentation to determine the end of that lifetime. CsWin32
  uses it to suppress lifetime-unsafe overloads; windows-rs consumer policy remains
  unresolved.
- `_Win32_PreserveResult_` means that a projection must not transform or discard the
  exact result. It covers APIs represented in existing metadata by
  `CanReturnErrorsAsSuccess` or `CanReturnMultipleSuccessValues`.
  `_Success_` and `_Return_type_success_` remain useful static-analysis predicates but
  do not express this projection rule.
- `EnumWindows` must not carry `SupportsLastError`; preserve its raw `BOOL` result
  because `FALSE` can mean intentional callback termination.

### Struct size fields

No SAL annotation specifically identifies a field as the structure's initialization
size. Neither CsWin32 nor windows-rs consumes `StructSizeField`. Defer a source
annotation until a projection defines concrete initializer behavior, including
versioned structures that intentionally accept an older size.

### Obsolete fields

Prefer standard, metadata-only guarded C++ `[[deprecated]]` syntax and teach the Clang
pipeline to emit `ObsoleteAttribute`. `IMAGE_OPTIONAL_HEADER32::LoaderFlags` and the
64-bit equivalent are the canonical examples.

### Enums and associated constants

Use unscoped constant groups for `ENUM_SERVICE_TYPE`, `SERVICE_START_TYPE`, and
`SERVICE_ERROR`. The SDK exposes `DWORD` parameters and macro constants. Keep
`SERVICE_NO_CHANGE` as a global constant and apply
`_Win32_AssociatedConstant_(SERVICE_NO_CHANGE)` to each related enum. This preserves
existing projected names without introducing duplicate unscoped enumerators.

### Documentation

Documentation attributes are not required for functional winmd equivalence. The
follow-up is to revisit scraping windows-docs and the stale
`Microsoft.Windows.SDK.Win32Docs` package process, which appears to have required a
manual merge/cross-reference step.

## Native fidelity requirements

The unified pipeline must preserve native behavior represented by direct windows-rs
generation:

1. Read `__declspec(align(...))`/Clang alignment independently from packing. `CONTEXT`
   is aligned to 16 on x64/arm64 and packed/aligned to 4 on x86.
2. Evaluate constants using compiler integer literal and conversion rules.
   High-bit `IO_REPARSE_TAG_*` constants must remain `u32`.
3. Keep `EnumWindows` as raw `BOOL` without unconditional last-error transformation.
4. Keep `LocalFree` as raw `HLOCAL`; `NULL` means success.
5. Preserve C/C++ constness through RDL and winmd. The current direct RDL path retains
   `*const`, but winmd emission must also retain `ConstAttribute`.
6. Preserve explicit SAL and MIDL contracts. An unannotated pointer does not
   promise one writable element. Keep analyzer or projection defaults separate
   from published API guarantees.

`CONTEXT` is the canonical alignment example:

```cpp
#if defined(_M_AMD64) || defined(_M_ARM64)
typedef struct DECLSPEC_ALIGN(16) _CONTEXT {
    // Architecture-specific fields.
} CONTEXT;
#else
#pragma pack(push, 4)
typedef struct _CONTEXT {
    // Architecture-specific fields.
} CONTEXT;
#pragma pack(pop)
#endif
```

No custom annotation is required. The consumer preserves compiler alignment separately
from packing and emits the architecture-specific layout.

Differences from the NuGet winmd are intentional when the NuGet baseline conflicts with
the native declaration or API contract.

## Reviewed API-specific conclusions

| Example | Implementation conclusion |
| --- | --- |
| `CoGetClassObject` | Add only the `CLSCTX` association. `CLSCTX` already exists in `shared/WTypesbase.h`; use existing COM output SAL. |
| `AddFontResourceExW` | Group the existing flag constants and associate the group with the native integer parameter. |
| `ADsBuildVarArrayInt` | Do not add direction annotations solely to reproduce an analyzer default. |
| `JetTerm` | Preserve `JET_API_PTR` as an architecture-neutral pointer-sized type. A typed `JET_ERR` definition is acceptable only if it remains ABI-compatible with `int`; no `ProjectAs` annotation is needed. |
| `D2D1CreateDevice` | No declaration punctuation or return-type annotation gap was established. |
| `K32EnumProcesses` | The windows-rs baseline may be more accurate, but duplicate flat names are confusing. Preserve as an explicit team naming-policy decision rather than forcing NuGet parity. |
| `NdrClientCall2` | Leave direction unspecified where the native contract does not establish it. |
| `IDXGIFactory1::EnumAdapters1` | Add `_Win32_PreserveResult_` so `DXGI_ERROR_NOT_FOUND` remains observable during normal enumeration. |
| `DoDragDrop` | Add `_Win32_PreserveResult_` so distinct successful outcomes are not collapsed. |
| `HttpReceiveHttpRequest` | Keep `Retained`; CsWin32 uses it, while windows-rs behavior still needs a decision. |
| `RasEnumConnectionsW` | Preserve both element-count and byte-capacity relationships; they are distinct and consumed. |
| `CERT_INFO::rgExtension` | Defer `CountFieldName` until a field-array projection is defined. |
| `UCharIterator::move` | Preserve the native callback pointer level. The pointer alone does not imply a direction. |
| `MONITORINFOEXW` | Existing C++ inheritance/C layout prefix is sufficient; do not add `NativeInheritance`. |

## Consumer requirements

Both the C# and windows-rs consumers must:

- parse annotations on functions, methods, returns, parameters, records, enums, fields,
  constants, and typedefs;
- preserve repeated attributes;
- validate annotation names, values, and targets;
- preserve native ABI types, calling conventions, and pointer depths; enum associations
  describe values without changing native storage;
- resolve canonical callback aliases consistently at declarations and references;
- use annotations only while `WIN32METADATA` is enabled;
- emit the standard `Windows.Win32.Foundation.Metadata` attribute types into the generated winmd;
- generate x86, x64, and arm64 metadata from the same annotated headers;
- preserve compiler-derived constant types, alignment, packing, and native constness;
- resolve object-like macros used as annotation values in the declaration's
  preprocessor context and evaluate the expanded constant expression;
- preserve explicit direction and leave missing direction unspecified;
- infer supported Windows-version scopes from native preprocessor/source provenance,
  retaining unresolved cases for diagnostics rather than inventing availability;
- retain raw signatures where metadata does not justify an opinionated transformation.

For large validation runs, windows-rs supports `WIN32METADATA_SEQUENTIAL=1` to process
architectures serially. This does not change metadata semantics; it avoids a worker-pool
deadlock observed with the expanded header set and makes architecture failures
deterministic.

### Conformance

For each supported semantic, both consumers must verify the final x86, x64, and
arm64 WinMD, including native ABI types, layouts, calling conventions, and pointer
depths. Preserve existing SAL direction, optionality, count/size relationships, and
MIDL/RPC semantics through the actual IDL-to-header-to-metadata path. Ordinary native
compilation must retain the declaration's signature, layout, and existing annotations.

AST recognition, an annotation carrier, or a passing transport-only fixture does not
establish end-to-end support. Identify missing reader behavior explicitly and keep it
distinct from source-transport support. A gap in either consumer neither narrows the
shared SDK annotation contract nor establishes that the other consumer implements it.

## Equivalence definition

Logical equivalence is evaluated by declaration identity and behavior rather than byte
identity or namespace partitioning. For each API/type, compare:

- native name and kind;
- calling convention and import module;
- parameter order, direction, native type, pointer depth, and array/size semantics;
- return type and ownership;
- enum underlying type, members, values, scoped/flags semantics;
- struct layout, fields, packing, alignment, inheritance, and size field;
- interfaces, methods, and UUIDs;
- last-error and success semantics;
- supported OS;
- callback canonical names;
- repeatable metadata such as invalid handle values.

Any difference affecting generated bindings or safe resource use is a functional gap and
requires a source syntax, consumer behavior, patch, and regression test.

## Implementation plan

### Phase 1: implement the reviewed vocabulary

1. Limit the annotation header, parser, fixtures, and documentation to the vocabulary
   defined by this specification.
2. Keep `CountFieldName`, `StructSizeField`, and `NativeInheritance` out of the initial
   vocabulary unless a concrete consumer and canonical gap are demonstrated.
3. Use MIDL `[retval]` where authoritative and `_Win32_Retval_` only for C/C++-authored
   declarations that lack the MIDL-generated comment.
4. Normalize function, return, parameter, and field annotations to SAL-style prefix
   placement. Do not use post-declarator return annotations.
5. Keep explicit annotations only for producer ownership/invalid values, retained
   parameters, exact-result behavior, enum associations, and other
   semantics that existing C/C++/SAL/MIDL cannot express.

### Phase 2: complete windows-rs source fidelity

1. Preserve explicit SAL contracts and native constness through final winmd emission.
2. Preserve `_NullNull_terminated_` and MIDL-generated `[retval]` comment semantics.
3. Preserve compiler-derived alignment and constant types with regression coverage.
4. Add standard `[[deprecated]]` to `ObsoleteAttribute` handling.
5. Add or confirm consumer tests for `Retained`, exact-result preservation, and
   producer-site ownership.
6. Retain the direct-generation behavior for `EnumWindows` and `LocalFree`.
7. Implement native version-guard provenance and inference, with the coverage and
   unresolved-case handling defined above; do not add SupportedOS input annotations.

### Phase 3: patch canonical SDK examples

1. `OpenPrinterW`: use raw `HANDLE*` annotated with
   `_Win32_RAIIFree_(ClosePrinter, 0, INVALID_HANDLE_VALUE)`.
2. `CoGetClassObject`: associate `dwClsContext` with the existing `CLSCTX` declaration;
   use existing COM output SAL.
3. `AddFontResourceExW`: group the flag constants and associate the flags use.
4. `WAVEHDR::lpData`: use a non-string pointer type and existing byte-count SAL.
5. `AcceptSecurityContext`: preserve the native `SECURITY_STATUS` return and add
   `_Win32_PreserveResult_`; do not introduce `ProjectAs`.
6. `PTOP_LEVEL_EXCEPTION_FILTER`: make the generator resolve the public callback name
   from the typedef-alias graph without a header annotation.
7. Service configuration enums: add unscoped constant groups, parameter
   associations, and `AssociatedConstant` annotations for `SERVICE_NO_CHANGE`.
8. `CM_NOTIFY_FILTER`: defer struct-size projection metadata until a consumer exists.
9. `IMAGE_OPTIONAL_HEADER32/64::LoaderFlags`: add guarded standard deprecation syntax.

### Phase 4: migrate the remaining sidecars by family

1. Ownership and invalid values at producer sites.
2. Unscoped constant groups, associated constants, and parameter
   associations.
3. Result behavior and retained parameters.
4. Correct native pointer types and existing SAL count/byte-size/string semantics.
5. Generator callback-alias and pointer-depth fixes.
6. Obsolete and other proven type-level semantics.
7. Import library and last error; native version-guard inference; documentation-source
   work.

For each family, require a canonical header example, source-to-RDL test, RDL-to-winmd
test, generated binding test where behavior changes, and logical comparison to both the
NuGet reference and current direct windows-rs output.

### Phase 5: equivalence and rollout

1. Select a shipped SDK and generate x86, x64, and arm64 metadata only from that SDK's
   declarations plus temporary patches for changes intended to ship in that SDK.
2. Compare by logical declaration identity and attribute behavior, not byte identity.
3. Classify every difference as:
   - required parity with win32metadata;
   - an intentional windows-rs/native-SDK fidelity improvement;
   - projection-only behavior;
   - unsupported/deferred metadata with no current consumer.
4. Run CsWin32 and windows-rs projection regressions for ownership, retval, arrays,
   struct initialization, COM output, success behavior, and architecture layout.
5. Upstream the windows-rs changes and SDK header changes in reviewable annotation
   families, then remove the corresponding sidecars.
