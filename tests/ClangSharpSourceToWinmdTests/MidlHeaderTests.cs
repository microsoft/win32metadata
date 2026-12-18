using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.RegularExpressions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ClangSharpSourceToWinmdTests
{
    [TestClass]
    public class MidlHeaderTests
    {
        [DataTestMethod]
        [DataRow("i686-pc-windows-msvc")]
        [DataRow("x86_64-pc-windows-msvc")]
        [DataRow("aarch64-pc-windows-msvc")]
        public void LocalMidlMethods_ExplicitSalDirectionsAndElementCountReachFinalMetadata(string target)
        {
            const ParameterAttributes inout = ParameterAttributes.In | ParameterAttributes.Out;
            const ParameterAttributes optionalIn = ParameterAttributes.In | ParameterAttributes.Optional;
            var cases = new (string Header, string Owner, string Method, string Parameter, string Sal, ParameterAttributes After)[]
            {
                ("d3d12.h", "ID3D12CommandQueue", "Signal", "pFence", "__RPC__in_opt", optionalIn),
                ("d3d12.h", "ID3D12CommandQueue", "Wait", "pFence", "__RPC__in_opt", optionalIn),
                ("wmsdkidl.h", "IWMProfileManager2", "GetSystemProfileVersion", "pdwVersion", "_Out_", ParameterAttributes.Out),
                ("wmsdkidl.h", "IWMProfileManagerLanguage", "GetUserLanguageID", "wLangID", "_Out_", ParameterAttributes.Out),
                ("wmsdkidl.h", "IWMWriterPostView", "SetPostViewCallback", "pCallback", "__RPC__in_opt", optionalIn),
                ("wmsdkidl.h", "IWMWriterPostView", "SetPostViewCallback", "pvContext", "__RPC__in", ParameterAttributes.In),
                ("wmsdkidl.h", "IWMDRMTranscryptor", "Initialize", "pbLicenseRequestMsg",
                    "__RPC__in_ecount_full(cbLicenseRequestMsg)", ParameterAttributes.In),
                ("strmif.h", "IAMTVAudio", "UnRegisterNotificationCallBack", "pNotify", "__RPC__in_opt", optionalIn),
                ("strmif.h", "IGraphConfigCallback", "Reconfigure", "pvContext", "__RPC__in", ParameterAttributes.In),
                ("strmif.h", "ICodecAPI", "SetAllSettingsWithNotify", "__MIDL__ICodecAPI0002", "__RPC__in_opt", optionalIn),
                ("mfidl.h", "IMFVideoSampleAllocatorNotifyEx", "NotifyPrune",
                    "__MIDL__IMFVideoSampleAllocatorNotifyEx0000", "__RPC__in_opt", optionalIn),
            };
            string headers = Path.Combine(LastErrorHeaderTests.RepositoryRoot(), "generation", "WinSDK", "RecompiledIdlHeaders", "um");
            string prefix = @"
#define STDMETHODCALLTYPE __stdcall
#include <rpcsal.h>
typedef long HRESULT;
typedef unsigned short WORD;
typedef unsigned long DWORD;
typedef unsigned long ULONG;
typedef void* PVOID;
typedef unsigned long long UINT64;
typedef unsigned char BYTE;
typedef unsigned short* BSTR;
struct GUID { unsigned long a; unsigned short b, c; unsigned char d[8]; };
struct IUnknown {};
struct IStream {};
struct IMFSample {};
struct ID3D12Fence {};
struct IWMWriterPostViewCallback {};
struct INSSBuffer {};
struct IWMStatusCallback {};
struct IAMTunerNotification {};
";
            Match version = Regex.Match(File.ReadAllText(Path.Combine(headers, "wmsdkidl.h")),
                @"typedef\s+enum WMT_VERSION\s*\{[^}]+\}\s*WMT_VERSION;");
            Assert.IsTrue(version.Success, "WMT_VERSION");
            prefix += version.Value + "\n";
            var signatures = new Dictionary<string, byte[]>();
            var parameters = new Dictionary<string, (ParameterAttributes Flags, string[] Facts)>();
            foreach (bool annotated in new[] { false, true })
            {
                string declarations = prefix;
                foreach (var group in cases.GroupBy(c => (c.Header, c.Owner)))
                {
                    string text = File.ReadAllText(Path.Combine(headers, group.Key.Header));
                    string definition = InterfaceDefinition(text, group.Key.Owner);
                    Match uuid = Regex.Match(definition, @"MIDL_INTERFACE\(""(?<uuid>[^""]+)""\)");
                    Assert.IsTrue(uuid.Success, group.Key.Owner);
                    declarations += "struct __declspec(uuid(\"" + uuid.Groups["uuid"].Value + "\")) " +
                        group.Key.Owner + " : public IUnknown {\n";
                    foreach (string method in group.Select(c => c.Method).Distinct())
                    {
                        Match declaration = Regex.Match(definition, @"virtual HRESULT STDMETHODCALLTYPE " + method + @"\s*\([^;]+;");
                        Assert.IsTrue(declaration.Success, group.Key.Owner + "::" + method);
                        string native = declaration.Value;
                        if (annotated)
                        {
                            foreach (var site in group.Where(c => c.Method == method))
                                native = Regex.Replace(native, @"\b\w+\s+\*?" + site.Parameter + @"\b", site.Sal + " $&");
                        }
                        declarations += native + "\n";
                    }
                    declarations += "};\n";
                }
                using var fixture = new LastErrorHeaderTests.Fixture();
                var result = fixture.Scrape(declarations, target, sal: true,
                    extraSettings: "--include-directory\n" + SharedHeaders() + "\n");
                Assert.AreEqual(0, result.ExitCode, result.Output);
                string output = fixture.Emit();
                using var pe = new PEReader(File.OpenRead(output));
                var reader = pe.GetMetadataReader();
                var found = new HashSet<string>();
                foreach (var method in reader.MethodDefinitions.Select(reader.GetMethodDefinition))
                {
                    string owner = reader.GetString(reader.GetTypeDefinition(method.GetDeclaringType()).Name);
                    if (!cases.Any(c => c.Owner == owner)) continue;
                    string selector = owner + "::" + reader.GetString(method.Name);
                    if (!annotated) signatures.Add(selector, reader.GetBlobBytes(method.Signature));
                    else CollectionAssert.AreEqual(signatures[selector], reader.GetBlobBytes(method.Signature), selector);
                    foreach (var parameter in method.GetParameters().Select(reader.GetParameter).Where(p => p.SequenceNumber != 0))
                    {
                        string name = reader.GetString(parameter.Name);
                        string key = selector + "::" + name;
                        var facts = parameter.GetCustomAttributes().Select(reader.GetCustomAttribute)
                            .Select(a => ParameterHeaderTests.AttributeName(reader, a) + ":" + Convert.ToHexString(reader.GetBlobBytes(a.Value))).ToArray();
                        var expected = cases.Where(c => c.Owner + "::" + c.Method + "::" + c.Parameter == key).ToArray();
                        if (expected.Length == 1)
                        {
                            Assert.IsTrue(found.Add(key));
                            Assert.AreEqual(annotated ? expected[0].After : inout, parameter.Attributes, key);
                            if (key == "IWMDRMTranscryptor::Initialize::pbLicenseRequestMsg" && annotated)
                            {
                                AssertCount(reader, parameter, "NativeArrayInfoAttribute", "CountParamIndex", 2, shortValue: true);
                                CollectionAssert.AreEqual(new[] { "NativeArrayInfoAttribute" },
                                    parameter.GetCustomAttributes().Select(reader.GetCustomAttribute)
                                        .Select(a => ParameterHeaderTests.AttributeName(reader, a)).ToArray(), key);
                            }
                            else CollectionAssert.AreEqual(Array.Empty<string>(), facts, key);
                        }
                        if (!annotated) parameters.Add(key, (parameter.Attributes, facts));
                        else if (expected.Length == 0)
                        {
                            Assert.AreEqual(parameters[key].Flags, parameter.Attributes, key);
                            CollectionAssert.AreEqual(parameters[key].Facts, facts, key);
                        }
                    }
                }
                CollectionAssert.AreEquivalent(cases.Select(c => c.Owner + "::" + c.Method + "::" + c.Parameter).ToArray(), found.ToArray());
            }
        }

        [DataTestMethod]
        [DataRow("", false, false, false, false)]
        [DataRow("native-string-inference", true, false, false, false)]
        [DataRow("native-enum-inference", false, true, false, false)]
        [DataRow("native-string-inference\nnative-enum-inference", true, true, false, false)]
        [DataRow("native-callback-inference", false, false, true, false)]
        [DataRow("native-midl-retval-inference", false, false, false, true)]
        [DataRow("native-header-inference", true, true, true, true)]
        public void NativeInference_EnablesOnlySelectedRules(string config, bool strings, bool enums, bool callbacks, bool retval)
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape(@"
typedef long Result;
enum class Scoped : unsigned short { First = 1 };
enum __attribute__((flag_enum)) Bits { Low = 1, High = 2 };
typedef _NullNull_terminated_ wchar_t* Names;
typedef Names NamesAlias;
typedef struct _Record { NamesAlias names; } Record;
typedef void Bare(long value);
typedef void (__stdcall *Handler)(long value);
typedef Handler* HandlerAddress;
typedef NamesAlias (__stdcall *Callback)(NamesAlias names);
struct Slots { NamesAlias (__stdcall *GetNames)(void); };
NamesAlias __stdcall Read(NamesAlias names, _Out_ _Win32_Retval_ long* explicitResult);
struct __declspec(uuid(""64abea93-aac7-4f3b-a257-976deba89f04"")) IExample {
    virtual long __stdcall Value(/* [retval][out] */ long* result) = 0;
};", sal: true, nativeHeaderInference: false, extraSettings: "--config\n" + config + "\n--native-typedef\nResult");
            Assert.AreEqual(0, result.ExitCode, result.Output);
            Assert.AreEqual(callbacks, fixture.DiscoveredRemaps.Contains("REDUCE_PTR_LEVEL:Bare"));
            Assert.AreEqual(!callbacks, fixture.DiscoveredRemaps.Contains("Handler=HandlerAddress"));
            using var pe = new PEReader(File.OpenRead(fixture.Emit()));
            var reader = pe.GetMetadataReader();
            TypeDefinition Type(string name) => NativeTypedefHeaderTests.Type(reader, name);
            void Check(IEnumerable<CustomAttributeHandle> attributes, string name, bool expected) =>
                Assert.AreEqual(expected ? 1 : 0, attributes.Select(reader.GetCustomAttribute)
                    .Count(a => ParameterHeaderTests.AttributeName(reader, a) == name), name);
            MethodDefinition Method(string name) => reader.MethodDefinitions.Select(reader.GetMethodDefinition)
                .Single(m => reader.GetString(m.Name) == name);
            MethodDefinition Invoke(string name) => Type(name).GetMethods().Select(reader.GetMethodDefinition)
                .Single(m => reader.GetString(m.Name) == "Invoke");
            IEnumerable<CustomAttributeHandle> Attributes(MethodDefinition method, int index) =>
                method.GetParameters().Select(reader.GetParameter).Where(p => p.SequenceNumber == index)
                    .SelectMany(p => p.GetCustomAttributes());

            Check(Type("Result").GetCustomAttributes(), "NativeTypedefAttribute", true);
            Check(Type("Scoped").GetCustomAttributes(), "ScopedEnumAttribute", enums);
            Check(Type("Bits").GetCustomAttributes(), "FlagsAttribute", enums);
            Check(reader.GetFieldDefinition(Type("Record").GetFields().Single()).GetCustomAttributes(),
                "NullNullTerminatedAttribute", strings);
            Check(Attributes(Method("Value"), 1), "RetValAttribute", retval);
            Assert.AreEqual(retval ? ParameterAttributes.Out : ParameterAttributes.In | ParameterAttributes.Out,
                Method("Value").GetParameters().Select(reader.GetParameter).Single(p => p.SequenceNumber == 1).Attributes);
            Check(Attributes(Method("Read"), 2), "RetValAttribute", true);
            if (strings) Check(Attributes(Invoke("Slots_GetNames"), 0), "NullNullTerminatedAttribute", true);
            foreach (var method in new[] { Method("Read"), Invoke("Callback") })
            {
                Check(Attributes(method, 0), "NullNullTerminatedAttribute", strings);
                Check(Attributes(method, 1), "NullNullTerminatedAttribute", strings);
            }
        }

        [DataTestMethod]
        [DataRow("i686-pc-windows-msvc", "c++")]
        [DataRow("x86_64-pc-windows-msvc", "c++")]
        [DataRow("aarch64-pc-windows-msvc", "c++")]
        [DataRow("i686-pc-windows-msvc", "c")]
        [DataRow("x86_64-pc-windows-msvc", "c")]
        [DataRow("aarch64-pc-windows-msvc", "c")]
        public void NativeRetval_BindsExactParametersInMethodsVtablesAndCallbacks(string target, string language)
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            const string common = @"
typedef long (__stdcall *Callback)(
    /* [in] */ _In_ const long* input,
    /* [retval][out] */ long** result);
struct Vtable {
    long (__stdcall *Value)(void* self, /* [out] */ _Out_ long* event,
        /* [retval][out] */ long* result);
};
";
            string method = language == "c++" ? @"
struct __declspec(uuid(""64abea93-aac7-4f3b-a257-976deba89f04"")) IExample {
    virtual long __stdcall Value(/* [out] */ _Out_ long* neighbor,
        /* [retval][out] */ _Out_ long* result) = 0;
};" : "";
            var result = fixture.Scrape(common + method, target, sal: true, language: language);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            Console.WriteLine(File.ReadAllText(fixture.GeneratedSource));
            using var pe = new PEReader(File.OpenRead(fixture.Emit()));
            var reader = pe.GetMetadataReader();
            var marked = reader.MethodDefinitions.Select(reader.GetMethodDefinition)
                .SelectMany(m => m.GetParameters().Select(reader.GetParameter))
                .Where(p => p.GetCustomAttributes().Select(reader.GetCustomAttribute)
                    .Any(a => ParameterHeaderTests.AttributeName(reader, a) == "RetValAttribute")).ToArray();
            Assert.AreEqual(language == "c++" ? 3 : 2, marked.Length,
                "Each real callback/vtable Invoke and C++ method receives its own native fact.");
            Assert.IsTrue(marked.All(p => reader.GetString(p.Name) == "result"));
            foreach (var parameter in marked)
            {
                Assert.AreEqual(ParameterAttributes.Out, parameter.Attributes);
                ParameterHeaderTests.AssertAttribute(reader, parameter, "RetValAttribute");
                CollectionAssert.AreEqual(new byte[] { 1, 0, 0, 0 },
                    reader.GetBlobBytes(reader.GetCustomAttribute(parameter.GetCustomAttributes().Single()).Value));
            }
            Assert.IsFalse(reader.TypeDefinitions.Select(reader.GetTypeDefinition)
                .Any(t => reader.GetString(t.Name).Contains("_WIN32META_", StringComparison.Ordinal)));
            var vtable = NativeTypedefHeaderTests.Type(reader, "Vtable");
            Assert.AreEqual(TypeAttributes.SequentialLayout, vtable.Attributes & TypeAttributes.LayoutMask);
            Assert.IsFalse(vtable.Attributes.HasFlag(TypeAttributes.Interface));
            var slot = reader.GetFieldDefinition(vtable.GetFields().Single());
            Assert.AreEqual("Value", reader.GetString(slot.Name));
            var slotType = reader.GetBlobReader(slot.Signature);
            slotType.ReadSignatureHeader();
            Assert.AreEqual(SignatureTypeCode.TypeHandle, slotType.ReadSignatureTypeCode());
            var handle = slotType.ReadTypeHandle();
            Assert.AreEqual(HandleKind.TypeReference, handle.Kind);
            var reference = reader.GetTypeReference((TypeReferenceHandle)handle);
            Assert.AreEqual("Vtable_Value", reader.GetString(reference.Name));
            Assert.AreEqual("Test", reader.GetString(reference.Namespace));
            var delegateType = NativeTypedefHeaderTests.Type(reader, "Vtable_Value");
            Assert.AreEqual("Vtable_Value", reader.GetString(delegateType.Name));
            AssertCallingConvention(reader, delegateType, 1);
            var invoke = delegateType.GetMethods().Select(reader.GetMethodDefinition)
                .Single(m => reader.GetString(m.Name) == "Invoke");
            CollectionAssert.AreEqual(new[] { "self", "event", "result" }, invoke.GetParameters()
                .Select(reader.GetParameter).Where(p => p.SequenceNumber != 0).Select(p => reader.GetString(p.Name)).ToArray());
            var signature = reader.GetBlobReader(invoke.Signature);
            signature.ReadSignatureHeader();
            Assert.AreEqual(3, signature.ReadCompressedInteger());
            foreach (var code in new[] { SignatureTypeCode.Int32, SignatureTypeCode.Pointer, SignatureTypeCode.Void,
                SignatureTypeCode.Pointer, SignatureTypeCode.Int32, SignatureTypeCode.Pointer, SignatureTypeCode.Int32 })
                Assert.AreEqual(code, signature.ReadSignatureTypeCode());
            Assert.AreEqual(0, signature.RemainingBytes);
            var callbackType = NativeTypedefHeaderTests.Type(reader, "Callback");
            AssertCallingConvention(reader, callbackType, 1);
            var callback = callbackType.GetMethods().Select(reader.GetMethodDefinition)
                .Single(m => reader.GetString(m.Name) == "Invoke");
            signature = reader.GetBlobReader(callback.Signature);
            signature.ReadSignatureHeader();
            Assert.AreEqual(2, signature.ReadCompressedInteger());
            foreach (var code in new[] { SignatureTypeCode.Int32, SignatureTypeCode.Pointer, SignatureTypeCode.Int32,
                SignatureTypeCode.Pointer, SignatureTypeCode.Pointer, SignatureTypeCode.Int32 })
                Assert.AreEqual(code, signature.ReadSignatureTypeCode());
            Assert.AreEqual(0, signature.RemainingBytes);
        }

        [TestMethod]
        public void NativeRetval_OnlyExplicitMidlOutputsOverridePointerDefaults()
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            string settings = Path.Combine(LastErrorHeaderTests.RepositoryRoot(), "generation", "WinSDK", "scraper.settings.rsp");
            var result = fixture.Scrape(@"
typedef unsigned short* BSTR;
struct __declspec(uuid(""64abea93-aac7-4f3b-a257-976deba89f04"")) IExample {
    virtual long __stdcall Select(/* [in] */ long flags, /* [retval][out] */ BSTR* value) = 0;
    virtual long __stdcall Length(/* [annotation][retval][out] */ _Out_opt_ long* value) = 0;
    virtual long __stdcall Object(/* [retval][out] */ _COM_Outptr_ void** value) = 0;
    virtual long __stdcall Names(/* [out][retval] */ _NullNull_terminated_ wchar_t* value) = 0;
    virtual long __stdcall Both(/* [retval][out][in] */ long* value) = 0;
    virtual long __stdcall Explicit(/* [retval][out] */ _Inout_ long* value) = 0;
    virtual long __stdcall Unspecified(/* [retval] */ long* value) = 0;
    virtual long __stdcall Legacy(long* value) = 0;
};", sal: true, nativeHeaderInference: false,
                extraSettings: "--config\n" + string.Join("\n", MetadataTasks.RspReader.GetSettingsValues(settings, "--config")));
            Assert.AreEqual(0, result.ExitCode, result.Output);
            using var pe = new PEReader(File.OpenRead(fixture.Emit(new Dictionary<string, string>
            {
                ["IExample::Select::value"] = "[RetVal]",
                ["IExample::Legacy::value"] = "[RetVal]",
            })));
            var reader = pe.GetMetadataReader();
            Parameter Check(string name, ParameterAttributes expected)
            {
                var method = reader.MethodDefinitions.Select(reader.GetMethodDefinition).Single(m => reader.GetString(m.Name) == name);
                var value = method.GetParameters().Select(reader.GetParameter).Single(p => reader.GetString(p.Name) == "value");
                Assert.AreEqual(expected, value.Attributes, name);
                ParameterHeaderTests.AssertAttribute(reader, value, "RetValAttribute");
                return value;
            }

            Check("Select", ParameterAttributes.Out);
            Check("Length", ParameterAttributes.Out | ParameterAttributes.Optional);
            ParameterHeaderTests.AssertAttribute(reader, Check("Object", ParameterAttributes.Out), "ComOutPtrAttribute");
            ParameterHeaderTests.AssertAttribute(reader, Check("Names", ParameterAttributes.Out), "NullNullTerminatedAttribute");
            Check("Both", ParameterAttributes.In | ParameterAttributes.Out);
            Check("Explicit", ParameterAttributes.In | ParameterAttributes.Out);
            Check("Unspecified", ParameterAttributes.In | ParameterAttributes.Out);
            Check("Legacy", ParameterAttributes.In | ParameterAttributes.Out);
        }

        internal static void AssertCallingConvention(MetadataReader reader, TypeDefinition type, int expected)
        {
            var attribute = type.GetCustomAttributes().Select(reader.GetCustomAttribute)
                .Single(a => ParameterHeaderTests.AttributeName(reader, a) == "UnmanagedFunctionPointerAttribute");
            var blob = reader.GetBlobReader(attribute.Value);
            Assert.AreEqual((ushort)1, blob.ReadUInt16());
            Assert.AreEqual(expected, blob.ReadInt32(), reader.GetString(type.Name));
            Assert.AreEqual((ushort)0, blob.ReadUInt16());
            Assert.AreEqual(0, blob.RemainingBytes);
        }

        [TestMethod]
        public void Retval_NeighboringCommentsAndLiteralsDoNotSelectAParameter()
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape(@"/* [retval] */ long __stdcall Value(
    /* ordinary prose [retval] */ _Out_ long* neighbor,
    _Out_ long* result);
typedef long (__stdcall *Callback)(_Out_ long* value);
long __stdcall Trailing(_Out_ long* neighbor /* [retval][out] */, _Out_ long* result);
", sal: true);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            using var pe = new PEReader(File.OpenRead(fixture.Emit()));
            var reader = pe.GetMetadataReader();
            Assert.IsFalse(reader.CustomAttributes.Select(reader.GetCustomAttribute)
                .Any(a => ParameterHeaderTests.AttributeName(reader, a) == "RetValAttribute"));
        }

        [DataTestMethod]
        [DataRow("i686-pc-windows-msvc")]
        [DataRow("x86_64-pc-windows-msvc")]
        [DataRow("aarch64-pc-windows-msvc")]
        public void RawRpc_PreservesPartialCapacityDirectionAndIndependentStorageOptionality(string target)
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape(@"#include <rpcsal.h>
long __stdcall Example(
    __RPC__inout_ecount_part_opt(capacity, *written) unsigned char* buffer,
    unsigned long capacity,
    __RPC__inout unsigned long* written,
    __RPC__deref_out_opt void** resultNullable,
    __RPC__deref_opt_inout_opt void** storageOptional,
    __RPC__in_ecount(3) const long* fixedInput,
    _Out_writes_bytes_to_opt_(byteCapacity, *byteWritten) void* bytes,
    unsigned long byteCapacity, _Out_ unsigned long* byteWritten);", target, sal: true,
                extraSettings: "--include-directory\n" + SharedHeaders() + "\n");
            Assert.AreEqual(0, result.ExitCode, result.Output);
            Console.WriteLine(File.ReadAllText(fixture.GeneratedSource));
            using var pe = new PEReader(File.OpenRead(fixture.Emit()));
            var reader = pe.GetMetadataReader();
            var method = reader.MethodDefinitions.Select(reader.GetMethodDefinition)
                .Single(m => reader.GetString(m.Name) == "Example");
            var parameters = method.GetParameters().Select(reader.GetParameter).Where(p => p.SequenceNumber != 0).ToArray();
            Console.WriteLine(string.Join("\n", parameters.Select(p => $"{p.SequenceNumber} {reader.GetString(p.Name)} {p.Attributes}")));
            CollectionAssert.AreEqual(new[] { ParameterAttributes.In | ParameterAttributes.Out | ParameterAttributes.Optional,
                ParameterAttributes.In, ParameterAttributes.In | ParameterAttributes.Out, ParameterAttributes.Out,
                ParameterAttributes.In | ParameterAttributes.Out | ParameterAttributes.Optional, ParameterAttributes.In,
                ParameterAttributes.Out | ParameterAttributes.Optional, ParameterAttributes.In, ParameterAttributes.Out },
                parameters.Select(p => p.Attributes).ToArray());
            AssertCount(reader, parameters[0], "NativeArrayInfoAttribute", "CountParamIndex", 1, shortValue: true);
            AssertCount(reader, parameters[5], "NativeArrayInfoAttribute", "CountConst", 3, shortValue: false);
            AssertCount(reader, parameters[6], "MemorySizeAttribute", "BytesParamIndex", 7, shortValue: true);
            Assert.IsFalse(parameters[3].Attributes.HasFlag(ParameterAttributes.Optional),
                "RPC deref_out_opt permits a null result, not a null storage pointer.");
            Assert.IsFalse(parameters.SelectMany(p => p.GetCustomAttributes()).Select(reader.GetCustomAttribute)
                .Any(a => ParameterHeaderTests.AttributeName(reader, a) is "RetValAttribute" or "ComOutPtrAttribute"));
            Console.WriteLine("Final counts select capacity (parameter 1), fixedInput constant 3, and byteCapacity (parameter 7). " +
                "Native initialized extents *written and *byteWritten remain in SAL; the final schema has no independent extent field.");
        }

        [DataTestMethod]
        [DataRow("i686-pc-windows-msvc")]
        [DataRow("x86_64-pc-windows-msvc")]
        [DataRow("aarch64-pc-windows-msvc")]
        public void DoubleNull_ReturnFieldAndTypedefUsesKeepNativeStorage(string target)
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape(@"
_NullNull_terminated_ typedef const wchar_t* NAMES;
typedef NAMES NAMES_ALIAS;
_NullNull_terminated_ const wchar_t* __stdcall Direct(void);
NAMES_ALIAS __stdcall Aliased(void);
long __stdcall Use(NAMES_ALIAS names, const wchar_t* neighbor);
struct Record { _NullNull_terminated_ const wchar_t* direct; NAMES_ALIAS names; const wchar_t* neighbor; };
", target, sal: true);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            Console.WriteLine(File.ReadAllText(fixture.GeneratedSource));
            using var pe = new PEReader(File.OpenRead(fixture.Emit()));
            var reader = pe.GetMetadataReader();
            foreach (string name in new[] { "Direct", "Aliased" })
            {
                var method = reader.MethodDefinitions.Select(reader.GetMethodDefinition)
                    .Single(m => reader.GetString(m.Name) == name);
                var parameter = method.GetParameters().Select(reader.GetParameter).Single();
                Assert.AreEqual(0, parameter.SequenceNumber);
                ParameterHeaderTests.AssertAttribute(reader, parameter, "NullNullTerminatedAttribute");
                CollectionAssert.AreEqual(new byte[] { 0x0f, 0x07 }, reader.GetBlobBytes(method.Signature).TakeLast(2).ToArray());
            }
            var use = reader.MethodDefinitions.Select(reader.GetMethodDefinition)
                .Single(m => reader.GetString(m.Name) == "Use").GetParameters().Select(reader.GetParameter)
                .Where(p => p.SequenceNumber != 0).ToArray();
            ParameterHeaderTests.AssertAttribute(reader, use[0], "NullNullTerminatedAttribute");
            Assert.IsFalse(use[1].GetCustomAttributes().Select(reader.GetCustomAttribute)
                .Any(a => ParameterHeaderTests.AttributeName(reader, a) == "NullNullTerminatedAttribute"));
            foreach (var field in NativeTypedefHeaderTests.Type(reader, "Record").GetFields().Select(reader.GetFieldDefinition))
            {
                var attributes = field.GetCustomAttributes().Select(reader.GetCustomAttribute).ToArray();
                Assert.AreEqual(reader.GetString(field.Name) == "neighbor" ? 0 : 1,
                    attributes.Count(a => ParameterHeaderTests.AttributeName(reader, a) == "NullNullTerminatedAttribute"));
                CollectionAssert.AreEqual(new byte[] { 0x06, 0x0f, 0x07 }, reader.GetBlobBytes(field.Signature));
            }
        }

        [TestMethod]
        public void DoubleNull_KnownStringTypesKeepExistingAttributeOrder()
        {
            const string header = @"
typedef _NullNull_terminated_ const wchar_t* PCZZWSTR;
void __stdcall Use(_In_reads_(count) PCZZWSTR names, unsigned int count);
";
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape(header, sal: true, nativeHeaderInference: false);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            byte[] baseline = File.ReadAllBytes(fixture.Emit());
            result = fixture.Scrape(header, sal: true, nativeHeaderInference: false, extraSettings: "--config\nnative-string-inference");
            Assert.AreEqual(0, result.ExitCode, result.Output);
            CollectionAssert.AreEqual(baseline, File.ReadAllBytes(fixture.Emit()));
        }

        [DataTestMethod]
        [DataRow("i686-pc-windows-msvc")]
        [DataRow("x86_64-pc-windows-msvc")]
        [DataRow("aarch64-pc-windows-msvc")]
        public void DoubleNull_RealSdkFieldsKeepOneFactAndNativeStorage(string target)
        {
            string root = Path.Combine(LastErrorHeaderTests.RepositoryRoot(), "generation", "WinSDK", "RecompiledIdlHeaders", "um");
            string winnt = File.ReadAllText(Path.Combine(root, "winnt.h"));
            string header = @"
#define CONST const
typedef char CHAR;
typedef wchar_t WCHAR;
typedef unsigned long ULONG, UINT, DWORD;
typedef unsigned short WORD;
typedef int BOOL;
typedef void* HWND;
typedef void* LPVOID;
typedef const CHAR* PCSTR;
typedef const WCHAR* PCWSTR;
typedef struct { long x; long y; } POINT;
typedef struct GUID GUID;
typedef struct SECURITY_DESCRIPTOR SECURITY_DESCRIPTOR;
typedef WORD FILEOP_FLAGS;
";
            foreach (string name in new[] { "PZZSTR", "PZZWSTR", "PCZZSTR", "PCZZWSTR" })
            {
                Match declaration = Regex.Match(winnt, @"typedef _NullNull_terminated_ (?:CONST )?(?:CHAR|WCHAR) \*" + name + ";");
                Assert.IsTrue(declaration.Success, name);
                header += declaration.Value + "\n";
            }
            foreach (var owner in new[] { ("swdevicedef.h", "SW_DEVICE_CREATE_INFO"), ("shellapi.h", "DRAGINFOA"),
                ("shellapi.h", "DRAGINFOW"), ("shellapi.h", "SHFILEOPSTRUCTA"), ("shellapi.h", "SHFILEOPSTRUCTW") })
            {
                Match declaration = Regex.Match(File.ReadAllText(Path.Combine(root, owner.Item1)),
                    @"typedef struct _" + owner.Item2 + @"\s*\{[^}]+\}\s*" + owner.Item2 + @", \*\w+;");
                Assert.IsTrue(declaration.Success, owner.Item2);
                header += declaration.Value + "\n";
            }
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape(header, target, sal: true);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            string output = fixture.Emit();
            using var pe = new PEReader(File.OpenRead(output));
            var reader = pe.GetMetadataReader();
            foreach (string name in new[] { "SW_DEVICE_CREATE_INFO", "DRAGINFOA", "DRAGINFOW", "SHFILEOPSTRUCTA", "SHFILEOPSTRUCTW" })
            {
                var type = NativeTypedefHeaderTests.Type(reader, name);
                Assert.AreEqual(TypeAttributes.SequentialLayout, type.Attributes & TypeAttributes.LayoutMask, name);
                Assert.AreEqual(name == "SW_DEVICE_CREATE_INFO" ? 9 : name.StartsWith("DRAGINFO", StringComparison.Ordinal) ? 5 : 8,
                    type.GetFields().Count, name);
                foreach (var field in type.GetFields().Select(reader.GetFieldDefinition))
                {
                    string fieldName = reader.GetString(field.Name);
                    bool terminated = fieldName is "pszzHardwareIds" or "pszzCompatibleIds" or "lpFileList" or "pFrom" or "pTo";
                    var attributes = field.GetCustomAttributes().Select(reader.GetCustomAttribute).ToArray();
                    Assert.AreEqual(terminated ? 1 : 0, attributes.Count(a =>
                        ParameterHeaderTests.AttributeName(reader, a) == "NullNullTerminatedAttribute"), name + "." + fieldName);
                    if (!terminated) continue;
                    var fact = attributes.Single(a => ParameterHeaderTests.AttributeName(reader, a) == "NullNullTerminatedAttribute");
                    CollectionAssert.AreEqual(new byte[] { 1, 0, 0, 0 }, reader.GetBlobBytes(fact.Value));
                    bool wide = name == "SW_DEVICE_CREATE_INFO" || name.EndsWith("W", StringComparison.Ordinal);
                    CollectionAssert.AreEqual(new byte[] { 6, 15, wide ? (byte)7 : (byte)4 }, reader.GetBlobBytes(field.Signature));
                    if (wide)
                        Assert.AreEqual(name != "DRAGINFOW", attributes.Any(a =>
                            ParameterHeaderTests.AttributeName(reader, a) == "ConstAttribute"), name + "." + fieldName);
                }
            }
        }

        [DataTestMethod]
        [DataRow("i686-pc-windows-msvc")]
        [DataRow("x86_64-pc-windows-msvc")]
        [DataRow("aarch64-pc-windows-msvc")]
        public void DoubleNull_ExplicitAndInferredFactsKeepTheirTargets(string target)
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape(@"
typedef _NullNull_terminated_ wchar_t* PZZWSTR;
typedef PZZWSTR NAMES;
PZZWSTR __stdcall Direct(void);
NAMES __stdcall Aliased(void);
typedef PZZWSTR (__stdcall *Callback)(PZZWSTR names, wchar_t* neighbor);
struct Record { _NullNull_terminated_ PZZWSTR direct; PZZWSTR names; NAMES alias; wchar_t* neighbor; };
", target, sal: true);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            string output = fixture.Emit();
            using var pe = new PEReader(File.OpenRead(output));
            var reader = pe.GetMetadataReader();
            foreach (string name in new[] { "Direct", "Aliased", "Callback" })
            {
                var method = name == "Callback" ? NativeTypedefHeaderTests.Type(reader, name).GetMethods()
                    .Select(reader.GetMethodDefinition).Single(m => reader.GetString(m.Name) == "Invoke") :
                    reader.MethodDefinitions.Select(reader.GetMethodDefinition).Single(m => reader.GetString(m.Name) == name);
                foreach (var parameter in method.GetParameters().Select(reader.GetParameter))
                    Assert.AreEqual(reader.GetString(parameter.Name) == "neighbor" ? 0 : 1,
                        parameter.GetCustomAttributes().Select(reader.GetCustomAttribute).Count(a =>
                            ParameterHeaderTests.AttributeName(reader, a) == "NullNullTerminatedAttribute"), name);
                Assert.IsFalse(method.GetCustomAttributes().Select(reader.GetCustomAttribute).Any(a =>
                    ParameterHeaderTests.AttributeName(reader, a) == "NullNullTerminatedAttribute"), name);
                var signature = reader.GetBlobReader(method.Signature);
                Assert.AreEqual(name == "Callback", signature.ReadSignatureHeader().IsInstance);
                Assert.AreEqual(name == "Callback" ? 2 : 0, signature.ReadCompressedInteger());
                for (int i = 0; i < (name == "Callback" ? 3 : 1); i++)
                {
                    Assert.AreEqual(SignatureTypeCode.Pointer, signature.ReadSignatureTypeCode(), name);
                    Assert.AreEqual(SignatureTypeCode.UInt16, signature.ReadSignatureTypeCode(), name);
                }
                Assert.AreEqual(0, signature.RemainingBytes);
                if (name == "Callback") AssertCallingConvention(reader, NativeTypedefHeaderTests.Type(reader, name), 1);
                else Assert.IsTrue(method.GetImport().Attributes.HasFlag(MethodImportAttributes.CallingConventionWinApi));
            }
            foreach (var field in NativeTypedefHeaderTests.Type(reader, "Record").GetFields().Select(reader.GetFieldDefinition))
            {
                Assert.AreEqual(reader.GetString(field.Name) == "neighbor" ? 0 : 1,
                    field.GetCustomAttributes().Select(reader.GetCustomAttribute).Count(a =>
                        ParameterHeaderTests.AttributeName(reader, a) == "NullNullTerminatedAttribute"));
                CollectionAssert.AreEqual(new byte[] { 6, 15, 7 }, reader.GetBlobBytes(field.Signature));
            }
        }

        [DataTestMethod]
        [DataRow("i686-pc-windows-msvc")]
        [DataRow("x86_64-pc-windows-msvc")]
        [DataRow("aarch64-pc-windows-msvc")]
        public void NamedCarriers_ResolveOnlyTheExactNativeTargetsAndDisappear(string target)
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            const string header = @"
enum Option { First = 1 };
struct Record { unsigned short field; unsigned short neighbor; };
struct __declspec(uuid(""64abea93-aac7-4f3b-a257-976deba89f04"")) IExample {
    virtual long __stdcall Value(_In_ const long* retained,
        _Out_writes_to_opt_(capacity, *written) long* buffer,
        unsigned long capacity, _Out_ unsigned long* written,
        /* [retval][out] */ _Out_ long* result) = 0;
    virtual long __stdcall Neighbor(_In_ const long* retained) = 0;
};
_Win32_AnnotateMethod_(IExample::Value, _Win32_PreserveResult_);
_Win32_AnnotateParameter_(IExample::Value, retained, _Win32_Retained_);
_Win32_AnnotateParameter_(IExample::Value, buffer, _Win32_ContainsInteriorPointers_);
_Win32_AnnotateField_(Record::field, _Win32_AssociatedEnum_(Option));
";
            var result = fixture.Scrape(header, target, sal: true);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            Console.WriteLine(File.ReadAllText(fixture.GeneratedSource));
            using var pe = new PEReader(File.OpenRead(fixture.Emit()));
            var reader = pe.GetMetadataReader();
            var method = reader.MethodDefinitions.Select(reader.GetMethodDefinition)
                .Single(m => reader.GetString(m.Name) == "Value");
            Assert.IsTrue(method.ImplAttributes.HasFlag(MethodImplAttributes.PreserveSig));
            var parameters = method.GetParameters().Select(reader.GetParameter).Where(p => p.SequenceNumber != 0).ToArray();
            ParameterHeaderTests.AssertAttribute(reader, parameters[0], "RetainedAttribute");
            ParameterHeaderTests.AssertAttribute(reader, parameters[0], "ConstAttribute");
            ParameterHeaderTests.AssertAttribute(reader, parameters[1], "ContainsInteriorPointersAttribute");
            AssertCount(reader, parameters[1], "NativeArrayInfoAttribute", "CountParamIndex", 2, shortValue: true);
            ParameterHeaderTests.AssertAttribute(reader, parameters[4], "RetValAttribute");
            CollectionAssert.AreEqual(new[] { ParameterAttributes.In, ParameterAttributes.Out | ParameterAttributes.Optional,
                ParameterAttributes.In, ParameterAttributes.Out, ParameterAttributes.Out }, parameters.Select(p => p.Attributes).ToArray());
            var neighbor = reader.MethodDefinitions.Select(reader.GetMethodDefinition)
                .Single(m => reader.GetString(m.Name) == "Neighbor");
            Assert.IsFalse(neighbor.ImplAttributes.HasFlag(MethodImplAttributes.PreserveSig));
            var fields = NativeTypedefHeaderTests.Type(reader, "Record").GetFields().Select(reader.GetFieldDefinition).ToArray();
            var association = reader.GetCustomAttribute(fields[0].GetCustomAttributes().Single());
            Assert.AreEqual("AssociatedEnumAttribute", ParameterHeaderTests.AttributeName(reader, association));
            var blob = reader.GetBlobReader(association.Value);
            Assert.AreEqual((ushort)1, blob.ReadUInt16());
            Assert.AreEqual("Option", blob.ReadSerializedString());
            Assert.AreEqual((ushort)0, blob.ReadUInt16());
            Assert.AreEqual(0, blob.RemainingBytes);
            Assert.AreEqual(0, fields[1].GetCustomAttributes().Count);
            Assert.IsFalse(reader.FieldDefinitions.Select(reader.GetFieldDefinition)
                .Any(f => reader.GetString(f.Name).StartsWith("_WIN32META_", StringComparison.Ordinal)));
            Assert.IsFalse(reader.CustomAttributes.Select(reader.GetCustomAttribute)
                .Any(a => ParameterHeaderTests.AttributeName(reader, a) is "NativeAnnotationAttribute" or "CppAttributeList"));
        }

        [DataTestMethod]
        [DataRow("i686-pc-windows-msvc")]
        [DataRow("x86_64-pc-windows-msvc")]
        [DataRow("aarch64-pc-windows-msvc")]
        public void MethodCarrier_PreservesExistingTypedProducerTransport(string target)
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape(@"
typedef void* RESOURCE;
int __stdcall Release(RESOURCE resource);
struct __declspec(uuid(""64abea93-aac7-4f3b-a257-976deba89f04"")) IExample {
    virtual RESOURCE __stdcall Create(void) = 0;
};
_Win32_AnnotateMethod_(IExample::Create, _Win32_RAIIFree_(Release, (RESOURCE)-1, 0));
", target, sal: true);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            using var pe = new PEReader(File.OpenRead(fixture.Emit()));
            var reader = pe.GetMetadataReader();
            var method = reader.MethodDefinitions.Select(reader.GetMethodDefinition)
                .Single(m => reader.GetString(m.Name) == "Create");
            var returned = method.GetParameters().Select(reader.GetParameter).Single();
            Assert.AreEqual(0, returned.SequenceNumber);
            var facts = returned.GetCustomAttributes().Select(reader.GetCustomAttribute).ToArray();
            var cleanup = facts.Single(a => ParameterHeaderTests.AttributeName(reader, a) == "RAIIFreeAttribute");
            var blob = reader.GetBlobReader(cleanup.Value);
            Assert.AreEqual((ushort)1, blob.ReadUInt16());
            Assert.AreEqual("Release", blob.ReadSerializedString());
            Assert.AreEqual((ushort)0, blob.ReadUInt16());
            Assert.AreEqual(0, blob.RemainingBytes);
            var sentinels = facts.Where(a => ParameterHeaderTests.AttributeName(reader, a) == "InvalidHandleValueAttribute")
                .Select(a =>
                {
                    var value = reader.GetBlobReader(a.Value);
                    Assert.AreEqual((ushort)1, value.ReadUInt16());
                    long sentinel = value.ReadInt64();
                    Assert.AreEqual((ushort)0, value.ReadUInt16());
                    Assert.AreEqual(0, value.RemainingBytes);
                    return sentinel;
                }).ToArray();
            CollectionAssert.AreEqual(new long[] { -1, 0 }, sentinels);
        }

        [TestMethod]
        public void OverloadedNamedCarrier_IsRejectedByNativeCompiler()
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape(@"
struct IExample { virtual long Value(long value) = 0; virtual long Value(long* value) = 0; };
_Win32_AnnotateMethod_(IExample::Value, _Win32_PreserveResult_);
", sal: true);
            Assert.AreNotEqual(0, result.ExitCode);
            StringAssert.Contains(result.Output, "input.h:");
            StringAssert.Contains(result.Output, "overloaded");
            Assert.IsFalse(File.Exists(fixture.GeneratedSource));
        }

        [DataTestMethod]
        [DataRow("_Win32_AnnotateParameter_(IExample::Value, missing, _Win32_Retained_);", "No native parameter")]
        [DataRow("_Win32_AnnotateMethod_(IExample::Value, _Win32_Retained_);", "parameter declaration")]
        [DataRow("_Win32_AnnotateField_(Record::field, _Win32_Retained_);", "parameter declaration")]
        [DataRow("_Win32_AnnotateMethod_(IExample::Value, _Win32_PreserveResult_);\n_Win32_AnnotateMethod_(IExample::Value, _Win32_PreserveResult_);", "Duplicate")]
        [DataRow("_Win32_AnnotateParameter_(IExample::Value, value, _Win32_Retval_);", "pointer parameter")]
        [DataRow("_Win32_AnnotateField_(Record::field, _Win32_AssociatedEnum_(Missing));", "existing native enum")]
        [DataRow("_Win32_AnnotateMethod_(IExample::Missing, _Win32_PreserveResult_);", "no member named")]
        [DataRow("_Win32_AnnotateField_(IExample::Value, _Win32_AssociatedEnum_(Option));", "non-static record field")]
        [DataRow("_Win32_AnnotateField_(Record::field, _Win32_AssociatedEnum_(Option));\n_Win32_AnnotateField_(Record::field, _Win32_AssociatedEnum_(Option));", "enum association")]
        public void InvalidNamedCarriers_AreSourceLocated(string carrier, string diagnostic)
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape("enum Option { First = 1 }; struct Record { long field; };\n" +
                "struct IExample { virtual long __stdcall Value(long value) = 0; };\n" + carrier, sal: true);
            Assert.AreNotEqual(0, result.ExitCode);
            StringAssert.Contains(result.Output, "input.h:");
            StringAssert.Contains(result.Output, diagnostic);
            Assert.IsFalse(File.Exists(fixture.GeneratedSource));
        }

        internal static string InterfaceDefinition(string text, string name) =>
            Regex.Match(text, @"MIDL_INTERFACE\(""[^""]+""\)\s*" + Regex.Escape(name) + @"\s*:[^{]+\{[\s\S]+?\n\s*\};").Value;

        internal static string SharedHeaders() => Path.Combine(LastErrorHeaderTests.RepositoryRoot(),
            "generation", "WinSDK", "RecompiledIdlHeaders", "shared");

        internal static void AssertCount(MetadataReader reader, Parameter parameter, string attribute, string field, int value, bool shortValue)
        {
            var fact = parameter.GetCustomAttributes().Select(reader.GetCustomAttribute)
                .Single(a => ParameterHeaderTests.AttributeName(reader, a) == attribute);
            var blob = reader.GetBlobReader(fact.Value);
            Assert.AreEqual((ushort)1, blob.ReadUInt16());
            Assert.AreEqual((ushort)1, blob.ReadUInt16());
            Assert.AreEqual((byte)0x53, blob.ReadByte());
            Assert.AreEqual(shortValue ? (byte)0x06 : (byte)0x08, blob.ReadByte());
            Assert.AreEqual(field, blob.ReadSerializedString());
            Assert.AreEqual(value, shortValue ? blob.ReadInt16() : blob.ReadInt32());
            Assert.AreEqual(0, blob.RemainingBytes);
        }
    }
}
