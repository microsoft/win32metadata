using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ClangSharpSourceToWinmdTests
{
    [TestClass]
    public class SdkPatchTests
    {
        private const string Version = "10.0.28000.2705";

        [TestMethod]
        public void LegacyMidl_PreservesRetvalSpellingsAndLineBasedConversion()
        {
            using var fixture = new Fixture();
            const string mixed = "HRESULT Mixed([in] int a, [out, annotation(\"_COM_Outptr_\")] void** b);";
            string input = fixture.Header("legacy.idl", Encoding.UTF8.GetBytes(
                "HRESULT Value([out, retval] int* p);\n" +
                "HRESULT Object([out, iid_is(iid), retval] void** p);\n" +
                "HRESULT Unique([in, unique] int* p);\n" + mixed + "\n"));
            string output = Path.Combine(fixture.Path, "legacy.converted.idl");
            var result = fixture.Run($"& {Quote(Script("ConvertMidlAttributesToSalAnnotations.ps1"))} {Quote(input)} {Quote(output)} -Legacy");
            Assert.AreEqual(0, result.ExitCode, result.Output);
            CollectionAssert.AreEqual(new[]
            {
                "HRESULT Value([out, retval][annotation(\"_Out_retval_\")] int* p);",
                "HRESULT Object([out, iid_is(iid), retval][annotation(\"_COM_Outptr_retval_\")] void** p);",
                "HRESULT Unique([in, unique][annotation(\"_In_\")] int* p);",
                mixed,
            }, File.ReadAllLines(output));
        }

        [TestMethod]
        public void MixedMidl_ConvertsOtherParametersWithoutChangingAuthoredAnnotationsOrNonCode()
        {
            using var fixture = new Fixture();
            var cases = new (string Input, string Expected)[]
            {
                (@"HRESULT F([in] int a, [out, annotation(""_COM_Outptr_"")] void** b);",
                 @"HRESULT F([in][annotation(""_In_"")] int a, [out, annotation(""_COM_Outptr_"")] void** b);"),
                (@"HRESULT F([in, annotation(""_In_opt_"")] int* a, [out] int* b);",
                 @"HRESULT F([in, annotation(""_In_opt_"")] int* a, [out][annotation(""_Out_"")] int* b);"),
                (@"HRESULT F([in][annotation (""_In_opt_"")] int* a, [out] int* b);",
                 @"HRESULT F([in][annotation (""_In_opt_"")] int* a, [out][annotation(""_Out_"")] int* b);"),
                (@"HRESULT F([annotation(""_Out_writes_(n)"")] [out, size_is(n)] int* a, [in] int n);",
                 @"HRESULT F([annotation(""_Out_writes_(n)"")] [out, size_is(n)] int* a, [in][annotation(""_In_"")] int n);"),
                (@"HRESULT F([in] [out] int* a, [out, iid_is(iid)] void** b);",
                 @"HRESULT F([in, out][annotation(""_Inout_"")] int* a, [out, iid_is(iid)][annotation(""_COM_Outptr_"")] void** b);"),
                (@"HRESULT F([in]/* keep [out] */[out] int* a);",
                 @"HRESULT F([in,/* keep [out] */out][annotation(""_Inout_"")] int* a);"),
                (@"HRESULT F([in, defaultvalue(""[out][in]"")] int a);",
                 @"HRESULT F([in, defaultvalue(""[out][in]"")][annotation(""_In_"")] int a);"),
                (@"HRESULT F([annotation(""text \""[out][in]\"" // /* annotation("")] int a, [in] int b);",
                 @"HRESULT F([annotation(""text \""[out][in]\"" // /* annotation("")] int a, [in][annotation(""_In_"")] int b);"),
                (@"const char* s = ""[out][in] annotation(\""x\"")""; HRESULT F([out] int* a);",
                 @"const char* s = ""[out][in] annotation(\""x\"")""; HRESULT F([out][annotation(""_Out_"")] int* a);"),
                ("// [in][out] annotation(\"ignored\")\nHRESULT F([in] int a);",
                 "// [in][out] annotation(\"ignored\")\nHRESULT F([in][annotation(\"_In_\")] int a);"),
                ("/* [in]\n[out] annotation(\"ignored\") */ HRESULT F([in] int a);",
                 "/* [in]\n[out] annotation(\"ignored\") */ HRESULT F([in][annotation(\"_In_\")] int a);"),
                (@"HRESULT F([in] int a); // [out][in] annotation(""ignored"")",
                 @"HRESULT F([in][annotation(""_In_"")] int a); // [out][in] annotation(""ignored"")"),
                (@"cpp_quote (""HRESULT F([out] int* p);"")",
                 @"cpp_quote (""HRESULT F([out] int* p);"")"),
                (@"  #pragma message(""[in]"")", @"  #pragma message(""[in]"")"),
                (@"[uuid(""00000000-0000-0000-0000-000000000000"")] interface F;",
                 @"[uuid(""00000000-0000-0000-0000-000000000000"")] interface F;"),
                (@"HRESULT F([string, unique] wchar_t* p, int a[4]);",
                 @"HRESULT F([string, unique] wchar_t* p, int a[4]);"),
                (@"HRESULT F([out, size_is(counts[index])] int* p);",
                 @"HRESULT F([out, size_is(counts[index])][annotation(""_Out_writes_(counts[index])"")] int* p);"),
                (@"const char c = '['; HRESULT F([out] int* p);",
                 @"const char c = '['; HRESULT F([out][annotation(""_Out_"")] int* p);"),
                ("HRESULT F([out, annotation(\"text\\\n[in][out]\")] int* a, [in] int b);",
                 "HRESULT F([out, annotation(\"text\\\n[in][out]\")] int* a, [in][annotation(\"_In_\")] int b);"),
                (@"HRESULT F([in] int a, [out, annotation /* keep */ (""_Out_"")] int* b);",
                 @"HRESULT F([in][annotation(""_In_"")] int a, [out, annotation /* keep */ (""_Out_"")] int* b);"),
                (@"HRESULT F([in] [out, size_is(counts[x][y])] int* p);",
                 @"HRESULT F([in, out, size_is(counts[x][y])][annotation(""_Inout_updates_(counts[x][y])"")] int* p);"),
                (@"HRESULT F([in, out, unique, size_is(capacity), length_is(*written)] byte* p);",
                 @"HRESULT F([in, out, unique, size_is(capacity), length_is(*written)][annotation(""_Inout_updates_to_opt_(capacity,*written)"")] byte* p);"),
                (@"HRESULT F([in, unique, size_is(cbReserved1)] byte *reserved1);",
                 @"HRESULT F([in, unique, size_is(cbReserved1)][annotation(""_In_reads_opt_(cbReserved1)"")] byte *reserved1);"),
                (@"HRESULT F([out, unique, size_is(capacity), length_is(*written)] byte* p);",
                 @"HRESULT F([out, unique, size_is(capacity), length_is(*written)][annotation(""_Out_writes_to_opt_(capacity,*written)"")] byte* p);"),
                (@"HRESULT F([in, unique] int* p, [out, unique] int* q);",
                 @"HRESULT F([in, unique][annotation(""_In_opt_"")] int* p, [out, unique][annotation(""_Out_opt_"")] int* q);"),
                (@"HRESULT F([out, unique, iid_is(iid)] void** p);",
                 @"HRESULT F([out, unique, iid_is(iid)][annotation(""_COM_Outptr_opt_"")] void** p);"),
                (@"HRESULT F([out, retval] int* p, [in] int n);",
                 @"HRESULT F([out, retval][annotation(""_Out_"")] int* p, [in][annotation(""_In_"")] int n);"),
                (@"HRESULT F([out, retval, iid_is(iid)] void** p);",
                 @"HRESULT F([out, retval, iid_is(iid)][annotation(""_COM_Outptr_"")] void** p);"),
                (@"HRESULT F([out, retval, unique, iid_is(iid)] void** p);",
                 @"HRESULT F([out, retval, unique, iid_is(iid)][annotation(""_COM_Outptr_opt_"")] void** p);"),
                (@"HRESULT F([out, retval, unique, size_is(capacity), length_is(*written)] byte* p);",
                 @"HRESULT F([out, retval, unique, size_is(capacity), length_is(*written)][annotation(""_Out_writes_to_opt_(capacity,*written)"")] byte* p);"),
                (@"HRESULT F([in, unique, annotation(""_In_"")] int* p, [out] int* q);",
                 @"HRESULT F([in, unique, annotation(""_In_"")] int* p, [out][annotation(""_Out_"")] int* q);"),
                (@"HRESULT F([annotation(""_In_"")][annotation(""_Out_"")][in, out] int* p);",
                 @"HRESULT F([annotation(""_In_"")][annotation(""_Out_"")][in, out] int* p);"),
                (@"HRESULT F([out, retval, annotation(""_Out_"")] int* p); // retval must remain native",
                 @"HRESULT F([out, retval, annotation(""_Out_"")] int* p); // retval must remain native"),
                ("HRESULT F([in]\n[annotation(\"_In_opt_\")] int* p, [out] int* q);",
                 "HRESULT F([in]\n[annotation(\"_In_opt_\")] int* p, [out][annotation(\"_Out_\")] int* q);"),
                ("HRESULT F([in,\n out, unique] int* p);",
                 "HRESULT F([in,\n out, unique][annotation(\"_Inout_opt_\")] int* p);"),
                ("HRESULT F([in]\n/* [out] */[annotation(\"_In_opt_\")] int* p);",
                 "HRESULT F([in]\n/* [out] */[annotation(\"_In_opt_\")] int* p);"),
                ("HRESULT F([out,\n annotation(\"_Out_opt_\")] int* p, [in] int n);",
                 "HRESULT F([out,\n annotation(\"_Out_opt_\")] int* p, [in][annotation(\"_In_\")] int n);"),
            };
            string command = "";
            for (int i = 0; i < cases.Length; i++)
            {
                string input = fixture.Header($"case{i}.idl", Encoding.UTF8.GetBytes(cases[i].Input));
                string output = Path.Combine(fixture.Path, $"case{i}.converted.idl");
                string repeated = Path.Combine(fixture.Path, $"case{i}.repeated.idl");
                command += $"& {Quote(Script("ConvertMidlAttributesToSalAnnotations.ps1"))} {Quote(input)} {Quote(output)}; " +
                    $"& {Quote(Script("ConvertMidlAttributesToSalAnnotations.ps1"))} {Quote(output)} {Quote(repeated)}; ";
            }
            var result = fixture.Run(command);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            for (int i = 0; i < cases.Length; i++)
            {
                string output = Path.Combine(fixture.Path, $"case{i}.converted.idl");
                Assert.AreEqual(cases[i].Expected.Replace("\n", Environment.NewLine) + Environment.NewLine,
                    File.ReadAllText(output), $"Mixed MIDL case {i}");
                CollectionAssert.AreEqual(File.ReadAllBytes(output),
                    File.ReadAllBytes(Path.Combine(fixture.Path, $"case{i}.repeated.idl")), $"Idempotence case {i}");
            }
        }

        [TestMethod]
        public void MixedMidl_RealRegbagPreservesInputsAndComOutputThroughMidlAndEveryFinalTarget()
        {
            using var fixture = new Fixture();
            string sdk = LastErrorHeaderTests.SdkPackagePath();
            string include = Path.Combine(sdk, "c", "include", "10.0.28000.0");
            byte[] original = File.ReadAllBytes(Path.Combine(include, "um", "regbag.idl"));
            string source = fixture.Header("regbag.idl", original);
            string converted = Path.Combine(fixture.Path, "converted");
            Directory.CreateDirectory(converted);
            var pending = new Queue<string>(new[] { "regbag.idl" });
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string command = "";
            while (pending.Count > 0)
            {
                string name = pending.Dequeue();
                if (!seen.Add(name)) continue;
                string input = name == "regbag.idl" ? source :
                    new[] { "um", "shared", "winrt" }.Select(area => Path.Combine(include, area, name)).Single(File.Exists);
                foreach (Match import in Regex.Matches(File.ReadAllText(input),
                    @"(?im)^\s*(?:import\s+|#include\s*)[""<]([^"">]+\.idl)["">]"))
                    pending.Enqueue(import.Groups[1].Value);
                command += $"& {Quote(Script("ConvertMidlAttributesToSalAnnotations.ps1"))} {Quote(input)} {Quote(Path.Combine(converted, name))}; ";
            }
            string header = Path.Combine(fixture.Headers, "um", "regbag.h");
            string setup = ". " + Quote(Script("CommonUtils.ps1")) +
                "; $env:Path += ';' + (Get-VcDirPath -Arch x86 -HostArch x86); ";
            string midl = "& " +
                Quote(Path.Combine(sdk, "c", "bin", "10.0.28000.0", "x86", "midl.exe")) +
                " " + Quote(Path.Combine(converted, "regbag.idl")) + " /out " + Quote(converted) +
                " /header " + Quote(header) +
                " /no_warn /DUNICODE /D_UNICODE /DWINVER=0x0A00 /D_APISET_MINWIN_VERSION=0x010F /DNTDDI_VERSION=0x0A00000C" +
                " /DBUILD_UMS_ENABLED=0 /DBUILD_WOW64_ENABLED=0 /DBUILD_ARM64X_ENABLED=0 /DEXECUTABLE_WRITES_SUPPORT=0" +
                " /D_USE_DECLSPECS_FOR_SAL=1 /D_CONTROL_FLOW_GUARD_SVCTAB=1 /DMIDL_PASS=1 /D_AMD64_ /D_WIN64 /D_WCHAR_T_DEFINED" +
                " /no_stamp /nologo /no_settings_comment /lcid 1033 /sal /amd64 /target NT100 /Zp8" +
                " /I " + Quote(converted) + " /I " + Quote(Path.Combine(include, "um")) +
                " /I " + Quote(Path.Combine(include, "shared")) + " /I " + Quote(Path.Combine(include, "winrt")) +
                " /I " + Quote(Path.Combine(Root(), "scripts", "inc")) +
                "; if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }; ";
            string mixed = Encoding.Latin1.GetString(original).Replace("[out] LPVOID *ppBag",
                "[out, annotation(\"_COM_Outptr_\")] LPVOID *ppBag", StringComparison.Ordinal);
            Assert.AreNotEqual(Encoding.Latin1.GetString(original), mixed);
            Assert.IsFalse(mixed.Contains("annotation(\"_In_\")", StringComparison.Ordinal),
                "The converter must infer all four inputs without explicit SAL.");
            string mixedSource = Path.Combine(fixture.Path, "mixed.idl");
            string originalHeader = Path.Combine(fixture.Path, "original.h");
            File.WriteAllBytes(mixedSource, Encoding.Latin1.GetBytes(mixed));
            var result = fixture.Run(setup + command + midl +
                $"Copy-Item -LiteralPath {Quote(header)} -Destination {Quote(originalHeader)}; " +
                $"Copy-Item -LiteralPath {Quote(mixedSource)} -Destination {Quote(source)} -Force; " +
                $"& {Quote(Script("ConvertMidlAttributesToSalAnnotations.ps1"))} {Quote(source)} " +
                $"{Quote(Path.Combine(converted, "regbag.idl"))}; " + midl);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            string before = Encoding.Latin1.GetString(File.ReadAllBytes(originalHeader));
            string outputParameter = @"_Out_(?<suffix>\s+LPVOID\s*\*ppBag)";
            Assert.AreEqual(2, Regex.Matches(before, outputParameter).Count, "C++ method and C vtable slot.");
            CollectionAssert.AreEqual(Encoding.Latin1.GetBytes(Regex.Replace(before, outputParameter, "_COM_Outptr_${suffix}")),
                File.ReadAllBytes(header), "Every regenerated header byte except the two output SAL tokens.");
            string after = Encoding.Latin1.GetString(File.ReadAllBytes(header));
            const string prefix = @"
#define STDMETHODCALLTYPE __stdcall
#define MIDL_INTERFACE(iid) struct __declspec(uuid(iid))
typedef long HRESULT;
typedef unsigned long DWORD;
typedef void* HKEY;
typedef const wchar_t* LPCOLESTR;
typedef void* LPVOID;
struct GUID { unsigned long a; unsigned short b, c; unsigned char d[8]; };
typedef const GUID& REFIID;
struct IUnknown { virtual HRESULT __stdcall QueryInterface(REFIID iid, _COM_Outptr_ void** p) = 0; };
";
            foreach (string target in new[] { "i686-pc-windows-msvc", "x86_64-pc-windows-msvc", "aarch64-pc-windows-msvc" })
            {
                using var emission = new LastErrorHeaderTests.Fixture();
                var legacy = new Dictionary<string, string> { ["ICreatePropBagOnRegKey::Create::ppBag"] = "[ComOutPtr]" };
                result = emission.Scrape(prefix + Definition(before), target, sal: true);
                Assert.AreEqual(0, result.ExitCode, result.Output);
                byte[] expected = File.ReadAllBytes(emission.Emit(legacy));
                result = emission.Scrape(prefix + Definition(after), target, sal: true);
                Assert.AreEqual(0, result.ExitCode, result.Output);
                string winmd = emission.Emit();
                CollectionAssert.AreEqual(expected, File.ReadAllBytes(winmd), target);
                using (var pe = new PEReader(File.OpenRead(winmd)))
                {
                    var reader = pe.GetMetadataReader();
                    var method = reader.MethodDefinitions.Select(reader.GetMethodDefinition)
                        .Single(method => reader.GetString(method.Name) == "Create");
                    var parameters = method.GetParameters().Select(reader.GetParameter)
                        .Where(parameter => parameter.SequenceNumber != 0).ToArray();
                    Assert.AreEqual(6, parameters.Length);
                    CollectionAssert.AreEqual(new[] { "hkey", "subkey", "ulOptions", "samDesired", "iid", "ppBag" },
                        parameters.Select(parameter => reader.GetString(parameter.Name)).ToArray());
                    Assert.IsTrue(parameters.Take(4).All(parameter => parameter.Attributes == ParameterAttributes.In));
                    Assert.AreEqual(ParameterAttributes.Out, parameters[5].Attributes);
                    Assert.AreEqual(MethodImplAttributes.IL, method.ImplAttributes & MethodImplAttributes.PreserveSig);
                    ParameterHeaderTests.AssertAttribute(reader, parameters[5], "ComOutPtrAttribute");
                    var attribute = reader.GetCustomAttribute(parameters[5].GetCustomAttributes().Single());
                    CollectionAssert.AreEqual(new byte[] { 1, 0, 0, 0 }, reader.GetBlobBytes(attribute.Value));
                    CollectionAssert.AreEqual(new byte[] { 0x0f, 0x0f, 0x01 },
                        reader.GetBlobBytes(method.Signature).TakeLast(3).ToArray());
                }
                CollectionAssert.AreEqual(expected, File.ReadAllBytes(emission.Emit(legacy)), "Matching redundant legacy: " + target);
            }

            static string Definition(string text)
            {
                Match definition = Regex.Match(text,
                    @"MIDL_INTERFACE\(""[^""]+""\)\s+ICreatePropBagOnRegKey\s*:\s*public IUnknown\s*\{[\s\S]+?\n\s*\};");
                Assert.IsTrue(definition.Success);
                return definition.Value;
            }
        }

        [TestMethod]
        public void MixedMidl_StockSdkCompilesOptionalCountsAndNativeRetvalWithoutPrivateSal()
        {
            using var fixture = new Fixture();
            string sdk = LastErrorHeaderTests.SdkPackagePath();
            string include = Path.Combine(sdk, "c", "include", "10.0.28000.0");
            string nativeSource = "import \"unknwn.idl\";\n" +
                "[object, uuid(64abea93-aac7-4f3b-a257-976deba89f04), pointer_default(unique)]\n" +
                "interface IProbe : IUnknown {\n" +
                "HRESULT Counted([in, out, unique, size_is(capacity), length_is(*written)] byte* buffer, " +
                "[in] unsigned long capacity, [in, out] unsigned long* written);\n" +
                "HRESULT Value([out, retval] long* result);\n" +
                "HRESULT Object([in] REFIID iid, [out, retval, iid_is(iid)] void** result);\n" +
                "[local] HRESULT LocalValue([out, retval] long* result);\n" +
                "};\n";
            string input = fixture.Header("probe.idl", Encoding.UTF8.GetBytes(nativeSource));
            string converted = Path.Combine(fixture.Path, "converted.idl");
            string resultHeader = Path.Combine(fixture.Headers, "um", "probe.h");
            string regbag = File.ReadAllText(Path.Combine(include, "um", "regbag.idl"));
            string mixedRegbag = regbag.Replace("[in] LPCOLESTR subkey", "[in, unique] LPCOLESTR subkey", StringComparison.Ordinal)
                .Replace("[out] LPVOID *ppBag", "[out, annotation(\"_COM_Outptr_\")] LPVOID *ppBag", StringComparison.Ordinal);
            Assert.AreNotEqual(regbag, mixedRegbag);
            string regbagInput = fixture.Header("regbag.idl", Encoding.UTF8.GetBytes(mixedRegbag));
            string regbagConverted = Path.Combine(fixture.Path, "regbag.converted.idl");
            string regbagHeader = Path.Combine(fixture.Headers, "um", "regbag.h");
            string command = $"& {Quote(Script("ConvertMidlAttributesToSalAnnotations.ps1"))} {Quote(input)} {Quote(converted)}; " +
                ". " + Quote(Script("CommonUtils.ps1")) +
                "; $env:Path += ';' + (Get-VcDirPath -Arch x86 -HostArch x64); ";
            foreach (string mode in new[] { "without-local", "native", "converted" })
            {
                if (mode == "converted")
                    command += "Copy-Item -LiteralPath " + Quote(converted) + " -Destination " + Quote(input) + " -Force; ";
                command += "& " + Quote(Path.Combine(sdk, "c", "bin", "10.0.28000.0", "x86", "midl.exe")) +
                    " " + Quote(input) + " /out " + Quote(fixture.Path) + " /header " + Quote(resultHeader) +
                    " /proxy " + Quote(Path.Combine(fixture.Path, "probe_p.c")) +
                    " /iid " + Quote(Path.Combine(fixture.Path, "probe_i.c")) +
                    " /no_stamp /nologo /no_settings_comment /sal " + (mode == "without-local" ? "" : "/sal_local ") +
                    "/amd64 /target NT100 /Zp8" +
                    " /I " + Quote(Path.Combine(include, "um")) + " /I " + Quote(Path.Combine(include, "shared")) +
                    "; if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }; " +
                    "Copy-Item -LiteralPath " + Quote(resultHeader) + " -Destination " +
                    Quote(Path.Combine(fixture.Path, mode + ".h")) + "; " +
                    "Copy-Item -LiteralPath " + Quote(Path.Combine(fixture.Path, "probe_p.c")) + " -Destination " +
                    Quote(Path.Combine(fixture.Path, mode + ".p.c")) + "; ";
            }
            command += $"& {Quote(Script("ConvertMidlAttributesToSalAnnotations.ps1"))} {Quote(regbagInput)} {Quote(regbagConverted)}; " +
                "& " + Quote(Path.Combine(sdk, "c", "bin", "10.0.28000.0", "x86", "midl.exe")) +
                " " + Quote(regbagConverted) + " /out " + Quote(fixture.Path) + " /header " + Quote(regbagHeader) +
                " /no_stamp /nologo /no_settings_comment /sal /sal_local /amd64 /target NT100 /Zp8" +
                " /I " + Quote(Path.Combine(include, "um")) + " /I " + Quote(Path.Combine(include, "shared")) +
                "; if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }; ";
            var result = fixture.Run(command);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            string transformed = File.ReadAllText(converted);
            StringAssert.Contains(transformed, "[in, out, unique, size_is(capacity), length_is(*written)]" +
                "[annotation(\"_Inout_updates_to_opt_(capacity,*written)\")]");
            StringAssert.Contains(transformed, "[out, retval][annotation(\"_Out_\")] long* result");
            StringAssert.Contains(transformed, "[out, retval, iid_is(iid)][annotation(\"_COM_Outptr_\")] void** result");
            Assert.IsFalse(transformed.Contains("_Out_retval_", StringComparison.Ordinal));
            Assert.IsFalse(transformed.Contains("_COM_Outptr_retval_", StringComparison.Ordinal));
            string nativeHeader = File.ReadAllText(Path.Combine(fixture.Path, "native.h"));
            string changedHeader = File.ReadAllText(resultHeader);
            string withoutLocalHeader = File.ReadAllText(Path.Combine(fixture.Path, "without-local.h"));
            StringAssert.Contains(nativeHeader, "__RPC__inout_ecount_part_opt(capacity, *written)");
            StringAssert.Contains(changedHeader, "_Inout_updates_to_opt_(capacity,*written)");
            Assert.AreEqual(2, Regex.Matches(nativeHeader,
                @"__RPC__inout_ecount_part_opt\(capacity, \*written\)\s+byte \*buffer").Count, "C++ and C-vtable count/optionality.");
            Assert.AreEqual(2, Regex.Matches(changedHeader,
                @"_Inout_updates_to_opt_\(capacity,\*written\)\s+byte \*buffer").Count, "C++ and C-vtable count/optionality.");
            const string localValuePattern = @"virtual\s+(?:/\*[^*]*\*/\s+)?HRESULT STDMETHODCALLTYPE LocalValue\([\s\S]+?=\s*0;";
            Assert.IsFalse(Regex.Match(withoutLocalHeader, localValuePattern)
                .Value.Contains("__RPC__out", StringComparison.Ordinal));
            StringAssert.Contains(Regex.Match(nativeHeader, localValuePattern).Value, "__RPC__out");
            foreach (string header in new[] { nativeHeader, changedHeader })
            {
                Assert.AreEqual(6, Regex.Matches(header, @"\[retval\]\[out\]").Count, "All three retval methods in C++ and C vtables.");
            }
            Assert.AreEqual(2, Regex.Matches(changedHeader, @"_COM_Outptr_\s+void \*\*result").Count,
                "Standard COM output SAL must survive in C++ and C vtables alongside native retval comments.");
            CollectionAssert.AreEqual(File.ReadAllBytes(Path.Combine(fixture.Path, "native.p.c")),
                File.ReadAllBytes(Path.Combine(fixture.Path, "converted.p.c")), "Complete same-path RPC proxy bytes.");
            StringAssert.Contains(File.ReadAllText(regbagConverted), "[in, unique][annotation(\"_In_opt_\")] LPCOLESTR subkey");
            Assert.AreEqual(2, Regex.Matches(File.ReadAllText(regbagHeader), @"_In_opt_\s+LPCOLESTR subkey").Count);

            string source = Path.Combine(fixture.Path, "native.c");
            File.WriteAllText(source, "#include <windows.h>\n#include \"probe.h\"\n#include \"regbag.h\"\n" +
                "#ifdef _Out_retval_\n#error Private retval SAL must not be required\n#endif\n" +
                "#ifdef _COM_Outptr_retval_\n#error Private COM retval SAL must not be required\n#endif\n");
            command = ". " + Quote(Script("CommonUtils.ps1")) + "; ";
            foreach (string arch in new[] { "x86", "x64", "arm64" })
            {
                command += "$vc = Get-VcDirPath -Arch " + Quote(arch) + " -HostArch x64; " +
                    "$compiler = Join-Path $vc 'cl.exe'; $vcInclude = Join-Path $vc '..\\..\\..\\include'; ";
                foreach (string mode in new[] { "native", "converted" })
                    command += "Copy-Item -LiteralPath " + Quote(Path.Combine(fixture.Path, mode + ".h")) +
                        " -Destination " + Quote(resultHeader) + " -Force; foreach ($language in '/TC', '/TP') { " +
                        "& $compiler /nologo /Zs $language " + Quote(source) + " " + Quote("/I" + Path.GetDirectoryName(resultHeader)) +
                        " \"/I$vcInclude\" " + Quote("/I" + Path.Combine(include, "um")) +
                        " " + Quote("/I" + Path.Combine(include, "shared")) +
                        " " + Quote("/I" + Path.Combine(include, "ucrt")) +
                        "; if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }; }; ";
            }
            result = fixture.Run(command);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            string invalid = Path.Combine(fixture.Path, "nonstock.c");
            File.WriteAllText(invalid, "#include <windows.h>\nHRESULT Bad(_Out_retval_ long* result);\n");
            result = fixture.Run(". " + Quote(Script("CommonUtils.ps1")) +
                "; $vc = Get-VcDirPath -Arch x64 -HostArch x64; & (Join-Path $vc 'cl.exe') /nologo /Zs /TC " +
                Quote(invalid) + " \"/I$(Join-Path $vc '..\\..\\..\\include')\" " +
                Quote("/I" + Path.Combine(include, "um")) + " " + Quote("/I" + Path.Combine(include, "shared")) +
                " " + Quote("/I" + Path.Combine(include, "ucrt")) + "; exit $LASTEXITCODE");
            Assert.AreNotEqual(0, result.ExitCode, "The old private SAL spelling must not accidentally resolve in stock SDK headers.");
            StringAssert.Contains(result.Output, "syntax error");

            using var emission = new LastErrorHeaderTests.Fixture();
            const string prefix = "#define STDMETHODCALLTYPE __stdcall\n#define MIDL_INTERFACE(iid) struct __declspec(uuid(iid))\n" +
                "#include <rpcsal.h>\ntypedef long HRESULT;\ntypedef unsigned char byte;\n" +
                "struct GUID { unsigned long a; unsigned short b, c; unsigned char d[8]; };\n" +
                "typedef const GUID& REFIID;\nstruct IUnknown {};\n";
            string value = Regex.Match(changedHeader, @"virtual HRESULT STDMETHODCALLTYPE Value\([\s\S]+?=\s*0;").Value;
            string counted = Regex.Match(changedHeader, @"virtual HRESULT STDMETHODCALLTYPE Counted\([\s\S]+?=\s*0;").Value;
            string comOutput = Regex.Match(changedHeader, @"virtual HRESULT STDMETHODCALLTYPE Object\([\s\S]+?=\s*0;").Value;
            string nativeComOutput = Regex.Match(nativeHeader, @"virtual HRESULT STDMETHODCALLTYPE Object\([\s\S]+?=\s*0;").Value;
            Assert.IsTrue(value.Length > 0);
            Assert.IsTrue(counted.Length > 0);
            Assert.IsTrue(comOutput.Length > 0);
            Assert.IsTrue(nativeComOutput.Length > 0);
            foreach (string target in new[] { "i686-pc-windows-msvc", "x86_64-pc-windows-msvc", "aarch64-pc-windows-msvc" })
            {
                string wrapper = prefix + "MIDL_INTERFACE(\"64abea93-aac7-4f3b-a257-976deba89f04\") IProbe : IUnknown { ";
                string settings = "--include-directory\n" + Path.Combine(include, "shared") + "\n";
                result = emission.Scrape(wrapper + nativeComOutput + " };", target, sal: true, extraSettings: settings);
                Assert.AreEqual(0, result.ExitCode, result.Output);
                byte[] nativeCom = File.ReadAllBytes(emission.Emit(new Dictionary<string, string>
                    { ["IProbe::Object::result"] = "[ComOutPtr]" }));
                result = emission.Scrape(wrapper + comOutput + " };", target, sal: true, extraSettings: settings);
                Assert.AreEqual(0, result.ExitCode, result.Output);
                byte[] convertedCom = File.ReadAllBytes(emission.Emit());
                CollectionAssert.AreEqual(nativeCom, convertedCom,
                    "Native retval/iid_is plus legacy COM versus standard COM SAL with native RetVal: " + target);
                result = emission.Scrape(prefix + "MIDL_INTERFACE(\"64abea93-aac7-4f3b-a257-976deba89f04\") IProbe : IUnknown { " +
                    counted + value + comOutput + " };", target, sal: true,
                    extraSettings: settings);
                Assert.AreEqual(0, result.ExitCode, result.Output);
                string path = emission.Emit();
                byte[] nativeRetval = File.ReadAllBytes(path);
                using (var pe = new PEReader(File.OpenRead(path)))
                {
                    var reader = pe.GetMetadataReader();
                    var method = reader.MethodDefinitions.Select(reader.GetMethodDefinition)
                        .Single(method => reader.GetString(method.Name) == "Value");
                    var parameter = method.GetParameters().Select(reader.GetParameter)
                        .Single(parameter => reader.GetString(parameter.Name) == "result");
                    Assert.AreEqual(ParameterAttributes.Out, parameter.Attributes);
                    ParameterHeaderTests.AssertAttribute(reader, parameter, "RetValAttribute");
                    var retval = reader.GetCustomAttribute(parameter.GetCustomAttributes().Single());
                    CollectionAssert.AreEqual(new byte[] { 1, 0, 0, 0 }, reader.GetBlobBytes(retval.Value));
                    method = reader.MethodDefinitions.Select(reader.GetMethodDefinition)
                        .Single(method => reader.GetString(method.Name) == "Counted");
                    parameter = method.GetParameters().Select(reader.GetParameter)
                        .Single(parameter => reader.GetString(parameter.Name) == "buffer");
                    Assert.AreEqual(ParameterAttributes.In | ParameterAttributes.Out | ParameterAttributes.Optional, parameter.Attributes);
                    method = reader.MethodDefinitions.Select(reader.GetMethodDefinition)
                        .Single(method => reader.GetString(method.Name) == "Object");
                    parameter = method.GetParameters().Select(reader.GetParameter)
                        .Single(parameter => reader.GetString(parameter.Name) == "result");
                    Assert.AreEqual(ParameterAttributes.Out, parameter.Attributes);
                    ParameterHeaderTests.AssertAttribute(reader, parameter, "ComOutPtrAttribute");
                    ParameterHeaderTests.AssertAttribute(reader, parameter, "RetValAttribute");
                    CollectionAssert.AreEqual(new byte[] { 0x0f, 0x0f, 0x01 },
                        reader.GetBlobBytes(method.Signature).TakeLast(3).ToArray());
                }
                byte[] withRetval = File.ReadAllBytes(emission.Emit(new Dictionary<string, string>
                    { ["IProbe::Value::result"] = "[RetVal]" }));
                CollectionAssert.AreEqual(nativeRetval, withRetval,
                    "Matching legacy RetVal must be redundant with the authoritative native marker.");
            }
        }

        [TestMethod]
        public void DxgiRetval_NativeMarkerSurvivesProductionMidl()
        {
            using var fixture = new Fixture();
            string sdk = LastErrorHeaderTests.SdkPackagePath();
            string include = Path.Combine(sdk, "c", "include", "10.0.28000.0");
            string original = File.ReadAllText(Path.Combine(include, "shared", "dxgi.idl"));
            string annotated = original.Replace("[out, annotation(\"_Out_\")] DXGI_ADAPTER_DESC *pDesc",
                "[out, retval] DXGI_ADAPTER_DESC *pDesc", StringComparison.Ordinal);
            Assert.AreNotEqual(original, annotated);
            string input = fixture.Header("dxgi.idl", Encoding.UTF8.GetBytes(annotated), "shared");
            string converted = Path.Combine(fixture.Path, "converted");
            Directory.CreateDirectory(converted);
            var pending = new Queue<string>(new[] { "dxgi.idl" });
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string command = "";
            while (pending.Count > 0)
            {
                string name = pending.Dequeue();
                if (!seen.Add(name)) continue;
                string source = name == "dxgi.idl" ? input : new[] { "um", "shared", "winrt" }
                    .Select(area => Path.Combine(include, area, name)).Single(File.Exists);
                foreach (Match import in Regex.Matches(File.ReadAllText(source),
                    @"(?im)^\s*(?:import\s+|#include\s*)[""<]([^"">]+\.idl)["">]"))
                    pending.Enqueue(import.Groups[1].Value);
                command += $"& {Quote(Script("ConvertMidlAttributesToSalAnnotations.ps1"))} {Quote(source)} " +
                    $"{Quote(Path.Combine(converted, name))}; ";
            }
            string header = Path.Combine(fixture.Headers, "shared", "dxgi.h");
            command += ". " + Quote(Script("CommonUtils.ps1")) +
                "; $env:Path += ';' + (Get-VcDirPath -Arch x86 -HostArch x86); & " +
                Quote(Path.Combine(sdk, "c", "bin", "10.0.28000.0", "x86", "midl.exe")) +
                " " + Quote(Path.Combine(converted, "dxgi.idl")) + " /out " + Quote(converted) + " /header " + Quote(header) +
                " /no_warn /DUNICODE /D_UNICODE /DWINVER=0x0A00 /D_APISET_MINWIN_VERSION=0x010F /DNTDDI_VERSION=0x0A00000C" +
                " /DBUILD_UMS_ENABLED=0 /DBUILD_WOW64_ENABLED=0 /DBUILD_ARM64X_ENABLED=0 /DEXECUTABLE_WRITES_SUPPORT=0" +
                " /D_USE_DECLSPECS_FOR_SAL=1 /D_CONTROL_FLOW_GUARD_SVCTAB=1 /DMIDL_PASS=1 /D_AMD64_ /D_WIN64 /D_WCHAR_T_DEFINED" +
                " /no_stamp /nologo /no_settings_comment /lcid 1033 /sal /sal_local /amd64 /target NT100 /Zp8" +
                " /I " + Quote(converted) + " /I " + Quote(Path.Combine(include, "um")) +
                " /I " + Quote(Path.Combine(include, "shared")) + " /I " + Quote(Path.Combine(include, "winrt")) +
                " /I " + Quote(Path.Combine(Root(), "scripts", "inc")) + "; exit $LASTEXITCODE";
            var result = fixture.Run(command);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            Assert.AreEqual(3, Regex.Matches(File.ReadAllText(header),
                @"/\* \[annotation\]\[retval\]\[out\] \*/\s+_Out_\s+DXGI_ADAPTER_DESC \*pDesc").Count);
            Assert.IsFalse(File.ReadAllText(header).Contains("_Win32_Retval_", StringComparison.Ordinal));
        }

        [TestMethod]
        public void VartypeSdkField_PreMidlCarrierKeepsNativeUInt16DistinctFromVarenum()
        {
            using var fixture = new Fixture();
            string sdk = LastErrorHeaderTests.SdkPackagePath();
            string include = Path.Combine(sdk, "c", "include", "10.0.28000.0");
            string original = File.ReadAllText(Path.Combine(include, "um", "oaidl.Idl"));
            string input = fixture.Header("oaidl.Idl", Encoding.UTF8.GetBytes(original));
            string header = Path.Combine(fixture.Headers, "um", "oaidl.h");
            File.Copy(Path.Combine(MidlHeaderTests.SharedHeaders(), "win32metadata_annotations.h"),
                Path.Combine(fixture.Headers, "win32metadata_annotations.h"));
            const string carrier = "_WIN32META_ANNOTATE_FIELD_(TYPEDESC::vt, _Win32_AssociatedEnum_(VARENUM));";
            string command = ". " + Quote(Script("CommonUtils.ps1")) +
                "; $env:Path += ';' + (Get-VcDirPath -Arch x86 -HostArch x64); ";
            foreach (string mode in new[] { "native", "associated" })
            {
                string source = Path.Combine(fixture.Path, mode + ".idl");
                File.WriteAllText(source, "#include <win32metadata_annotations.h>\n" + original +
                    (mode == "associated" ? "\n_Win32_AnnotateField_(TYPEDESC::vt, _Win32_AssociatedEnum_(VARENUM))\n" : ""));
                command += "Copy-Item -LiteralPath " + Quote(source) + " -Destination " + Quote(input) + " -Force; & " +
                    Quote(Path.Combine(sdk, "c", "bin", "10.0.28000.0", "x86", "midl.exe")) +
                    " " + Quote(input) + " /out " + Quote(fixture.Path) + " /header " + Quote(header) +
                    " /no_stamp /nologo /no_settings_comment /DMIDL_PASS=1 /sal /sal_local /amd64 /target NT100 /Zp8" +
                    " /I " + Quote(fixture.Headers) + " /I " + Quote(Path.Combine(include, "um")) +
                    " /I " + Quote(Path.Combine(include, "shared")) +
                    "; if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }; Copy-Item -LiteralPath " + Quote(header) +
                    " -Destination " + Quote(Path.Combine(fixture.Path, mode + ".h")) + "; ";
            }
            var result = fixture.Run(command);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            string before = File.ReadAllText(Path.Combine(fixture.Path, "native.h"));
            string after = File.ReadAllText(header);
            const string pattern = @"typedef struct tagTYPEDESC\s*\{[\s\S]+?\}\s*TYPEDESC;";
            Match record = Regex.Match(before, pattern);
            Assert.IsTrue(record.Success);
            Assert.AreEqual(record.Value, Regex.Match(after, pattern).Value, "Every native union/field declaration byte.");
            StringAssert.Contains(after, carrier);
            string wtypes = File.ReadAllText(Path.Combine(include, "shared", "wtypes.h"));
            string sourcePrefix = EnumNativeSdkTests.VartypeDeclarations(before, wtypes);
            Assert.IsTrue(sourcePrefix.Contains("VT_EMPTY", StringComparison.Ordinal));
            var legacy = new Dictionary<string, string> { ["TYPEDESC::vt"] = "[AssociatedEnum(\"VARENUM\")]" };
            foreach (string target in new[] { "i686-pc-windows-msvc", "x86_64-pc-windows-msvc", "aarch64-pc-windows-msvc" })
            {
                using var emission = new LastErrorHeaderTests.Fixture();
                result = emission.Scrape(sourcePrefix, target, sal: true);
                Assert.AreEqual(0, result.ExitCode, result.Output);
                string output = emission.Emit();
                using (var pe = new PEReader(File.OpenRead(output)))
                {
                    var reader = pe.GetMetadataReader();
                    var field = NativeTypedefHeaderTests.Type(reader, "TYPEDESC").GetFields()
                        .Select(reader.GetFieldDefinition).Single(field => reader.GetString(field.Name) == "vt");
                    Assert.AreEqual(0, EnumAssociationHeaderTests.StringAttributes(reader,
                        field.GetCustomAttributes(), "AssociatedEnumAttribute").Length);
                }
                byte[] expected = File.ReadAllBytes(emission.Emit(legacy));
                result = emission.Scrape(sourcePrefix + carrier, target, sal: true);
                Assert.AreEqual(0, result.ExitCode, result.Output);
                output = emission.Emit();
                CollectionAssert.AreEqual(expected, File.ReadAllBytes(output), "Native field width plus association, not enum substitution.");
                using (var pe = new PEReader(File.OpenRead(output)))
                {
                    var reader = pe.GetMetadataReader();
                    var field = NativeTypedefHeaderTests.Type(reader, "TYPEDESC").GetFields()
                        .Select(reader.GetFieldDefinition).Single(field => reader.GetString(field.Name) == "vt");
                    EnumAssociationHeaderTests.AssertSignature(reader, field.Signature, 0, SignatureTypeCode.UInt16);
                    CollectionAssert.AreEqual(new[] { "VARENUM" }, EnumAssociationHeaderTests.StringAttributes(reader,
                        field.GetCustomAttributes(), "AssociatedEnumAttribute"));
                    var storage = NativeTypedefHeaderTests.Type(reader, "VARENUM").GetFields()
                        .Select(reader.GetFieldDefinition).Single(field => reader.GetString(field.Name) == "value__");
                    EnumAssociationHeaderTests.AssertSignature(reader, storage.Signature, 0, SignatureTypeCode.Int32);
                }
                CollectionAssert.AreEqual(expected, File.ReadAllBytes(emission.Emit(legacy)));
            }
        }

        [TestMethod]
        public void NamedMidlCarriers_PreserveNativeRpcSalAndAbiAndReachExactFinalTargets()
        {
            using var fixture = new Fixture();
            string sdk = LastErrorHeaderTests.SdkPackagePath();
            string include = Path.Combine(sdk, "c", "include", "10.0.28000.0");
            string helpers = fixture.Headers;
            File.Copy(Path.Combine(MidlHeaderTests.SharedHeaders(), "win32metadata_annotations.h"),
                Path.Combine(helpers, "win32metadata_annotations.h"));
            const string idl = @"
                #include <win32metadata_annotations.h>
                import ""unknwn.idl"";
                cpp_quote(""#include <win32metadata_annotations.h>"")
                typedef enum PROBE_OPTION { First = 1 } PROBE_OPTION;
                typedef struct PROBE_RECORD { unsigned short field; unsigned short neighbor; } PROBE_RECORD;
                [object, uuid(64abea93-aac7-4f3b-a257-976deba89f04), pointer_default(unique)]
                interface IProbe : IUnknown {
                    HRESULT Counted([in, out, unique, size_is(capacity), length_is(*written)] byte* buffer,
                        [in] unsigned long capacity, [in, out] unsigned long* written);
                    HRESULT Value([out, retval] long* result);
                    HRESULT Object([in] REFIID iid, [out, retval, iid_is(iid)] void** result);
                    [local] HRESULT LocalValue([out, retval] long* result);
                    HRESULT ArrayValue([in] unsigned long capacity, [out] unsigned long* written,
                        [out, retval, size_is(capacity), length_is(*written)] byte* result);
                };
                ";
            const string carriers = @"

                _Win32_AnnotateMethod_(IProbe::LocalValue, _Win32_PreserveResult_)
                _Win32_AnnotateParameter_(IProbe::Counted, buffer, _Win32_Retained_)
                _Win32_AnnotateParameter_(IProbe::Counted, buffer, _Win32_ContainsInteriorPointers_)
                _Win32_AnnotateField_(PROBE_RECORD::field, _Win32_AssociatedEnum_(PROBE_OPTION))
                ";
            string input = fixture.Header("probe.idl", Encoding.UTF8.GetBytes(idl));
            string header = Path.Combine(fixture.Headers, "um", "probe.h");
            string command = ". " + Quote(Script("CommonUtils.ps1")) +
                "; $env:Path += ';' + (Get-VcDirPath -Arch x86 -HostArch x64); ";
            foreach (string mode in new[] { "baseline", "carriers" })
            {
                string source = Path.Combine(fixture.Path, mode + ".idl");
                File.WriteAllText(source, idl + (mode == "carriers" ? carriers : ""));
                command += "Copy-Item -LiteralPath " + Quote(source) + " -Destination " + Quote(input) + " -Force; " +
                    "& " + Quote(Path.Combine(sdk, "c", "bin", "10.0.28000.0", "x86", "midl.exe")) +
                    " " + Quote(input) + " /out " + Quote(fixture.Path) + " /header " + Quote(header) +
                    " /proxy " + Quote(Path.Combine(fixture.Path, "probe_p.c")) +
                    " /iid " + Quote(Path.Combine(fixture.Path, "probe_i.c")) +
                    " /no_stamp /nologo /no_settings_comment /DMIDL_PASS=1 /sal /sal_local /amd64 /target NT100 /Zp8" +
                    " /I " + Quote(helpers) + " /I " + Quote(Path.Combine(include, "um")) +
                    " /I " + Quote(Path.Combine(include, "shared")) +
                    "; if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }; " +
                    "Copy-Item -LiteralPath " + Quote(header) + " -Destination " + Quote(Path.Combine(fixture.Path, mode + ".h")) + "; " +
                    "Copy-Item -LiteralPath " + Quote(Path.Combine(fixture.Path, "probe_p.c")) +
                    " -Destination " + Quote(Path.Combine(fixture.Path, mode + ".p.c")) + "; ";
            }
            var result = fixture.Run(command);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            string baseline = File.ReadAllText(Path.Combine(fixture.Path, "baseline.h"));
            string changed = File.ReadAllText(header);
            string methodPattern = @"MIDL_INTERFACE\(""[^""]+""\)\s+IProbe\s*:\s*public IUnknown\s*\{[\s\S]+?\n\s*\};";
            string vtablePattern = @"typedef struct IProbeVtbl\s*\{[\s\S]+?\}\s*IProbeVtbl;";
            foreach (string pattern in new[] { methodPattern, vtablePattern,
                @"typedef\s+enum PROBE_OPTION[\s\S]+?PROBE_OPTION;", @"typedef struct PROBE_RECORD[\s\S]+?PROBE_RECORD;" })
            {
                Assert.IsTrue(Regex.IsMatch(baseline, pattern), pattern);
                Assert.AreEqual(Regex.Match(baseline, pattern).Value, Regex.Match(changed, pattern).Value,
                    "Carriers must preserve every generated native declaration byte, including local SAL and both count expressions.");
            }
            StringAssert.Contains(changed, "__RPC__inout_ecount_part_opt(capacity, *written)");
            StringAssert.Contains(changed, "__RPC__out_ecount_part(capacity, *written)");
            StringAssert.Contains(changed, "_WIN32META_ANNOTATE_METHOD_(IProbe::LocalValue");
            StringAssert.Contains(changed, "_WIN32META_ANNOTATE_PARAMETER_(IProbe::Counted");
            StringAssert.Contains(changed, "_WIN32META_ANNOTATE_FIELD_(PROBE_RECORD::field");
            string Tokens(string path) => Regex.Replace(Regex.Replace(File.ReadAllText(path),
                @"/\*[\s\S]*?\*/|//[^\r\n]*", ""), @"\s+", "");
            Assert.AreEqual(Tokens(Path.Combine(fixture.Path, "baseline.p.c")),
                Tokens(Path.Combine(fixture.Path, "carriers.p.c")), "Complete noncomment RPC proxy tokens; not runtime RPC proof.");

            string native = Path.Combine(fixture.Path, "native.c");
            string obj = Path.Combine(fixture.Path, "native.obj");
            File.WriteAllText(native, @"
                #include <windows.h>
                #include ""probe.h""
                typedef char RecordLayout[(sizeof(PROBE_RECORD) == 4) ? 1 : -1];
                #if !defined(__cplusplus) || defined(CINTERFACE)
                typedef char SlotLayout[(sizeof(IProbeVtbl) == 8 * sizeof(void*)) ? 1 : -1];
                #endif
                #if defined(__cplusplus) && !defined(CINTERFACE)
                HRESULT NativeCall(IProbe* self, long* result) { return self->Value(result); }
                #else
                HRESULT NativeCall(IProbe* self, long* result) { return self->lpVtbl->Value(self, result); }
                #endif
                ");
            foreach (string arch in new[] { "x86", "x64", "arm64" })
            {
                command = ". " + Quote(Script("CommonUtils.ps1")) + "; " +
                    "$vc = Get-VcDirPath -Arch " + Quote(arch) + " -HostArch x64; ";
                foreach (string language in new[] { "TC", "TP", "CINTERFACE" })
                    foreach (string mode in new[] { "baseline", "carriers", "metadata" })
                        command += "Copy-Item -LiteralPath " +
                            Quote(Path.Combine(fixture.Path, (mode == "baseline" ? "baseline" : "carriers") + ".h")) +
                            " -Destination " + Quote(header) + " -Force; & (Join-Path $vc 'cl.exe') /nologo /c " +
                            (language == "CINTERFACE" ? "/TP /DCINTERFACE" : "/" + language) + " " + Quote(native) + " " + Quote("/Fo" + obj) +
                            " " + Quote("/I" + Path.GetDirectoryName(header)) + " " + Quote("/I" + helpers) +
                            " \"/I$(Join-Path $vc '..\\..\\..\\include')\" " +
                            string.Join(" ", new[] { "um", "shared", "ucrt" }.Select(area => Quote("/I" + Path.Combine(include, area)))) +
                            (mode == "metadata" ? " /DWIN32METADATA" : "") +
                            "; if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }; Copy-Item -LiteralPath " + Quote(obj) +
                            " -Destination " + Quote(Path.Combine(fixture.Path, arch + language + mode + ".obj")) + "; ";
                result = fixture.Run(command);
                Assert.AreEqual(0, result.ExitCode, result.Output);
            }
            foreach (string arch in new[] { "x86", "x64", "arm64" })
                foreach (string language in new[] { "TC", "TP", "CINTERFACE" })
                {
                    var objects = new[] { "baseline", "carriers", "metadata" }.Select(mode =>
                        File.ReadAllBytes(Path.Combine(fixture.Path, arch + language + mode + ".obj"))).ToArray();
                    foreach (byte[] bytes in objects)
                    {
                        Assert.AreEqual(arch == "x86" ? 0x14c : arch == "x64" ? 0x8664 : 0xaa64, BitConverter.ToUInt16(bytes, 0));
                        Array.Clear(bytes, 4, 4);
                    }
                    CollectionAssert.AreEqual(objects[0], objects[1]);
                    CollectionAssert.AreEqual(objects[1], objects[2]);
                }

            const string prefix = @"
                #define STDMETHODCALLTYPE __stdcall
                #define MIDL_INTERFACE(iid) struct __declspec(uuid(iid))
                #define DECLSPEC_XFGVIRT(iface, method)
                #define BEGIN_INTERFACE
                #define END_INTERFACE
                #include <rpcsal.h>
                typedef long HRESULT;
                typedef unsigned long ULONG;
                typedef unsigned char byte;
                typedef struct GUID { unsigned long a; unsigned short b, c; unsigned char d[8]; } GUID;
                #ifdef __cplusplus
                typedef const GUID& REFIID;
                struct IUnknown {};
                #else
                typedef const GUID* REFIID;
                #endif
                #if !defined(__cplusplus) || defined(CINTERFACE)
                typedef struct IProbe { void* lpVtbl; } IProbe;
                #endif
                ";
            foreach (string target in new[] { "i686-pc-windows-msvc", "x86_64-pc-windows-msvc", "aarch64-pc-windows-msvc" })
                foreach (string mode in new[] { "c++", "c", "cinterface" })
                {
                    using var emission = new LastErrorHeaderTests.Fixture();
                    string language = mode == "c" ? "c" : "c++";
                    bool methodsOnly = mode == "c++";
                    string declarations = Regex.Match(changed, @"typedef\s+enum PROBE_OPTION[\s\S]+?PROBE_OPTION;").Value + "\n" +
                        Regex.Match(changed, @"typedef struct PROBE_RECORD[\s\S]+?PROBE_RECORD;").Value + "\n" +
                        Regex.Match(changed, methodsOnly ? methodPattern : vtablePattern).Value + "\n" +
                        string.Join("\n", changed.Split('\n').Where(line => line.StartsWith("_WIN32META_ANNOTATE_", StringComparison.Ordinal)));
                    result = emission.Scrape(prefix + "\n" + declarations, target, sal: true, language: language,
                        extraSettings: "--include-directory\n" + Path.Combine(include, "shared") + "\n" +
                            (mode == "cinterface" ? "--additional\n-DCINTERFACE\n" : ""));
                    Assert.AreEqual(0, result.ExitCode, result.Output);
                    string output = emission.Emit();
                    using var pe = new PEReader(File.OpenRead(output));
                    var reader = pe.GetMetadataReader();
                    var methods = reader.MethodDefinitions.Select(reader.GetMethodDefinition).ToArray();
                    Assert.AreEqual(4, methods.SelectMany(m => m.GetParameters()).Select(reader.GetParameter)
                        .Count(p => p.GetCustomAttributes().Select(reader.GetCustomAttribute)
                            .Any(a => ParameterHeaderTests.AttributeName(reader, a) == "RetValAttribute")));
                    var array = methodsOnly ? methods.Single(m => reader.GetString(m.Name) == "ArrayValue") :
                        NativeTypedefHeaderTests.Type(reader, "IProbeVtbl_ArrayValue").GetMethods().Select(reader.GetMethodDefinition)
                            .Single(m => reader.GetString(m.Name) == "Invoke");
                    var parameter = array.GetParameters().Select(reader.GetParameter).Single(p => reader.GetString(p.Name) == "result");
                    ParameterHeaderTests.AssertAttribute(reader, parameter, "RetValAttribute");
                    MidlHeaderTests.AssertCount(reader, parameter, "NativeArrayInfoAttribute", "CountParamIndex",
                        methodsOnly ? 0 : 1, shortValue: true);
                    Assert.AreEqual(ParameterAttributes.Out, parameter.Attributes);
                    var field = NativeTypedefHeaderTests.Type(reader, "PROBE_RECORD").GetFields().Select(reader.GetFieldDefinition).First();
                    if (language == "c++")
                        Assert.AreEqual("AssociatedEnumAttribute", ParameterHeaderTests.AttributeName(reader,
                            reader.GetCustomAttribute(field.GetCustomAttributes().Single())));
                    else
                        Assert.AreEqual(0, field.GetCustomAttributes().Count, "C has no C++ qualified-member carrier transport.");
                    if (methodsOnly)
                    {
                        var local = methods.Single(m => reader.GetString(m.Name) == "LocalValue");
                        Assert.IsTrue(local.ImplAttributes.HasFlag(MethodImplAttributes.PreserveSig));
                        var counted = methods.Single(m => reader.GetString(m.Name) == "Counted");
                        parameter = counted.GetParameters().Select(reader.GetParameter).Single(p => reader.GetString(p.Name) == "buffer");
                        ParameterHeaderTests.AssertAttribute(reader, parameter, "RetainedAttribute");
                        ParameterHeaderTests.AssertAttribute(reader, parameter, "ContainsInteriorPointersAttribute");
                        MidlHeaderTests.AssertCount(reader, parameter, "NativeArrayInfoAttribute", "CountParamIndex", 1, shortValue: true);
                    }
                    else
                    {
                        var objectCallback = NativeTypedefHeaderTests.Type(reader, "IProbeVtbl_Object").GetMethods()
                            .Select(reader.GetMethodDefinition).Single(m => reader.GetString(m.Name) == "Invoke");
                        var iid = objectCallback.GetParameters().Select(reader.GetParameter).Single(p => reader.GetString(p.Name) == "iid");
                        ParameterHeaderTests.AssertAttribute(reader, iid, "ConstAttribute");
                        Assert.AreEqual(ParameterAttributes.In, iid.Attributes);
                    }
                    Assert.IsFalse(reader.TypeDefinitions.Select(reader.GetTypeDefinition)
                        .Any(t => reader.GetString(t.Name).Contains("_WIN32META_", StringComparison.Ordinal)));
                }
        }

        [TestMethod]
        public void EmptySelection_DoesNotRequireOrModifyInputs()
        {
            using var fixture = new Fixture();
            var result = fixture.Run($"& {Quote(Script("ApplySDKPatches.ps1"))} -Phase pre-midl -HeaderRoot missing -SdkVersion other");
            Assert.AreEqual(0, result.ExitCode, result.Output);
        }

        [DataTestMethod]
        [DataRow("\n", false, false)]
        [DataRow("\r\n", false, false)]
        [DataRow("\r\n", true, false)]
        [DataRow("\r\n", false, true)]
        public void SelectedPhase_PreservesBytesAndRejectsDoubleApplication(string newline, bool bom, bool legacy)
        {
            using var fixture = new Fixture();
            byte[] prefix = bom ? Encoding.UTF8.GetPreamble() : legacy ? new byte[] { 0x81, 0xE9 } : Array.Empty<byte>();
            byte[] before = prefix.Concat(Encoding.ASCII.GetBytes("prefix" + newline + "before" + newline + "suffix" + newline)).ToArray();
            string target = fixture.Header("proof.h", before);
            fixture.Patch("post-midl/proof.h.patch", "um/proof.h");
            fixture.Apply("pre-midl", "post-midl/proof.h.patch", success: true);
            CollectionAssert.AreEqual(before, File.ReadAllBytes(target));
            fixture.Apply("post-midl", "post-midl/proof.h.patch", success: true);
            byte[] expected = prefix.Concat(Encoding.ASCII.GetBytes("prefix" + newline + "after" + newline + "suffix" + newline)).ToArray();
            CollectionAssert.AreEqual(expected, File.ReadAllBytes(target));
            fixture.Apply("post-midl", "post-midl/proof.h.patch", success: false);
            CollectionAssert.AreEqual(expected, File.ReadAllBytes(target));
        }

        [DataTestMethod]
        [DataRow("version")]
        [DataRow("phase")]
        [DataRow("traversal")]
        [DataRow("outside")]
        [DataRow("owner")]
        [DataRow("missing")]
        [DataRow("extra-file")]
        [DataRow("rename")]
        [DataRow("duplicate")]
        [DataRow("mixed-newlines")]
        [DataRow("utf16")]
        [DataRow("post-idl")]
        [DataRow("malformed")]
        public void InvalidSelectionOrTarget_FailsWithoutWriting(string failure)
        {
            using var fixture = new Fixture();
            string target = fixture.Header("proof.h", Encoding.ASCII.GetBytes("prefix\nbefore\nsuffix\n"));
            string selection = "post-midl/proof.h.patch";
            string path = fixture.Patch(selection, "um/proof.h");
            string version = Version;
            switch (failure)
            {
                case "version": version = "10.0.26100.7705"; break;
                case "phase": selection = "unknown/proof.h.patch"; break;
                case "traversal": File.WriteAllText(path, File.ReadAllText(path).Replace("um/proof.h", "um/../proof.h")); break;
                case "outside": File.WriteAllText(path, File.ReadAllText(path).Replace("generation/WinSDK/RecompiledIdlHeaders/", "")); break;
                case "owner": File.WriteAllText(path, File.ReadAllText(path).Replace("um/proof.h", "um/other.h")); break;
                case "missing": File.Delete(target); break;
                case "extra-file": File.AppendAllText(path, File.ReadAllText(path).Substring(File.ReadAllText(path).IndexOf("diff --git", StringComparison.Ordinal))); break;
                case "rename": File.WriteAllText(path, File.ReadAllText(path).Replace("@@ ", "new file mode 100644\n@@ ")); break;
                case "duplicate": selection += "','post-midl/proof.h.patch"; break;
                case "mixed-newlines": File.WriteAllText(target, "prefix\r\nbefore\nsuffix\r\n"); break;
                case "utf16": File.WriteAllText(target, "prefix\nbefore\nsuffix\n", Encoding.Unicode); break;
                case "post-idl": selection = "post-midl/proof.idl.patch"; fixture.Patch(selection, "um/proof.idl"); break;
                case "malformed": File.AppendAllText(path, "@@ invalid hunk\n"); break;
                default: Assert.Fail(failure); break;
            }
            byte[]? before = File.Exists(target) ? File.ReadAllBytes(target) : null;
            fixture.Apply("post-midl", selection, success: false, version);
            if (before != null) CollectionAssert.AreEqual(before, File.ReadAllBytes(target));
            else Assert.IsFalse(File.Exists(target));
        }

        [TestMethod]
        public void FailedHunk_DoesNotPartiallyApplyPhase()
        {
            using var fixture = new Fixture();
            string first = fixture.Header("first.h", Encoding.ASCII.GetBytes("prefix\nbefore\nsuffix\n"));
            string second = fixture.Header("second.h", Encoding.ASCII.GetBytes("prefix\nstale\nsuffix\n"));
            fixture.Patch("post-midl/first.h.patch", "um/first.h");
            fixture.Patch("post-midl/second.h.patch", "um/second.h");
            fixture.Apply("post-midl", "post-midl/first.h.patch','post-midl/second.h.patch", success: false);
            Assert.AreEqual("prefix\nbefore\nsuffix\n", File.ReadAllText(first));
            Assert.AreEqual("prefix\nstale\nsuffix\n", File.ReadAllText(second));
        }

        [DataTestMethod]
        [DataRow("pre-midl")]
        [DataRow("post-midl")]
        public void RegeneratedHeaders_AreRejectedUsingCompleteInputsBeforeAnyWrites(string phase)
        {
            using var fixture = new Fixture();
            string source = Path.Combine(fixture.Path, "sdk");
            Directory.CreateDirectory(Path.Combine(source, "um"));
            foreach (string owner in new[] { "parent", "child" })
            {
                File.WriteAllText(Path.Combine(source, "um", owner + ".idl"),
                    owner == "parent" ? "import \"child.idl\";\n" : "typedef int Child;\n");
                File.WriteAllText(Path.Combine(source, "um", owner + ".h"), "/* File created by MIDL compiler */\n");
            }
            string first = fixture.Header("direct.h", Encoding.ASCII.GetBytes("prefix\nbefore\nsuffix\n"));
            string generated = fixture.Header("child.h", File.ReadAllBytes(Path.Combine(source, "um", "child.h")));
            fixture.Patch(phase + "/direct.h.patch", "um/direct.h");
            fixture.Patch(phase + "/child.h.patch", "um/child.h");
            var result = fixture.Run($"& {Quote(Script("ApplySDKPatches.ps1"))} -Phase {Quote(phase)} " +
                $"-HeaderRoot {Quote(fixture.Headers)} -MidlInputRoot {Quote(source)} -SdkVersion {Quote(Version)} " +
                $"-PatchRoot {Quote(fixture.Patches)} -SelectedPatches @('{phase}/direct.h.patch','{phase}/child.h.patch')");
            Assert.AreNotEqual(0, result.ExitCode, result.Output);
            StringAssert.Contains(result.Output, "authoritative IDL um/child.idl");
            Assert.AreEqual("prefix\nbefore\nsuffix\n", File.ReadAllText(first));
            Assert.AreEqual("/* File created by MIDL compiler */\n", File.ReadAllText(generated));
        }

        [DataTestMethod]
        [DataRow("winsync", false, true)]
        [DataRow("filterpipeline", false, true)]
        [DataRow("wincrypt", true, true)]
        [DataRow("direct", true, false)]
        public void DirectHeaders_RemainAllowedDespiteHistoricalBannerOrExcludedIdl(string owner, bool idl, bool banner)
        {
            using var fixture = new Fixture();
            string before = (banner ? "/* File created by MIDL compiler */" : "prefix") + "\nbefore\nsuffix\n";
            string target = fixture.Header(owner + ".h", Encoding.ASCII.GetBytes(before));
            if (idl) fixture.Header(owner + ".idl", Encoding.ASCII.GetBytes("typedef int Direct;\n"));
            fixture.Patch("post-midl/" + owner + ".h.patch", "um/" + owner + ".h");
            fixture.Apply("post-midl", "post-midl/" + owner + ".h.patch", success: true);
            Assert.AreEqual(before.Replace("\nbefore\n", "\nafter\n"), File.ReadAllText(target));
        }

        [TestMethod]
        public void CapturedOutputMap_RejectsRenamedHeadersWithoutGuessingOwnerBasename()
        {
            using var fixture = new Fixture();
            string target = fixture.Header("renamed.h", Encoding.ASCII.GetBytes("prefix\nbefore\nsuffix\n"));
            fixture.Patch("post-midl/renamed.h.patch", "um/renamed.h");
            var result = fixture.Run($"& {Quote(Script("ApplySDKPatches.ps1"))} -Phase post-midl " +
                $"-HeaderRoot {Quote(fixture.Headers)} -SdkVersion {Quote(Version)} -PatchRoot {Quote(fixture.Patches)} " +
                "-SelectedPatches @('post-midl/renamed.h.patch') " +
                "-MidlOutputs @(@{ Idl='shared/authoritative.idl'; Header='UM/RENAMED.H' })");
            Assert.AreNotEqual(0, result.ExitCode, result.Output);
            StringAssert.Contains(result.Output, "shared/authoritative.idl");
            Assert.AreEqual("prefix\nbefore\nsuffix\n", File.ReadAllText(target));
        }

        [TestMethod]
        public void SelectedSdk_ClassificationDistinguishesActualOutputsFromHistoricalBanners()
        {
            using var fixture = new Fixture();
            var result = fixture.Run(
                ". " + Quote(Script("CommonUtils.ps1")) + "; " +
                "$sdk = Get-NugetPropsProperty -name PkgMicrosoft_Windows_SDK_CPP -projectName ClangSharpSourceToWinmdTests.csproj; " +
                "$include = Join-Path $sdk 'c\\include\\10.0.28000.0'; " +
                "if (!(Test-Path -LiteralPath $include)) { throw \"Required SDK inputs missing: $include\" }; " +
                "$outputs = @(& " + Quote(Script("Get-SDKMidlOutputs.ps1")) + " -HeaderRoot $include); " +
                "foreach ($owner in 'um/objidl', 'um/objidlbase', 'shared/dxgi') { " +
                "if (@($outputs | Where-Object { $_.Idl -ieq \"$owner.idl\" -and $_.Header -ieq \"$owner.h\" }).Count -ne 1) { throw \"Missing actual output: $owner\" } }; " +
                "foreach ($owner in 'winsync', 'filterpipeline', 'sapi51', 'sapi53', 'imapi', 'IE12Plugin', 'Ole2', 'OleCtl', 'coml2api', 'wincrypt', " +
                "'winhttp', 'combaseapi', 'objbase', 'fileapi') { " +
                "if (!(Test-Path -LiteralPath (Join-Path $include \"um\\$owner.h\"))) { throw \"Expected direct header missing: $owner\" }; " +
                "if ($outputs.Header -icontains \"um/$owner.h\") { throw \"Incorrectly classified direct header: $owner\" } }");
            Assert.AreEqual(0, result.ExitCode, result.Output);
        }

        [TestMethod]
        public void IncludedIdlFact_SurvivesActualMidlInMultipleQueuedOwners()
        {
            using var fixture = new Fixture();
            fixture.Header("child.idl", Encoding.ASCII.GetBytes("cpp_quote(\"// prefix\")\ncpp_quote(\"// before\")\ncpp_quote(\"// suffix\")\n"));
            fixture.Header("imported.idl", Encoding.ASCII.GetBytes("typedef int Imported;\n"));
            foreach (string owner in new[] { "parent", "second" })
            {
                fixture.Header(owner + ".idl", Encoding.ASCII.GetBytes(
                    "import \"imported.idl\";\n#include \"child.idl\"\n" +
                    "[uuid(431fcd36-4281-4fa2-b194-895046acde58)]\ninterface " + owner + " { void Method([in] Imported value); }\n"));
                fixture.Header(owner + ".h", Encoding.ASCII.GetBytes("/* File created by MIDL compiler */\n"));
            }
            string patch = fixture.Patch("pre-midl/child.idl.patch", "um/child.idl");
            File.WriteAllText(patch, File.ReadAllText(patch)
                .Replace("-before\n+after\n suffix\n", "-cpp_quote(\"// before\")\n+cpp_quote(\"// after\")\n cpp_quote(\"// suffix\")\n"));
            fixture.Apply("pre-midl", "pre-midl/child.idl.patch", success: true);
            string converted = Path.Combine(fixture.Path, "converted");
            Directory.CreateDirectory(converted);
            var result = fixture.Run(
                ". " + Quote(Script("CommonUtils.ps1")) + "; " +
                "$sdk = Get-NugetPropsProperty -name PkgMicrosoft_Windows_SDK_CPP -projectName ClangSharpSourceToWinmdTests.csproj; " +
                "$midl = Join-Path $sdk 'c\\bin\\10.0.28000.0\\x86\\midl.exe'; " +
                "if (!(Test-Path -LiteralPath $midl)) { throw \"Required SDK MIDL missing: $midl\" }; " +
                "$env:Path += ';' + (Get-VcDirPath -Arch x86 -HostArch x86); " +
                "$inputs = @(& " + Quote(Script("Get-SDKMidlOutputs.ps1")) + " -HeaderRoot " + Quote(fixture.Headers) + " -IncludeUnqueued); " +
                "foreach ($input in $inputs) { & " + Quote(Script("ConvertMidlAttributesToSalAnnotations.ps1")) +
                " (Join-Path " + Quote(fixture.Headers) + " $input.Idl) (Join-Path " + Quote(converted) + " ([IO.Path]::GetFileName($input.Idl))) }; " +
                "$outputs = @($inputs | Where-Object { $_.Header }); if ($outputs.Count -ne 2) { throw 'Incorrect owner queue' }; " +
                "foreach ($output in $outputs) { & $midl (Join-Path " + Quote(converted) + " ([IO.Path]::GetFileName($output.Idl))) " +
                "/out " + Quote(converted) + " /header (Join-Path " + Quote(fixture.Headers) + " $output.Header) " +
                "/no_warn /no_stamp /nologo /no_settings_comment /lcid 1033 /sal /amd64 /target NT100 /Zp8 /I " + Quote(converted) +
                "; if ($LASTEXITCODE -ne 0) { throw \"MIDL failed: $LASTEXITCODE\" } }");
            Assert.AreEqual(0, result.ExitCode, result.Output);
            foreach (string owner in new[] { "parent", "second" })
                StringAssert.Contains(File.ReadAllText(Path.Combine(fixture.Headers, "um", owner + ".h")), "// after");
        }

        [TestMethod]
        public void ReparseTarget_IsRejectedWithoutFollowingLink()
        {
            using var fixture = new Fixture();
            string outside = Path.Combine(fixture.Path, "outside");
            Directory.CreateDirectory(outside);
            string target = Path.Combine(outside, "proof.h");
            File.WriteAllText(target, "prefix\nbefore\nsuffix\n");
            string link = Path.Combine(fixture.Headers, "um");
            var result = fixture.Run($"New-Item -ItemType Junction -Path {Quote(link)} -Target {Quote(outside)} | Out-Null");
            Assert.AreEqual(0, result.ExitCode, result.Output);
            try
            {
                fixture.Patch("post-midl/proof.h.patch", "um/proof.h");
                fixture.Apply("post-midl", "post-midl/proof.h.patch", success: false);
                Assert.AreEqual("prefix\nbefore\nsuffix\n", File.ReadAllText(target));
            }
            finally { Directory.Delete(link); }
        }

        [TestMethod]
        public void ShippedProofs_OnlyAddCommentsAndPreMidlSurvivesConversion()
        {
            using var fixture = new Fixture();
            string sdk = Path.Combine(Root(), "generation", "WinSDK");
            foreach (string owner in new[] { "amstream.idl", "Uxtheme.h" })
            {
                fixture.Header(owner, File.ReadAllBytes(Path.Combine(sdk, "RecompiledIdlHeaders", "um", owner)));
            }
            string proofs = Path.Combine(Root(), "tests", "ClangSharpSourceToWinmdTests", "SdkPatchFixtures");
            string selection = "pre-midl/amstream.idl.patch','post-midl/Uxtheme.h.patch";
            fixture.Apply("pre-midl", selection, true, patchRoot: proofs);
            string idl = Path.Combine(fixture.Headers, "um", "amstream.idl");
            string converted = Path.Combine(fixture.Path, "converted.idl");
            var result = fixture.Run($"& {Quote(Script("ConvertMidlAttributesToSalAnnotations.ps1"))} {Quote(idl)} {Quote(converted)}");
            Assert.AreEqual(0, result.ExitCode, result.Output);
            StringAssert.Contains(File.ReadAllText(converted), "cpp_quote(\"// [win32metadata sdk patch] Metadata marker for OUTPUT_STATE enum\")");
            fixture.Apply("post-midl", selection, true, patchRoot: proofs);
            foreach (string owner in new[] { "amstream.idl", "Uxtheme.h" })
            {
                string original = File.ReadAllText(Path.Combine(sdk, "RecompiledIdlHeaders", "um", owner)).Replace("\r\n", "\n");
                string[] lines = File.ReadAllLines(Path.Combine(fixture.Headers, "um", owner));
                string[] added = lines.Where(line => line.Contains("[win32metadata sdk patch]", StringComparison.Ordinal)).ToArray();
                Assert.AreEqual(1, added.Length);
                Assert.IsTrue(added[0].StartsWith("//", StringComparison.Ordinal) ||
                    added[0].StartsWith("cpp_quote(\"//", StringComparison.Ordinal));
                Assert.AreEqual(original, string.Join("\n", lines.Where(line => !line.Contains("[win32metadata sdk patch]", StringComparison.Ordinal))) + "\n");
            }
        }

        [TestMethod]
        public void DefaultMsBuildSelection_IncludesEachAvailablePatchExactlyOnce()
        {
            string patches = Path.Combine(Root(), "generation", "WinSDK", "patches");
            string[] expected = new[] { "pre-midl", "post-midl" }
                .Where(phase => Directory.Exists(Path.Combine(patches, phase)))
                .SelectMany(phase => Directory.GetFiles(Path.Combine(patches, phase), "*.patch")
                    .Select(file => phase + "/" + Path.GetFileName(file))).ToArray();
            var result = LastErrorHeaderTests.Run("pwsh", "-NoProfile", "-NonInteractive", "-Command",
                ". " + Quote(Script("CommonUtils.ps1")) + "; Get-SdkHeaderPatchSelections");
            Assert.AreEqual(0, result.ExitCode, result.Output);
            string[] selected = result.Output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            CollectionAssert.AreEquivalent(expected, selected);
        }

        [DataTestMethod]
        [DataRow("ObjIdl", false)]
        [DataRow("ObjIdlbase", false)]
        [DataRow("ObjIdlbase", true)]
        public void ExplicitAnnotations_SurviveRealSdkMidlConversion(string owner, bool authoredResult)
        {
            using var fixture = new Fixture();
            string sdk = LastErrorHeaderTests.SdkPackagePath();
            string include = System.IO.Path.Combine(sdk, "c", "include", "10.0.28000.0");
            string original = File.ReadAllText(Path.Combine(include, "um", owner + ".Idl"));
            string[] forwards = { "struct _Win32_SupportedOS_Windows2000_ IMalloc;",
                "struct _Win32_SupportedOS_Windows2000_ ISequentialStream;", "struct _Win32_SupportedOS_Windows2000_ IStream;" };
            string annotated;
            if (owner == "ObjIdl")
                fixture.Header("ObjIdlbase.Idl", File.ReadAllBytes(Path.Combine(include, "um", "ObjIdlbase.Idl")));
            if (authoredResult)
            {
                annotated = original.Replace("[local]\r\n    HRESULT Read(",
                    "[local, annotation(\"_Win32_PreserveResult_\")]\r\n    HRESULT Read(");
                Assert.AreNotEqual(original, annotated, "Author only the real ISequentialStream::Read fixture.");
            }
            else
            {
                annotated = string.Join("\n", forwards.Select(line => $"cpp_quote(\"{line}\")")) + "\n" + original;
            }
            fixture.Header(owner + ".Idl", Encoding.UTF8.GetBytes(annotated));
            string converted = System.IO.Path.Combine(fixture.Path, "converted");
            Directory.CreateDirectory(converted);
            string idl = System.IO.Path.Combine(converted, owner.ToLowerInvariant() + ".idl");
            string header = System.IO.Path.Combine(fixture.Headers, "um", owner.ToLowerInvariant() + ".h");
            if (owner == "ObjIdl")
            {
                var conversion = fixture.Run("& " + Quote(Script("ConvertMidlAttributesToSalAnnotations.ps1")) + " " +
                    Quote(System.IO.Path.Combine(fixture.Headers, "um", "ObjIdlbase.Idl")) + " " +
                    Quote(System.IO.Path.Combine(converted, "objidlbase.idl")));
                Assert.AreEqual(0, conversion.ExitCode, conversion.Output);
            }
            foreach (string dependency in new[] { "unknwnbase.idl", "wtypesbase.idl", "unknwn.idl", "wtypes.idl" })
            {
                var conversion = fixture.Run("& " + Quote(Script("ConvertMidlAttributesToSalAnnotations.ps1")) + " " +
                    Quote(System.IO.Path.Combine(include, dependency.StartsWith("wtypes", StringComparison.Ordinal) ? "shared" : "um", dependency)) + " " +
                    Quote(System.IO.Path.Combine(converted, dependency)));
                Assert.AreEqual(0, conversion.ExitCode, conversion.Output);
            }
            var result = fixture.Run("& " + Quote(Script("ConvertMidlAttributesToSalAnnotations.ps1")) + " " +
                Quote(System.IO.Path.Combine(fixture.Headers, "um", owner + ".Idl")) + " " + Quote(idl) + "; " +
                ". " + Quote(Script("CommonUtils.ps1")) + "; $env:Path += ';' + (Get-VcDirPath -Arch x86 -HostArch x86); " +
                "& " + Quote(System.IO.Path.Combine(sdk, "c", "bin", "10.0.28000.0", "x86", "midl.exe")) +
                " " + Quote(idl) + " /out " + Quote(converted) + " /header " + Quote(header) +
                " /no_warn /DUNICODE /D_UNICODE /DWINVER=0x0A00 /D_APISET_MINWIN_VERSION=0x010F /DNTDDI_VERSION=0x0A00000C" +
                " /DBUILD_UMS_ENABLED=0 /DBUILD_WOW64_ENABLED=0 /DBUILD_ARM64X_ENABLED=0 /DEXECUTABLE_WRITES_SUPPORT=0" +
                " /D_USE_DECLSPECS_FOR_SAL=1 /D_CONTROL_FLOW_GUARD_SVCTAB=1 /DMIDL_PASS=1 /D_AMD64_ /D_WIN64 /D_WCHAR_T_DEFINED" +
                " /no_stamp /nologo /no_settings_comment /lcid 1033 /sal /sal_local /amd64 /target NT100 /Zp8" +
                " /I " + Quote(converted) + " /I " + Quote(System.IO.Path.Combine(include, "um")) +
                " /I " + Quote(System.IO.Path.Combine(include, "shared")) +
                " /I " + Quote(System.IO.Path.Combine(include, "winrt")) +
                " /I " + Quote(System.IO.Path.Combine(Root(), "scripts", "inc")) + "; exit $LASTEXITCODE");
            Assert.AreEqual(0, result.ExitCode, result.Output);
            if (authoredResult)
            {
                string generated = File.ReadAllText(header);
                int marker = generated.IndexOf("_Win32_PreserveResult_", StringComparison.Ordinal);
                Assert.IsTrue(marker >= 0, "MIDL must preserve the authored result marker.");
                string method = generated.Substring(generated.LastIndexOf("virtual", marker, StringComparison.Ordinal));
                method = method.Substring(0, method.IndexOf(" = 0;", StringComparison.Ordinal) + " = 0;".Length);
                using var resultFixture = new LastErrorHeaderTests.Fixture();
                var scraped = resultFixture.Scrape("typedef long HRESULT; typedef unsigned long ULONG;\n" +
                    "#define STDMETHODCALLTYPE __stdcall\n" +
                    "struct __declspec(uuid(\"0c733a30-2a1c-11ce-ade5-00aa0044773d\")) ISequentialStream {\n" +
                    method + "\n};", sal: true);
                Assert.AreEqual(0, scraped.ExitCode, method + "\n" + scraped.Output);
                ResultHeaderTests.AssertResult(resultFixture.Emit(), "Read", true);
                return;
            }
            string generatedHeader = File.ReadAllText(header);
            string stockHeader = string.Join("\n", forwards) + "\n" + File.ReadAllText(
                Path.Combine(Root(), "generation", "WinSDK", "RecompiledIdlHeaders", "um", owner + ".h"));
            foreach (string target in new[] { "i686-pc-windows-msvc", "x86_64-pc-windows-msvc", "aarch64-pc-windows-msvc" })
                SupportedOSHeaderTests.AssertMidlAvailability(generatedHeader, stockHeader, target);
        }

        [TestMethod]
        public void IngestionHooks_BindCopiedInputsAndFinalOutputs()
        {
            string script = File.ReadAllText(Script("RecompileIdlFilesForScraping.ps1"));
            StringAssert.Contains(script, "$SelectedPatches = Get-SdkHeaderPatchSelections");
            int pre = script.IndexOf("-Phase pre-midl -HeaderRoot $recompiledIdlHeadersDir", StringComparison.Ordinal);
            int post = script.IndexOf("-Phase post-midl -HeaderRoot $recompiledIdlHeadersDir", StringComparison.Ordinal);
            Assert.IsTrue(pre > script.IndexOf("Copy-Item \"$windowsWin32ProjectRoot\\AdditionalHeaders", StringComparison.Ordinal));
            Assert.IsTrue(pre < script.IndexOf("& $PSScriptRoot\\ConvertMidlAttributesToSalAnnotations.ps1", StringComparison.Ordinal));
            Assert.IsTrue(script.IndexOf("$midlOutputs = @($midlInputs", StringComparison.Ordinal) < pre);
            StringAssert.Contains(script, "$midlOutputs | ForEach-Object -ThrottleLimit");
            StringAssert.Contains(script, "Copy-Item $outputHeader $destination");
            Assert.AreEqual(2, script.Split("-MidlOutputs $midlOutputs").Length - 1);
            Assert.IsTrue(post > script.LastIndexOf("Copy-Item $outputHeader", StringComparison.Ordinal));
            Assert.IsTrue(post > script.LastIndexOf("git restore", StringComparison.Ordinal));
            Assert.AreEqual(2, script.Split("-SdkVersion ([IO.Path]::GetFileName($cppPkgPath)) -SelectedPatches $SelectedPatches").Length - 1);
            StringAssert.Contains(File.ReadAllText(Script("UpdateSDK.ps1")),
                ". \"$PSScriptRoot\\RecompileIdlFilesForScraping.ps1\" -SelectedPatches $SelectedPatches");
        }

        [TestMethod]
        public void CiLane_IsParallelAndSelective()
        {
            string workflow = File.ReadAllText(Path.Combine(Root(), ".github", "workflows", "pr-validation.yml")).Replace("\r\n", "\n");
            string job = Regex.Match(workflow, @"^  sdk-patch-tests:\n(?<job>.*?)(?=^  \S)", RegexOptions.Multiline | RegexOptions.Singleline).Groups["job"].Value;
            StringAssert.Contains(job, "needs: [changes]");
            StringAssert.Contains(job, "if: needs.changes.outputs.sdk_patches_needed == 'true'");
            StringAssert.Contains(job, "--filter 'FullyQualifiedName~ClangSharpSourceToWinmdTests.SdkPatchTests'");
            string project = File.ReadAllText(Path.Combine(Root(), "tests", "ClangSharpSourceToWinmdTests", "ClangSharpSourceToWinmdTests.csproj"));
            StringAssert.Contains(project, "<PackageReference Include=\"Microsoft.Windows.SDK.CPP\" Version=\"" + Version + "\"");
            StringAssert.Contains(project, "GeneratePathProperty=\"true\" IncludeAssets=\"none\" PrivateAssets=\"all\"");
            Assert.IsFalse(job.Contains("dotnet restore BuildTools", StringComparison.Ordinal));
            Assert.IsFalse(job.Contains("continue-on-error:", StringComparison.Ordinal));
            StringAssert.Contains(File.ReadAllText(Script("TestTooling.ps1")),
                "'FullyQualifiedName!~ClangSharpSourceToWinmdTests.SdkPatchTests'");
            StringAssert.Contains(workflow, "const sdkPatchesNeeded = fileListIncomplete || changedPaths.some");
            StringAssert.Contains(workflow, "file.previous_filename, file.filename");
            foreach (string path in new[] { "scripts/ApplySDKPatches.ps1", "scripts/UpdateSDK.ps1",
                "scripts/RecompileIdlFilesForScraping.ps1", "scripts/Get-SDKMidlOutputs.ps1", "generation/WinSDK/patches/",
                "tests/ClangSharpSourceToWinmdTests/SdkPatchFixtures/" })
                StringAssert.Contains(workflow, $"'{path}'");
        }

        private static string Root() => LastErrorHeaderTests.RepositoryRoot();

        private static string Script(string name) => System.IO.Path.Combine(Root(), "scripts", name);
        private static string Quote(string value) => "'" + value.Replace("'", "''") + "'";

        private sealed class Fixture : IDisposable
        {
            public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "sdk-patch-tests-" + Guid.NewGuid().ToString("N"));
            public string Headers => System.IO.Path.Combine(Path, "headers");
            public string Patches => System.IO.Path.Combine(Path, "patches");

            public Fixture() { Directory.CreateDirectory(Headers); Directory.CreateDirectory(Patches); }
            public string Header(string owner, byte[] bytes, string folder = "um")
            {
                string file = System.IO.Path.Combine(Headers, folder, owner);
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(file)!);
                File.WriteAllBytes(file, bytes);
                return file;
            }

            public string Patch(string selection, string target)
            {
                string file = System.IO.Path.Combine(Patches, selection.Replace('/', System.IO.Path.DirectorySeparatorChar));
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(file)!);
                string path = "generation/WinSDK/RecompiledIdlHeaders/" + target;
                File.WriteAllText(file, $"# SDK-Version: {Version}\ndiff --git a/{path} b/{path}\n--- a/{path}\n+++ b/{path}\n@@ -2,2 +2,2 @@\n-before\n+after\n suffix\n");
                return file;
            }

            public void Apply(string phase, string selection, bool success, string version = Version, string? patchRoot = null)
            {
                var result = Run($"& {Quote(Script("ApplySDKPatches.ps1"))} -Phase {Quote(phase)} -HeaderRoot {Quote(Headers)} " +
                    $"-SdkVersion {Quote(version)} -PatchRoot {Quote(patchRoot ?? Patches)} -SelectedPatches @('{selection}')");
                Assert.AreEqual(success, result.ExitCode == 0, result.Output);
            }

            public (int ExitCode, string Output) Run(string command)
            {
                var info = new ProcessStartInfo("pwsh") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = Path };
                foreach (string argument in new[] { "-NoProfile", "-NonInteractive", "-Command", "$ErrorActionPreference = 'Stop'; " + command }) info.ArgumentList.Add(argument);
                using var process = Process.Start(info) ?? throw new InvalidOperationException("PowerShell did not start.");
                var output = process.StandardOutput.ReadToEndAsync();
                var error = process.StandardError.ReadToEndAsync();
                if (!process.WaitForExit(60000)) { process.Kill(true); throw new TimeoutException("SDK patch fixture timed out."); }
                return (process.ExitCode, output.GetAwaiter().GetResult() + error.GetAwaiter().GetResult());
            }

            public void Dispose()
            {
                Directory.Delete(Path, recursive: true);
            }
        }
    }
}
