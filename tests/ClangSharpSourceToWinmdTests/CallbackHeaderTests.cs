using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ClangSharpSourceToWinmdTests
{
    [TestClass]
    public class CallbackHeaderTests
    {
        private const string LegacySettings = "--exclude\nLPWINHTTP_STATUS_CALLBACK\n--remap\n" +
            "WINHTTP_STATUS_CALLBACK=WINHTTP_STATUS_CALLBACK\nLPWINHTTP_STATUS_CALLBACK=WINHTTP_STATUS_CALLBACK";

        [DataTestMethod]
        [DataRow("i686-pc-windows-msvc")]
        [DataRow("x86_64-pc-windows-msvc")]
        [DataRow("aarch64-pc-windows-msvc")]
        public void SameLevelCallbackArrays_KeepTheirQualifiedElementTypes(string target)
        {
            string header = File.ReadAllText(Path.Combine(LastErrorHeaderTests.RepositoryRoot(),
                "generation", "WinSDK", "RecompiledIdlHeaders", "um", "RtmV2.h"));
            string methods = Regex.Match(header, @"typedef struct _RTM_ENTITY_EXPORT_METHODS\s*\{[^}]+\}" +
                @"\s*RTM_ENTITY_EXPORT_METHODS, \*PRTM_ENTITY_EXPORT_METHODS;").Value;
            Assert.IsFalse(string.IsNullOrEmpty(methods));
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape(@"
typedef unsigned int UINT;
typedef void (__stdcall *_ENTITY_METHOD)(void* caller, void* callee, void* input, void* output);
typedef _ENTITY_METHOD RTM_ENTITY_EXPORT_METHOD, *PRTM_ENTITY_EXPORT_METHOD;
" + methods + @"
struct AddressControl { RTM_ENTITY_EXPORT_METHOD* Methods[2]; };
", target, sal: true);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            foreach (var buffer in CSharpSyntaxTree.ParseText(File.ReadAllText(fixture.GeneratedSource)).GetRoot()
                .DescendantNodes().OfType<StructDeclarationSyntax>()
                .Where(type => type.Identifier.ValueText == "_Methods_e__FixedBuffer"))
                Assert.IsFalse(buffer.DescendantNodes().OfType<TypeSyntax>()
                    .Any(type => type.ToString().Contains("_ENTITY_METHOD", StringComparison.Ordinal)));
            using var pe = new PEReader(File.OpenRead(fixture.Emit(requiredNamespaces: new Dictionary<string, string>
            {
                ["RTM_ENTITY_EXPORT_METHOD"] = "Public.Callbacks",
            })));
            var reader = pe.GetMetadataReader();
            foreach (string owner in new[] { "RTM_ENTITY_EXPORT_METHODS", "AddressControl" })
            {
                var field = NativeTypedefHeaderTests.Type(reader, owner).GetFields()
                    .Select(reader.GetFieldDefinition).Single(f => reader.GetString(f.Name) == "Methods");
                var signature = reader.GetBlobReader(field.Signature);
                signature.ReadSignatureHeader();
                Assert.AreEqual(SignatureTypeCode.Array, signature.ReadSignatureTypeCode());
                if (owner == "AddressControl") Assert.AreEqual(SignatureTypeCode.Pointer, signature.ReadSignatureTypeCode());
                NativeTypedefHeaderTests.AssertReference(reader, ref signature, "RTM_ENTITY_EXPORT_METHOD", "Public.Callbacks");
                Assert.AreEqual(1, signature.ReadCompressedInteger());
                Assert.AreEqual(1, signature.ReadCompressedInteger());
                Assert.AreEqual(owner == "AddressControl" ? 2 : 1, signature.ReadCompressedInteger());
                Assert.AreEqual(1, signature.ReadCompressedInteger());
                Assert.AreEqual(0, signature.ReadCompressedSignedInteger());
                Assert.AreEqual(0, signature.RemainingBytes);
            }
        }

        [DataTestMethod]
        [DataRow("i686-pc-windows-msvc")]
        [DataRow("x86_64-pc-windows-msvc")]
        [DataRow("aarch64-pc-windows-msvc")]
        public void TransitiveCallbackAlias_HonorsOpaquePointerAndPointerSizedRemaps(string target)
        {
            string header = File.ReadAllText(Path.Combine(LastErrorHeaderTests.RepositoryRoot(),
                "generation", "WinSDK", "RecompiledIdlHeaders", "um", "prsht.h"));
            string handle = Regex.Match(header, @"typedef struct _PSP \* HPROPSHEETPAGE;").Value;
            string callback = Regex.Match(header,
                @"typedef BOOL \(CALLBACK \*LPFNADDPROPSHEETPAGE\)\(HPROPSHEETPAGE, LPARAM\);").Value;
            Assert.IsFalse(string.IsNullOrEmpty(handle));
            Assert.IsFalse(string.IsNullOrEmpty(callback));
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape("typedef LPFNADDPROPSHEETPAGE LPFNSVADDPROPSHEETPAGE;", target, sal: true,
                includedHeader: "#define CALLBACK __stdcall\ntypedef int BOOL;\ntypedef __INTPTR_TYPE__ LPARAM;\n" +
                    "struct _PSP;\n" + handle + "\n" + callback,
                extraSettings: "--exclude\n_PSP\n--remap\n_PSP*=IntPtr\nLPARAM=IntPtr");
            Assert.AreEqual(0, result.ExitCode, result.Output);
            using var pe = new PEReader(File.OpenRead(fixture.Emit()));
            var reader = pe.GetMetadataReader();
            var type = NativeTypedefHeaderTests.Type(reader, "LPFNSVADDPROPSHEETPAGE");
            var invoke = type.GetMethods().Select(reader.GetMethodDefinition)
                .Single(method => reader.GetString(method.Name) == "Invoke");
            var signature = reader.GetBlobReader(invoke.Signature);
            signature.ReadSignatureHeader();
            Assert.AreEqual(2, signature.ReadCompressedInteger());
            Assert.AreEqual(SignatureTypeCode.Int32, signature.ReadSignatureTypeCode());
            Assert.AreEqual(SignatureTypeCode.IntPtr, signature.ReadSignatureTypeCode());
            Assert.AreEqual(SignatureTypeCode.IntPtr, signature.ReadSignatureTypeCode());
            Assert.AreEqual(0, signature.RemainingBytes);
            MidlHeaderTests.AssertCallingConvention(reader, type, 1);
        }

        [DataTestMethod]
        [DataRow("i686-pc-windows-msvc")]
        [DataRow("x86_64-pc-windows-msvc")]
        [DataRow("aarch64-pc-windows-msvc")]
        public void NativeFontAliases_KeepTheCompleteUnannotatedSignature(string target)
        {
            string header = File.ReadAllText(Path.Combine(LastErrorHeaderTests.RepositoryRoot(),
                "generation", "WinSDK", "RecompiledIdlHeaders", "um", "wingdi.h"));
            string declarations = "";
            foreach (string suffix in new[] { "A", "W" })
            {
                var definition = Regex.Match(header, @"typedef int \(CALLBACK\* OLDFONTENUMPROC" + suffix +
                    @"\)\(CONST LOGFONT" + suffix + @" \*, CONST TEXTMETRIC" + suffix + @" \*, DWORD, LPARAM\);");
                var alias = Regex.Match(header, @"typedef OLDFONTENUMPROC" + suffix + @"\s+FONTENUMPROC" + suffix + ";");
                Assert.IsTrue(definition.Success);
                Assert.IsTrue(alias.Success);
                declarations += definition.Value + "\n" + alias.Value + "\n";
            }
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape(@"
#define CALLBACK __stdcall
#define CONST const
typedef unsigned long DWORD;
typedef __INTPTR_TYPE__ LPARAM;
struct LOGFONTA { int value; };
struct LOGFONTW { int value; };
struct TEXTMETRICA { int value; };
struct TEXTMETRICW { int value; };
" + declarations + @"
typedef FONTENUMPROCA FONT_CHAIN;
typedef unsigned long long (__cdecl *ZERO_CALLBACK)(void);
typedef ZERO_CALLBACK ZERO_ALIAS;
void Use(FONTENUMPROCA first, FONTENUMPROCW second, FONT_CHAIN third, ZERO_ALIAS zero);
", target, sal: true);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            using var pe = new PEReader(File.OpenRead(fixture.Emit()));
            var reader = pe.GetMetadataReader();
            foreach (var pair in new[] {
                ("OLDFONTENUMPROCA", "FONTENUMPROCA", 4), ("OLDFONTENUMPROCW", "FONTENUMPROCW", 4),
                ("OLDFONTENUMPROCA", "FONT_CHAIN", 4), ("ZERO_CALLBACK", "ZERO_ALIAS", 0) })
            {
                var defining = NativeTypedefHeaderTests.Type(reader, pair.Item1).GetMethods()
                    .Select(reader.GetMethodDefinition).Single(m => reader.GetString(m.Name) == "Invoke");
                var alias = NativeTypedefHeaderTests.Type(reader, pair.Item2).GetMethods()
                    .Select(reader.GetMethodDefinition).Single(m => reader.GetString(m.Name) == "Invoke");
                var signature = reader.GetBlobReader(alias.Signature);
                signature.ReadSignatureHeader();
                Assert.AreEqual(pair.Item3, signature.ReadCompressedInteger(), pair.Item2);
                CollectionAssert.AreEqual(reader.GetBlobBytes(defining.Signature), reader.GetBlobBytes(alias.Signature), pair.Item2);
                CollectionAssert.AreEqual(defining.GetParameters().Select(reader.GetParameter).Select(p => p.Attributes).ToArray(),
                    alias.GetParameters().Select(reader.GetParameter).Select(p => p.Attributes).ToArray(), pair.Item2);
                MidlHeaderTests.AssertCallingConvention(reader, NativeTypedefHeaderTests.Type(reader, pair.Item2),
                    pair.Item1 == "ZERO_CALLBACK" ? 2 : 1);
            }
        }

        [DataTestMethod]
        [DataRow("i686-pc-windows-msvc")]
        [DataRow("x86_64-pc-windows-msvc")]
        [DataRow("aarch64-pc-windows-msvc")]
        public void SameLevelCallbackWithPointerAlias_KeepsItsQualifiedPublicTarget(string target)
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape(@"
typedef unsigned long (__stdcall *_EVENT_CALLBACK)(unsigned long eventType, void* context);
typedef _EVENT_CALLBACK RTM_EVENT_CALLBACK, *PRTM_EVENT_CALLBACK;
struct Holder { RTM_EVENT_CALLBACK value; PRTM_EVENT_CALLBACK address; RTM_EVENT_CALLBACK* aliasAddress; };
RTM_EVENT_CALLBACK Notify(RTM_EVENT_CALLBACK callback);
RTM_EVENT_CALLBACK* Address(RTM_EVENT_CALLBACK* callback);
", target, sal: true);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            using var pe = new PEReader(File.OpenRead(fixture.Emit(requiredNamespaces: new Dictionary<string, string>
            {
                ["RTM_EVENT_CALLBACK"] = "Public.Callbacks",
            })));
            var reader = pe.GetMetadataReader();
            var signature = reader.GetBlobReader(Method(reader, "Notify").Signature);
            signature.ReadSignatureHeader();
            Assert.AreEqual(1, signature.ReadCompressedInteger());
            NativeTypedefHeaderTests.AssertReference(reader, ref signature, "RTM_EVENT_CALLBACK", "Public.Callbacks");
            NativeTypedefHeaderTests.AssertReference(reader, ref signature, "RTM_EVENT_CALLBACK", "Public.Callbacks");
            Assert.AreEqual(0, signature.RemainingBytes);
            var callback = reader.TypeDefinitions.Select(reader.GetTypeDefinition).Single(t =>
                reader.GetString(t.Name) == "RTM_EVENT_CALLBACK" &&
                reader.GetString(t.Namespace) == "Public.Callbacks");
            var invoke = callback.GetMethods().Select(reader.GetMethodDefinition)
                .Single(m => reader.GetString(m.Name) == "Invoke");
            signature = reader.GetBlobReader(invoke.Signature);
            signature.ReadSignatureHeader();
            Assert.AreEqual(2, signature.ReadCompressedInteger());
            var field = reader.GetFieldDefinition(NativeTypedefHeaderTests.Type(reader, "Holder").GetFields()
                .Single(h => reader.GetString(reader.GetFieldDefinition(h).Name) == "address"));
            signature = reader.GetBlobReader(field.Signature);
            signature.ReadSignatureHeader();
            Assert.AreEqual(SignatureTypeCode.Pointer, signature.ReadSignatureTypeCode());
            NativeTypedefHeaderTests.AssertReference(reader, ref signature, "_EVENT_CALLBACK");
            Assert.AreEqual(0, signature.RemainingBytes);
            foreach (string fieldName in new[] { "value", "aliasAddress" })
            {
                field = reader.GetFieldDefinition(NativeTypedefHeaderTests.Type(reader, "Holder").GetFields()
                    .Single(h => reader.GetString(reader.GetFieldDefinition(h).Name) == fieldName));
                signature = reader.GetBlobReader(field.Signature);
                signature.ReadSignatureHeader();
                if (fieldName == "aliasAddress") Assert.AreEqual(SignatureTypeCode.Pointer, signature.ReadSignatureTypeCode());
                NativeTypedefHeaderTests.AssertReference(reader, ref signature, "RTM_EVENT_CALLBACK", "Public.Callbacks");
                Assert.AreEqual(0, signature.RemainingBytes);
            }
            signature = reader.GetBlobReader(Method(reader, "Address").Signature);
            signature.ReadSignatureHeader();
            Assert.AreEqual(1, signature.ReadCompressedInteger());
            for (int i = 0; i < 2; i++)
            {
                Assert.AreEqual(SignatureTypeCode.Pointer, signature.ReadSignatureTypeCode());
                NativeTypedefHeaderTests.AssertReference(reader, ref signature, "RTM_EVENT_CALLBACK", "Public.Callbacks");
            }
            Assert.AreEqual(0, signature.RemainingBytes);
        }

        [DataTestMethod]
        [DataRow("i686-pc-windows-msvc")]
        [DataRow("x86_64-pc-windows-msvc")]
        [DataRow("aarch64-pc-windows-msvc")]
        public void NativeRpcDispatchTable_PreservesTheAddressOfItsFunctionPointers(string target)
        {
            string sdk = Path.Combine(LastErrorHeaderTests.RepositoryRoot(), "generation", "WinSDK");
            string header = File.ReadAllText(Path.Combine(sdk, "RecompiledIdlHeaders", "shared", "rpcdcep.h"));
            string callback = Regex.Match(header,
                @"typedef\s+void\s+\(__RPC_STUB __RPC_FAR \* RPC_DISPATCH_FUNCTION\)\s*\([^;]+;").Value;
            string table = Regex.Match(header,
                @"typedef struct \{\s+unsigned int DispatchTableCount;[^}]+\} RPC_DISPATCH_TABLE, __RPC_FAR \* PRPC_DISPATCH_TABLE;").Value;
            Assert.IsFalse(string.IsNullOrEmpty(callback));
            Assert.IsFalse(string.IsNullOrEmpty(table));
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape(@"
#define __RPC_STUB __stdcall
#define __RPC_FAR
#define IN _In_
#define OUT _Out_
typedef __INTPTR_TYPE__ LONG_PTR;
typedef struct RPC_MESSAGE { void* Handle; } *PRPC_MESSAGE;
" + callback + "\n" + table, target, sal: true, nativeHeaderInference: false, extraSettings: WinSdkConfig(sdk));
            Assert.AreEqual(0, result.ExitCode, result.Output);
            using var pe = EmitWithWinSdkReductions(fixture, sdk);
            var reader = pe.GetMetadataReader();
            var field = NativeTypedefHeaderTests.Type(reader, "RPC_DISPATCH_TABLE").GetFields()
                .Select(reader.GetFieldDefinition).Single(f => reader.GetString(f.Name) == "DispatchTable");
            var signature = reader.GetBlobReader(field.Signature);
            signature.ReadSignatureHeader();
            Assert.AreEqual(SignatureTypeCode.Pointer, signature.ReadSignatureTypeCode());
            NativeTypedefHeaderTests.AssertReference(reader, ref signature, "RPC_DISPATCH_FUNCTION");
            Assert.AreEqual(0, signature.RemainingBytes);
        }

        [TestMethod]
        public void WinSdk_MsiSetExternalUIRecord_DistinguishesHandlerFromPreviousHandlerAddress()
        {
            string sdk = Path.Combine(LastErrorHeaderTests.RepositoryRoot(), "generation", "WinSDK");
            string header = File.ReadAllText(Path.Combine(sdk, "RecompiledIdlHeaders", "um", "Msi.h"));
            string callbacks = Slice(header, @"typedef int \(WINAPI \*INSTALLUI_HANDLER_RECORD\)[^;]+;\s*" +
                @"typedef INSTALLUI_HANDLER_RECORD\* PINSTALLUI_HANDLER_RECORD;");
            string setter = Slice(header, @"UINT WINAPI MsiSetExternalUIRecord\([^;]+;");
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape(@"
#define WINAPI __stdcall
typedef void* LPVOID;
typedef unsigned int UINT;
typedef unsigned long DWORD, MSIHANDLE;
" + callbacks + "\n" + setter, sal: true, nativeHeaderInference: false, extraSettings: WinSdkConfig(sdk));
            Assert.AreEqual(0, result.ExitCode, result.Output);
            using var pe = EmitWithWinSdkReductions(fixture, sdk);
            var reader = pe.GetMetadataReader();
            var method = Method(reader, "MsiSetExternalUIRecord");
            var signature = reader.GetBlobReader(method.Signature);
            signature.ReadSignatureHeader();
            Assert.AreEqual(4, signature.ReadCompressedInteger());
            Assert.AreEqual(SignatureTypeCode.UInt32, signature.ReadSignatureTypeCode());
            NativeTypedefHeaderTests.AssertReference(reader, ref signature, "INSTALLUI_HANDLER_RECORD");
            Assert.AreEqual(SignatureTypeCode.UInt32, signature.ReadSignatureTypeCode());
            AssertVoidPointer(ref signature);
            Assert.AreEqual(SignatureTypeCode.Pointer, signature.ReadSignatureTypeCode());
            NativeTypedefHeaderTests.AssertReference(reader, ref signature, "INSTALLUI_HANDLER_RECORD");
            Assert.AreEqual(0, signature.RemainingBytes);
            Assert.AreEqual(ParameterAttributes.Out | ParameterAttributes.Optional,
                method.GetParameters().Select(reader.GetParameter).Single(p => p.SequenceNumber == 4).Attributes);
        }

        [DataTestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void BareFunctionOutsideTraversal_DoesNotReduceItsExternalReference(bool pointerAlias)
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape("struct Slots { OutsideCallback* callback; };",
                includedHeader: "typedef int OutsideCallback(void* context);" +
                    (pointerAlias ? "typedef OutsideCallback* OutsideCallbackPointer;" : ""));
            Assert.AreEqual(0, result.ExitCode, result.Output);
            string[] discovered = fixture.DiscoveredRemaps.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            Assert.IsFalse(discovered.Any(line => line.StartsWith("REDUCE_PTR_LEVEL:", StringComparison.Ordinal)));
            Assert.IsFalse(discovered.Contains("OutsideCallback=OutsideCallbackPointer"));
            string generated = File.ReadAllText(fixture.GeneratedSource);
            var field = CSharpSyntaxTree.ParseText(generated).GetRoot().DescendantNodes()
                .OfType<FieldDeclarationSyntax>().Single();
            Assert.AreEqual("IntPtr", field.Declaration.Type.ToString());
            StringAssert.Contains(generated, "[NativeTypeName(\"OutsideCallback *\")]");
        }

        [DataTestMethod]
        [DataRow("i686-pc-windows-msvc")]
        [DataRow("x86_64-pc-windows-msvc")]
        [DataRow("aarch64-pc-windows-msvc")]
        public void BareIcuFunctionTypedef_AddressesKeepExactlyTheirNativePointerDepth(string target)
        {
            string sdk = Path.Combine(LastErrorHeaderTests.RepositoryRoot(), "generation", "WinSDK");
            string header = File.ReadAllText(Path.Combine(sdk, "RecompiledIdlHeaders", "um", "icu.h"));
            string declaration = Regex.Match(header,
                @"typedef UChar32 U_CALLCONV\s+UCharIteratorCurrent\(UCharIterator \*iter\);").Value;
            Assert.IsFalse(string.IsNullOrEmpty(declaration));
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape(@"
#define U_CALLCONV __cdecl
typedef int UChar32;
typedef struct UCharIterator { const void* context; } UCharIterator;
" + declaration + @"
typedef int (__cdecl *PointerCallback)(UCharIterator* iter);
struct Slots {
    UCharIteratorCurrent* current;
    UCharIteratorCurrent** address;
    PointerCallback* pointerAddress;
    void* unrelated;
};
void Use(UCharIteratorCurrent* current, UCharIteratorCurrent** address, PointerCallback* pointerAddress);
UCharIteratorCurrent* GetCurrent(void);
UCharIteratorCurrent** GetAddress(void);
", target, sal: true, nativeHeaderInference: false, extraSettings: WinSdkConfig(sdk));
            Assert.AreEqual(0, result.ExitCode, result.Output);
            using var pe = EmitWithWinSdkReductions(fixture, sdk);
            var reader = pe.GetMetadataReader();
            var slots = NativeTypedefHeaderTests.Type(reader, "Slots");
            foreach (var field in slots.GetFields().Select(reader.GetFieldDefinition))
            {
                string name = reader.GetString(field.Name);
                var signature = reader.GetBlobReader(field.Signature);
                signature.ReadSignatureHeader();
                if (name != "current") Assert.AreEqual(SignatureTypeCode.Pointer, signature.ReadSignatureTypeCode(), name);
                if (name == "unrelated") Assert.AreEqual(SignatureTypeCode.Void, signature.ReadSignatureTypeCode());
                else NativeTypedefHeaderTests.AssertReference(reader, ref signature,
                    name == "pointerAddress" ? "PointerCallback" : "UCharIteratorCurrent");
                Assert.AreEqual(0, signature.RemainingBytes);
            }
            foreach (string name in new[] { "GetCurrent", "GetAddress" })
            {
                var signature = reader.GetBlobReader(Method(reader, name).Signature);
                signature.ReadSignatureHeader();
                Assert.AreEqual(0, signature.ReadCompressedInteger());
                if (name == "GetAddress") Assert.AreEqual(SignatureTypeCode.Pointer, signature.ReadSignatureTypeCode());
                NativeTypedefHeaderTests.AssertReference(reader, ref signature, "UCharIteratorCurrent");
                Assert.AreEqual(0, signature.RemainingBytes);
            }
            var use = reader.GetBlobReader(Method(reader, "Use").Signature);
            use.ReadSignatureHeader();
            Assert.AreEqual(3, use.ReadCompressedInteger());
            Assert.AreEqual(SignatureTypeCode.Void, use.ReadSignatureTypeCode());
            NativeTypedefHeaderTests.AssertReference(reader, ref use, "UCharIteratorCurrent");
            Assert.AreEqual(SignatureTypeCode.Pointer, use.ReadSignatureTypeCode());
            NativeTypedefHeaderTests.AssertReference(reader, ref use, "UCharIteratorCurrent");
            Assert.AreEqual(SignatureTypeCode.Pointer, use.ReadSignatureTypeCode());
            NativeTypedefHeaderTests.AssertReference(reader, ref use, "PointerCallback");
            Assert.AreEqual(0, use.RemainingBytes);
        }

        [DataTestMethod]
        [DataRow("i686-pc-windows-msvc")]
        [DataRow("x86_64-pc-windows-msvc")]
        [DataRow("aarch64-pc-windows-msvc")]
        public void NativeTypedefSal_WldpCallbackParametersKeepTheirCompilerOwners(string target)
        {
            string sdk = Path.Combine(LastErrorHeaderTests.SdkPackagePath(), "c", "include", "10.0.28000.0", "um");
            string nativeTypedef = Regex.Match(File.ReadAllText(Path.Combine(sdk, "winnt.h")),
                @"typedef _NullNull_terminated_ WCHAR \*PZZWSTR;").Value;
            Assert.IsFalse(string.IsNullOrEmpty(nativeTypedef));
            string wldp = File.ReadAllText(Path.Combine(LastErrorHeaderTests.RepositoryRoot(),
                "generation", "WinSDK", "RecompiledIdlHeaders", "um", "wldp.h"));
            string header = @"
#define WINAPI __stdcall
typedef wchar_t WCHAR;
typedef const WCHAR* PCWSTR;
typedef __SIZE_TYPE__ SIZE_T;
typedef long HRESULT;
" + nativeTypedef + "\n";
            foreach (string name in new[] { "PWLDP_GETAPPLICATIONSETTINGSTRINGLIST_API", "PWLDP_GETAPPLICATIONSETTINGSTRINGSET_API" })
            {
                Match declaration = Regex.Match(wldp, @"typedef HRESULT\(WINAPI \*" + name + @"\)\([^;]+;");
                Assert.IsTrue(declaration.Success, name);
                header += declaration.Value + "\n";
            }
            Match function = Regex.Match(wldp, @"STDAPI\s+WldpGetApplicationSettingStringSet\([^;]+;");
            Assert.IsTrue(function.Success);
            header += function.Value + "\n";
            header += @"
typedef HRESULT (WINAPI *OtherCallback)(
    _In_ PCWSTR id, _In_ PCWSTR setting, _In_ SIZE_T dataCount,
    _Out_ SIZE_T* requiredCount, _Out_writes_to_opt_(dataCount, *requiredCount) WCHAR* result);
HRESULT WINAPI OtherFunction(
    _In_ PCWSTR id, _In_ PCWSTR setting, _In_ SIZE_T dataCount,
    _Out_ SIZE_T* requiredCount, _Out_writes_to_opt_(dataCount, *requiredCount) WCHAR* result);
";
            header = "#define STDAPI HRESULT WINAPI\n" + header;
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape(header, target, sal: true);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            string output = fixture.Emit();
            using var pe = new PEReader(File.OpenRead(output));
            var reader = pe.GetMetadataReader();
            foreach (string name in new[] { "PWLDP_GETAPPLICATIONSETTINGSTRINGLIST_API", "PWLDP_GETAPPLICATIONSETTINGSTRINGSET_API",
                "WldpGetApplicationSettingStringSet", "OtherCallback", "OtherFunction" })
            {
                bool callback = name.StartsWith("PWLDP_", StringComparison.Ordinal) || name == "OtherCallback";
                var method = callback ? NativeTypedefHeaderTests.Type(reader, name).GetMethods()
                    .Select(reader.GetMethodDefinition).Single(m => reader.GetString(m.Name) == "Invoke") :
                    Method(reader, name);
                var parameters = method.GetParameters().Select(reader.GetParameter).Where(p => p.SequenceNumber != 0).ToArray();
                CollectionAssert.AreEqual(new[] { "id", "setting", "dataCount", "requiredCount", "result" },
                    parameters.Select(p => reader.GetString(p.Name)).ToArray(), name);
                CollectionAssert.AreEqual(new[] { ParameterAttributes.In, ParameterAttributes.In, ParameterAttributes.In,
                    ParameterAttributes.Out, ParameterAttributes.Out | ParameterAttributes.Optional },
                    parameters.Select(p => p.Attributes).ToArray(), name);
                MidlHeaderTests.AssertCount(reader, parameters[4], "NativeArrayInfoAttribute", "CountParamIndex", 2, shortValue: true);
                foreach (var parameter in parameters.Take(2))
                    ParameterHeaderTests.AssertAttribute(reader, parameter, "ConstAttribute");
                bool terminated = name.StartsWith("PWLDP_", StringComparison.Ordinal) || name == "WldpGetApplicationSettingStringSet";
                Assert.AreEqual(terminated ? 1 : 0, parameters[4].GetCustomAttributes().Select(reader.GetCustomAttribute)
                    .Count(a => AttributeName(reader, a) == "NullNullTerminatedAttribute"), name);
                Assert.IsFalse(parameters.Take(4).SelectMany(p => p.GetCustomAttributes()).Select(reader.GetCustomAttribute)
                    .Any(a => AttributeName(reader, a) == "NullNullTerminatedAttribute"), name);
                CollectionAssert.AreEquivalent(terminated ?
                    new[] { "NativeArrayInfoAttribute", "NotNullTerminatedAttribute", "NullNullTerminatedAttribute" } :
                    new[] { "NativeArrayInfoAttribute" }, parameters[4].GetCustomAttributes().Select(reader.GetCustomAttribute)
                        .Select(a => AttributeName(reader, a)).ToArray(), name);
                var signature = reader.GetBlobReader(method.Signature);
                Assert.AreEqual(callback, signature.ReadSignatureHeader().IsInstance);
                Assert.AreEqual(5, signature.ReadCompressedInteger());
                foreach (var code in new[] { SignatureTypeCode.Int32, SignatureTypeCode.Pointer, SignatureTypeCode.UInt16,
                    SignatureTypeCode.Pointer, SignatureTypeCode.UInt16, SignatureTypeCode.UIntPtr,
                    SignatureTypeCode.Pointer, SignatureTypeCode.UIntPtr, SignatureTypeCode.Pointer, SignatureTypeCode.UInt16 })
                    Assert.AreEqual(code, signature.ReadSignatureTypeCode(), name);
                Assert.AreEqual(0, signature.RemainingBytes);
                if (callback) MidlHeaderTests.AssertCallingConvention(reader, NativeTypedefHeaderTests.Type(reader, name), 1);
                else Assert.IsTrue(method.GetImport().Attributes.HasFlag(MethodImportAttributes.CallingConventionWinApi));
                Console.WriteLine("FINAL_CALLBACK " + name + " signature=" + Convert.ToHexString(reader.GetBlobBytes(method.Signature)) +
                    " result=" + string.Join(",", parameters[4].GetCustomAttributes().Select(reader.GetCustomAttribute)
                        .Select(a => AttributeName(reader, a) + ":" + Convert.ToHexString(reader.GetBlobBytes(a.Value)))));
            }
            var declarations = CSharpSyntaxTree.ParseText(File.ReadAllText(fixture.GeneratedSource)).GetRoot()
                .DescendantNodes().OfType<DelegateDeclarationSyntax>().Where(d => d.Identifier.ValueText.StartsWith("PWLDP_", StringComparison.Ordinal));
            Assert.AreEqual(2, declarations.Count());
            foreach (var declaration in declarations)
            {
                var parameter = declaration.ParameterList.Parameters[4];
                var native = parameter.AttributeLists.SelectMany(list => list.Attributes).Single(a => a.Name.ToString() == "NativeTypeName");
                Assert.AreEqual("PZZWSTR", ((LiteralExpressionSyntax)native.ArgumentList!.Arguments.Single().Expression).Token.ValueText);
                Assert.AreEqual("ushort*", parameter.Type!.ToString());
                Assert.AreEqual("int", declaration.ReturnType.ToString());
                Assert.IsTrue(declaration.AttributeLists.Where(list => list.Target?.Identifier.ValueText == "return")
                    .SelectMany(list => list.Attributes).Any(a => a.ArgumentList?.Arguments.Single().ToString() == "\"HRESULT\""));
            }
        }

        [DataTestMethod]
        [DataRow("i686-pc-windows-msvc", "c++")]
        [DataRow("x86_64-pc-windows-msvc", "c++")]
        [DataRow("aarch64-pc-windows-msvc", "c++")]
        [DataRow("i686-pc-windows-msvc", "c")]
        [DataRow("x86_64-pc-windows-msvc", "c")]
        [DataRow("aarch64-pc-windows-msvc", "c")]
        public void NativeTypedefSal_AliasesAndFieldPrototypesKeepIndexedFacts(string target, string language)
        {
            const string header = @"
_NullNull_terminated_ typedef unsigned short* NAMES;
typedef NAMES SAME_NAMES;
typedef long (__stdcall *Callback)(unsigned long capacity,
    /* [retval][out] */ _Out_writes_opt_(capacity) SAME_NAMES result);
typedef Callback ALIAS;
typedef ALIAS SECOND_ALIAS;
typedef long (__cdecl PROTOTYPE)(unsigned long capacity,
    _Out_writes_opt_(capacity) NAMES result);
typedef PROTOTYPE* PROTOTYPE_POINTER;
typedef long (__stdcall *OtherCallback)(unsigned long capacity,
    _Out_writes_opt_(capacity) unsigned short* result);
typedef long (__stdcall *UnnamedCallback)(unsigned long capacity,
    _Out_writes_opt_(capacity) NAMES);
struct Slots {
    long (__cdecl *Direct)(unsigned long capacity, _Out_writes_opt_(capacity) SAME_NAMES result);
    Callback Named;
    ALIAS Alias;
    void* neighbor;
};
long __stdcall Use(SECOND_ALIAS callback, PROTOTYPE_POINTER prototype);
long __stdcall OtherFunction(unsigned long capacity, _Out_writes_opt_(capacity) unsigned short* result);
";
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape(header, target, sal: true, language: language);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            string output = fixture.Emit();
            using var pe = new PEReader(File.OpenRead(output));
            var reader = pe.GetMetadataReader();
            foreach (string name in new[] { "Callback", "ALIAS", "SECOND_ALIAS", "PROTOTYPE_POINTER", "OtherCallback",
                "UnnamedCallback", "Slots_Direct", "OtherFunction" })
            {
                bool callback = name != "OtherFunction";
                bool terminated = name != "OtherCallback" && name != "OtherFunction";
                bool retval = name is "Callback" or "ALIAS" or "SECOND_ALIAS";
                var method = callback ? NativeTypedefHeaderTests.Type(reader, name).GetMethods()
                    .Select(reader.GetMethodDefinition).Single(m => reader.GetString(m.Name) == "Invoke") : Method(reader, name);
                var parameters = method.GetParameters().Select(reader.GetParameter).Where(p => p.SequenceNumber != 0).ToArray();
                Assert.AreEqual(2, parameters.Length, name);
                Assert.AreEqual("capacity", reader.GetString(parameters[0].Name), name);
                if (name != "UnnamedCallback") Assert.AreEqual("result", reader.GetString(parameters[1].Name), name);
                Assert.AreEqual(ParameterAttributes.In, parameters[0].Attributes, name);
                Assert.AreEqual(ParameterAttributes.Out | ParameterAttributes.Optional, parameters[1].Attributes, name);
                MidlHeaderTests.AssertCount(reader, parameters[1], "NativeArrayInfoAttribute", "CountParamIndex", 0, shortValue: true);
                var facts = parameters[1].GetCustomAttributes().Select(reader.GetCustomAttribute).ToArray();
                CollectionAssert.AreEquivalent((terminated ? new[] { "NullNullTerminatedAttribute" } : Array.Empty<string>())
                    .Concat(retval ? new[] { "RetValAttribute" } : Array.Empty<string>())
                    .Append("NativeArrayInfoAttribute").ToArray(), facts.Select(a => AttributeName(reader, a)).ToArray(), name);
                Assert.AreEqual(0, parameters[0].GetCustomAttributes().Count, name);
                foreach (var fact in facts.Where(a => AttributeName(reader, a) != "NativeArrayInfoAttribute"))
                    CollectionAssert.AreEqual(new byte[] { 1, 0, 0, 0 }, reader.GetBlobBytes(fact.Value), name);
                var signature = reader.GetBlobReader(method.Signature);
                Assert.AreEqual(callback, signature.ReadSignatureHeader().IsInstance);
                Assert.AreEqual(2, signature.ReadCompressedInteger());
                foreach (var code in new[] { SignatureTypeCode.Int32, SignatureTypeCode.UInt32,
                    SignatureTypeCode.Pointer, SignatureTypeCode.UInt16 })
                    Assert.AreEqual(code, signature.ReadSignatureTypeCode(), name);
                Assert.AreEqual(0, signature.RemainingBytes);
                if (callback) MidlHeaderTests.AssertCallingConvention(reader, NativeTypedefHeaderTests.Type(reader, name),
                    name is "PROTOTYPE_POINTER" or "Slots_Direct" ? 2 : 1);
            }
            var slots = NativeTypedefHeaderTests.Type(reader, "Slots");
            Assert.AreEqual(TypeAttributes.SequentialLayout, slots.Attributes & TypeAttributes.LayoutMask);
            foreach (var field in slots.GetFields().Select(reader.GetFieldDefinition))
            {
                string name = reader.GetString(field.Name);
                var signature = reader.GetBlobReader(field.Signature);
                signature.ReadSignatureHeader();
                if (name == "neighbor") AssertVoidPointer(ref signature);
                else NativeTypedefHeaderTests.AssertReference(reader, ref signature,
                    name == "Direct" ? "Slots_Direct" : name == "Named" ? "Callback" : "ALIAS");
                Assert.AreEqual(0, signature.RemainingBytes);
            }
        }

        [DataTestMethod]
        [DataRow("i686-pc-windows-msvc")]
        [DataRow("x86_64-pc-windows-msvc")]
        [DataRow("aarch64-pc-windows-msvc")]
        public void NativeTypedefSal_ExcludedDefinitionKeepsAliasSignature(string target)
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape(@"
_NullNull_terminated_ typedef unsigned short* NAMES;
typedef long (__cdecl *Callback)(unsigned long capacity,
    /* [retval][out] */ _Out_writes_opt_(capacity) NAMES result);
typedef Callback ALIAS;
struct Holder { ALIAS value; };
", target, sal: true, extraSettings: "--exclude\nCallback");
            Assert.AreEqual(0, result.ExitCode, result.Output);
            string output = fixture.Emit();
            using var pe = new PEReader(File.OpenRead(output));
            var reader = pe.GetMetadataReader();
            Assert.IsFalse(reader.TypeDefinitions.Select(reader.GetTypeDefinition).Any(t => reader.GetString(t.Name) == "Callback"));
            var alias = NativeTypedefHeaderTests.Type(reader, "ALIAS");
            MidlHeaderTests.AssertCallingConvention(reader, alias, 2);
            var invoke = alias.GetMethods().Select(reader.GetMethodDefinition).Single(m => reader.GetString(m.Name) == "Invoke");
            var parameters = invoke.GetParameters().Select(reader.GetParameter).Where(p => p.SequenceNumber != 0).ToArray();
            CollectionAssert.AreEqual(new[] { "capacity", "result" }, parameters.Select(p => reader.GetString(p.Name)).ToArray());
            CollectionAssert.AreEqual(new[] { ParameterAttributes.In, ParameterAttributes.Out | ParameterAttributes.Optional },
                parameters.Select(p => p.Attributes).ToArray());
            MidlHeaderTests.AssertCount(reader, parameters[1], "NativeArrayInfoAttribute", "CountParamIndex", 0, shortValue: true);
            CollectionAssert.AreEquivalent(new[] { "NativeArrayInfoAttribute", "NullNullTerminatedAttribute", "RetValAttribute" },
                parameters[1].GetCustomAttributes().Select(reader.GetCustomAttribute).Select(a => AttributeName(reader, a)).ToArray());
            Assert.AreEqual(0, parameters[0].GetCustomAttributes().Count);
            var signature = reader.GetBlobReader(invoke.Signature);
            Assert.IsTrue(signature.ReadSignatureHeader().IsInstance);
            Assert.AreEqual(2, signature.ReadCompressedInteger());
            foreach (var code in new[] { SignatureTypeCode.Int32, SignatureTypeCode.UInt32,
                SignatureTypeCode.Pointer, SignatureTypeCode.UInt16 })
                Assert.AreEqual(code, signature.ReadSignatureTypeCode());
            Assert.AreEqual(0, signature.RemainingBytes);
            var field = reader.GetFieldDefinition(NativeTypedefHeaderTests.Type(reader, "Holder").GetFields().Single());
            signature = reader.GetBlobReader(field.Signature);
            signature.ReadSignatureHeader();
            NativeTypedefHeaderTests.AssertReference(reader, ref signature, "ALIAS");
            Assert.AreEqual(0, signature.RemainingBytes);
        }

        [TestMethod]
        public void NativeTypedefSal_ConflictingProjectedCallbacksAreRejected()
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape(@"
_NullNull_terminated_ typedef unsigned short* NAMES;
typedef long (__stdcall *First)(NAMES result);
typedef long (__stdcall *Second)(NAMES result);
", sal: true, extraSettings: "--remap\nFirst=Same\nSecond=Same");
            Assert.AreNotEqual(0, result.ExitCode);
            StringAssert.Contains(result.Output, "input.h:");
            StringAssert.Contains(result.Output, "Ambiguous projected callback name");
            Assert.IsFalse(File.Exists(fixture.GeneratedSource));
        }

        [DataTestMethod]
        [DataRow("i686-pc-windows-msvc", "c")]
        [DataRow("x86_64-pc-windows-msvc", "c")]
        [DataRow("aarch64-pc-windows-msvc", "c")]
        [DataRow("i686-pc-windows-msvc", "c++")]
        [DataRow("x86_64-pc-windows-msvc", "c++")]
        [DataRow("aarch64-pc-windows-msvc", "c++")]
        public void ShippedCallback_FinalWinmdKeepsSignatureConventionAndPointerDepth(
            string target, string language)
        {
            string header = ShippedDeclarations();
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape(header, target, language: language, sal: true, extraSettings: LegacySettings);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            byte[] legacy = File.ReadAllBytes(fixture.Emit());
            result = fixture.Scrape(header, target, language: language, sal: true);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            CollectionAssert.AreEqual(legacy, File.ReadAllBytes(fixture.Emit()), "Exact legacy-selector parity.");

            // The SDK does not use its LP alias in an API. Exercise that genuine
            // declaration separately without changing a shipped function signature.
            result = fixture.Scrape(header + "\nvoid __stdcall Probe(WINHTTP_STATUS_CALLBACK value, " +
                "LPWINHTTP_STATUS_CALLBACK address);", target, language: language, sal: true);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            using var pe = new PEReader(File.OpenRead(fixture.Emit()));
            var reader = pe.GetMetadataReader();
            var callbackHandle = reader.TypeDefinitions.Single(handle =>
                reader.GetString(reader.GetTypeDefinition(handle).Name) == "WINHTTP_STATUS_CALLBACK");
            var callback = reader.GetTypeDefinition(callbackHandle);
            Assert.IsFalse(reader.TypeDefinitions.Select(reader.GetTypeDefinition).Any(type =>
                reader.GetString(type.Name) == "LPWINHTTP_STATUS_CALLBACK"));
            var invoke = callback.GetMethods().Select(reader.GetMethodDefinition)
                .Single(method => reader.GetString(method.Name) == "Invoke");
            var signature = reader.GetBlobReader(invoke.Signature);
            signature.ReadSignatureHeader();
            Assert.AreEqual(5, signature.ReadCompressedInteger());
            Assert.AreEqual(SignatureTypeCode.Void, signature.ReadSignatureTypeCode());
            AssertVoidPointer(ref signature);
            Assert.AreEqual(SignatureTypeCode.UIntPtr, signature.ReadSignatureTypeCode(), "DWORD_PTR is pointer-sized.");
            Assert.AreEqual(SignatureTypeCode.UInt32, signature.ReadSignatureTypeCode());
            AssertVoidPointer(ref signature);
            Assert.AreEqual(SignatureTypeCode.UInt32, signature.ReadSignatureTypeCode());
            Assert.AreEqual(0, signature.RemainingBytes);
            var convention = reader.GetBlobReader(callback.GetCustomAttributes().Select(reader.GetCustomAttribute)
                .Single(attribute => AttributeName(reader, attribute) == "UnmanagedFunctionPointerAttribute").Value);
            Assert.AreEqual((ushort)1, convention.ReadUInt16());
            Assert.AreEqual(1, convention.ReadInt32(), "The existing emitter represents Windows StdCall as Winapi.");
            Assert.AreEqual((ushort)0, convention.ReadUInt16());
            Assert.AreEqual(0, convention.RemainingBytes);

            var setter = Method(reader, "WinHttpSetStatusCallback");
            Assert.IsTrue(setter.GetImport().Attributes.HasFlag(MethodImportAttributes.CallingConventionWinApi));
            signature = reader.GetBlobReader(setter.Signature);
            signature.ReadSignatureHeader();
            Assert.AreEqual(4, signature.ReadCompressedInteger());
            AssertCallback(ref signature, callbackHandle);
            AssertVoidPointer(ref signature);
            AssertCallback(ref signature, callbackHandle);
            Assert.AreEqual(SignatureTypeCode.UInt32, signature.ReadSignatureTypeCode());
            Assert.AreEqual(SignatureTypeCode.UIntPtr, signature.ReadSignatureTypeCode());
            Assert.AreEqual(0, signature.RemainingBytes);

            signature = reader.GetBlobReader(Method(reader, "Probe").Signature);
            signature.ReadSignatureHeader();
            Assert.AreEqual(2, signature.ReadCompressedInteger());
            Assert.AreEqual(SignatureTypeCode.Void, signature.ReadSignatureTypeCode());
            AssertCallback(ref signature, callbackHandle);
            Assert.AreEqual(SignatureTypeCode.Pointer, signature.ReadSignatureTypeCode());
            AssertCallback(ref signature, callbackHandle);
            Assert.AreEqual(0, signature.RemainingBytes);
        }

        [DataTestMethod]
        [DataRow("i686-pc-windows-msvc")]
        [DataRow("x86_64-pc-windows-msvc")]
        [DataRow("aarch64-pc-windows-msvc")]
        public void SameLevelAlias_UsesTheCompleteDefiningDelegate(string target)
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape("typedef int (__stdcall *CALLBACK)(unsigned short value);\n" +
                "typedef CALLBACK SAMECALLBACK;\nvoid __stdcall Example(CALLBACK value, SAMECALLBACK same);", target, sal: true,
                extraSettings: "--remap\nSAMECALLBACK=CALLBACK");
            Assert.AreEqual(0, result.ExitCode, result.Output);
            using var pe = new PEReader(File.OpenRead(fixture.Emit()));
            var reader = pe.GetMetadataReader();
            var callback = reader.TypeDefinitions.Single(handle =>
                reader.GetString(reader.GetTypeDefinition(handle).Name) == "CALLBACK");
            Assert.IsFalse(reader.TypeDefinitions.Select(reader.GetTypeDefinition).Any(type =>
                reader.GetString(type.Name) == "SAMECALLBACK"));
            var invoke = reader.GetTypeDefinition(callback).GetMethods().Select(reader.GetMethodDefinition)
                .Single(method => reader.GetString(method.Name) == "Invoke");
            var signature = reader.GetBlobReader(invoke.Signature);
            signature.ReadSignatureHeader();
            Assert.AreEqual(1, signature.ReadCompressedInteger());
            Assert.AreEqual(SignatureTypeCode.Int32, signature.ReadSignatureTypeCode());
            Assert.AreEqual(SignatureTypeCode.UInt16, signature.ReadSignatureTypeCode());
            Assert.AreEqual(0, signature.RemainingBytes);
            signature = reader.GetBlobReader(Method(reader, "Example").Signature);
            signature.ReadSignatureHeader();
            Assert.AreEqual(2, signature.ReadCompressedInteger());
            Assert.AreEqual(SignatureTypeCode.Void, signature.ReadSignatureTypeCode());
            AssertCallback(ref signature, callback);
            AssertCallback(ref signature, callback);
            Assert.AreEqual(0, signature.RemainingBytes);
        }

        [TestMethod]
        public void UnmigratedSameLevelAliases_KeepExistingConsumerNames()
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape(
                "typedef int (__stdcall *NAMEENUMPROCA)(char* name, long long context);\n" +
                "typedef int (__stdcall *NAMEENUMPROCW)(unsigned short* name, long long context);\n" +
                "typedef NAMEENUMPROCA DESKTOPENUMPROCA;\ntypedef NAMEENUMPROCW DESKTOPENUMPROCW;\n" +
                "typedef NAMEENUMPROCA WINSTAENUMPROCA;\ntypedef NAMEENUMPROCW WINSTAENUMPROCW;\n" +
                "void __stdcall EnumDesktopsA(DESKTOPENUMPROCA callback);\n" +
                "void __stdcall EnumDesktopsW(DESKTOPENUMPROCW callback);\n" +
                "void __stdcall EnumWindowStationsA(WINSTAENUMPROCA callback);\n" +
                "void __stdcall EnumWindowStationsW(WINSTAENUMPROCW callback);");
            Assert.AreEqual(0, result.ExitCode, result.Output);
            using var pe = new PEReader(File.OpenRead(fixture.Emit()));
            var reader = pe.GetMetadataReader();
            foreach (var pair in new[] {
                ("EnumDesktopsA", "DESKTOPENUMPROCA"), ("EnumDesktopsW", "DESKTOPENUMPROCW"),
                ("EnumWindowStationsA", "WINSTAENUMPROCA"), ("EnumWindowStationsW", "WINSTAENUMPROCW") })
            {
                var callback = reader.TypeDefinitions.Single(handle =>
                    reader.GetString(reader.GetTypeDefinition(handle).Name) == pair.Item2);
                var signature = reader.GetBlobReader(Method(reader, pair.Item1).Signature);
                signature.ReadSignatureHeader();
                Assert.AreEqual(1, signature.ReadCompressedInteger());
                Assert.AreEqual(SignatureTypeCode.Void, signature.ReadSignatureTypeCode());
                AssertCallback(ref signature, callback);
                Assert.AreEqual(0, signature.RemainingBytes);
            }
        }

        [TestMethod]
        public void SameLevelAlias_WithoutDirectUseOfDefiningCallback()
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape("typedef void* (__stdcall *PENCLAVE_ROUTINE)(void* parameter);\n" +
                "typedef PENCLAVE_ROUTINE LPENCLAVE_ROUTINE;\nvoid __stdcall CallEnclave(LPENCLAVE_ROUTINE routine);",
                extraSettings: "--remap\nLPENCLAVE_ROUTINE=PENCLAVE_ROUTINE");
            Assert.AreEqual(0, result.ExitCode, result.Output);
            using var pe = new PEReader(File.OpenRead(fixture.Emit()));
            var reader = pe.GetMetadataReader();
            Assert.IsTrue(reader.TypeDefinitions.Select(reader.GetTypeDefinition).Any(type =>
                reader.GetString(type.Name) == "PENCLAVE_ROUTINE"));
            Assert.IsFalse(fixture.DiscoveredRemaps.Contains("PENCLAVE_ROUTINE=PENCLAVE_ROUTINE"));
        }

        [DataTestMethod]
        [DataRow("i686-pc-windows-msvc")]
        [DataRow("x86_64-pc-windows-msvc")]
        [DataRow("aarch64-pc-windows-msvc")]
        public void TransitiveCallbackOwner_DoesNotRedirectToAnUnemittedDelegate(string target)
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape("void __stdcall CallEnclave(LPENCLAVE_ROUTINE routine);", target,
                includedHeader: "typedef void* (__stdcall *PENCLAVE_ROUTINE)(void* parameter);\n" +
                    "typedef PENCLAVE_ROUTINE LPENCLAVE_ROUTINE;");
            Assert.AreEqual(0, result.ExitCode, result.Output);
            using var pe = new PEReader(File.OpenRead(fixture.Emit()));
            var reader = pe.GetMetadataReader();
            Assert.IsFalse(reader.TypeDefinitions.Select(reader.GetTypeDefinition).Any(type =>
                reader.GetString(type.Name) == "PENCLAVE_ROUTINE"));
            var signature = reader.GetBlobReader(Method(reader, "CallEnclave").Signature);
            signature.ReadSignatureHeader();
            Assert.AreEqual(1, signature.ReadCompressedInteger());
            Assert.AreEqual(SignatureTypeCode.Void, signature.ReadSignatureTypeCode());
            Assert.AreEqual(SignatureTypeCode.IntPtr, signature.ReadSignatureTypeCode());
            Assert.AreEqual(0, signature.RemainingBytes);
        }

        [TestMethod]
        public void AliasStorage_IsPreservedInReturnFieldsAndAdditionalPointers()
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape("typedef int (__stdcall *CALLBACK)(unsigned short value);\n" +
                "typedef CALLBACK *LPCALLBACK;\nstruct State { LPCALLBACK address; };\n" +
                "LPCALLBACK __stdcall Example(LPCALLBACK* address);", sal: true);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            using var pe = new PEReader(File.OpenRead(fixture.Emit()));
            var reader = pe.GetMetadataReader();
            var callback = reader.TypeDefinitions.Single(handle =>
                reader.GetString(reader.GetTypeDefinition(handle).Name) == "CALLBACK");
            var signature = reader.GetBlobReader(Method(reader, "Example").Signature);
            signature.ReadSignatureHeader();
            Assert.AreEqual(1, signature.ReadCompressedInteger());
            Assert.AreEqual(SignatureTypeCode.Pointer, signature.ReadSignatureTypeCode());
            AssertCallback(ref signature, callback);
            Assert.AreEqual(SignatureTypeCode.Pointer, signature.ReadSignatureTypeCode());
            Assert.AreEqual(SignatureTypeCode.Pointer, signature.ReadSignatureTypeCode());
            AssertCallback(ref signature, callback);
            Assert.AreEqual(0, signature.RemainingBytes);
            var state = reader.TypeDefinitions.Select(reader.GetTypeDefinition)
                .Single(type => reader.GetString(type.Name) == "State");
            signature = reader.GetBlobReader(reader.GetFieldDefinition(state.GetFields().Single()).Signature);
            signature.ReadSignatureHeader();
            Assert.AreEqual(SignatureTypeCode.Pointer, signature.ReadSignatureTypeCode());
            AssertCallback(ref signature, callback);
            Assert.AreEqual(0, signature.RemainingBytes);
        }

        [DataTestMethod]
        [DataRow("--with-type\nLPWINHTTP_STATUS_CALLBACK=void*")]
        [DataRow("--with-type\nLPWINHTTP_STATUS_CALLBACK=WINHTTP_STATUS_CALLBACK")]
        public void ConflictingAliasStorage_IsNotSilentlyAccepted(string settings)
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape(ShippedDeclarations(), sal: true, extraSettings: settings);
            Assert.AreNotEqual(0, result.ExitCode);
            StringAssert.Contains(result.Output, "LPWINHTTP_STATUS_CALLBACK");
            StringAssert.Contains(result.Output, "conflicts with native storage");
            Assert.IsFalse(File.Exists(fixture.GeneratedSource));
        }

        [TestMethod]
        public void ConflictingAliasRemap_IsNotSilentlyAccepted()
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape(ShippedDeclarations(), sal: true,
                extraSettings: "--remap\nLPWINHTTP_STATUS_CALLBACK=Unrelated");
            Assert.AreNotEqual(0, result.ExitCode);
            StringAssert.Contains(result.Output, "conflicts with native callback");
            Assert.IsFalse(File.Exists(fixture.GeneratedSource));
        }

        [TestMethod]
        public void MatchingAliasStorage_IsByteIdentical()
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            string header = ShippedDeclarations() + "\nvoid __stdcall Probe(LPWINHTTP_STATUS_CALLBACK address);";
            var result = fixture.Scrape(header, sal: true);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            byte[] expected = File.ReadAllBytes(fixture.Emit());
            result = fixture.Scrape(header, sal: true,
                extraSettings: "--with-type\nLPWINHTTP_STATUS_CALLBACK=WINHTTP_STATUS_CALLBACK*");
            Assert.AreEqual(0, result.ExitCode, result.Output);
            CollectionAssert.AreEqual(expected, File.ReadAllBytes(fixture.Emit()));
        }

        [TestMethod]
        public void CdeclCallback_IsNotChangedToTheWindowsDefaultConvention()
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape("typedef int (__cdecl *CALLBACK)(int value);\n" +
                "typedef CALLBACK *LPCALLBACK;\nvoid __stdcall Example(LPCALLBACK address);", sal: true);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            using var pe = new PEReader(File.OpenRead(fixture.Emit()));
            var reader = pe.GetMetadataReader();
            var callback = reader.TypeDefinitions.Select(reader.GetTypeDefinition)
                .Single(type => reader.GetString(type.Name) == "CALLBACK");
            var convention = reader.GetBlobReader(callback.GetCustomAttributes().Select(reader.GetCustomAttribute)
                .Single(attribute => AttributeName(reader, attribute) == "UnmanagedFunctionPointerAttribute").Value);
            Assert.AreEqual((ushort)1, convention.ReadUInt16());
            Assert.AreEqual(2, convention.ReadInt32(), "Cdecl must not become Winapi.");
            Assert.AreEqual((ushort)0, convention.ReadUInt16());
            Assert.AreEqual(0, convention.RemainingBytes);
        }

        [DataTestMethod]
        [DataRow("_Win32_Retained_ typedef void (__stdcall *CALLBACK)(int value);", "parameter declaration")]
        [DataRow("__attribute__((annotate(\"Win32Metadata.AlsoUsableFor()\"))) typedef void (__stdcall *CALLBACK)(int value);", "Unknown or malformed")]
        [DataRow("typedef void (__stdcall *CALLBACK)(int value,);", "error:")]
        public void MalformedOrMisplacedNativeFacts_FailBeforeBindingGeneration(string header, string diagnostic)
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape(header, sal: true);
            Assert.AreNotEqual(0, result.ExitCode);
            StringAssert.Contains(result.Output, "input.h:");
            StringAssert.Contains(result.Output, diagnostic);
            Assert.IsFalse(File.Exists(fixture.GeneratedSource));
        }

        [DataTestMethod]
        [DataRow("x86", 4, "/TC")]
        [DataRow("x64", 8, "/TC")]
        [DataRow("arm64", 8, "/TC")]
        [DataRow("x86", 4, "/TP")]
        [DataRow("x64", 8, "/TP")]
        [DataRow("arm64", 8, "/TP")]
        public void NativeCompiler_CallbackPointerDepthAndOrdinaryBuildRemainUnchanged(string arch, int pointerSize, string language)
        {
            string directory = Path.Combine(Path.GetTempPath(), "callback-abi-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                string source = Path.Combine(directory, "abi.c");
                File.WriteAllText(source, "#define _In_\n" + ShippedDeclarations() + @"
typedef char PointerWidth[(sizeof(DWORD_PTR) == " + pointerSize + @") ? 1 : -1];
VOID CALLBACK Implementation(HINTERNET handle, DWORD_PTR context, DWORD status, LPVOID information, DWORD length) {}
WINHTTP_STATUS_CALLBACK callback = &Implementation;
LPWINHTTP_STATUS_CALLBACK address = &callback;
VOID CALLBACK Caller(void) { (*address)(0, 0, 0, 0, 0); }
");
                string script = ". " + Quote(Path.Combine(LastErrorHeaderTests.RepositoryRoot(), "scripts", "CommonUtils.ps1")) +
                    "; $compiler = Join-Path (Get-VcDirPath -Arch " + Quote(arch) + " -HostArch x64) 'cl.exe'; " +
                    "foreach ($mode in 'ordinary', 'metadata') { $arguments = @('/nologo', '/c', '/Brepro', '/WX', " +
                    Quote(language) + ", " + Quote(source) + ", " + Quote("/Fo" + Path.Combine(directory, "abi.obj")) +
                    "); if ($mode -eq 'metadata') { $arguments += '/DWIN32METADATA' }; & $compiler @arguments; " +
                    "if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }; Copy-Item -LiteralPath " +
                    Quote(Path.Combine(directory, "abi.obj")) + " -Destination (" + Quote(directory + "\\") + " + $mode + '.obj') }";
                var result = LastErrorHeaderTests.Run("pwsh", "-NoProfile", "-NonInteractive", "-Command", script);
                Assert.AreEqual(0, result.ExitCode, result.Output);
                byte[] ordinary = File.ReadAllBytes(Path.Combine(directory, "ordinary.obj"));
                Assert.AreEqual(arch == "x86" ? 0x14c : arch == "x64" ? 0x8664 : 0xaa64, BitConverter.ToUInt16(ordinary, 0));
                CollectionAssert.AreEqual(ordinary, File.ReadAllBytes(Path.Combine(directory, "metadata.obj")),
                    "Deterministic native objects are compared without timestamp or other masks.");
            }
            finally { Directory.Delete(directory, true); }
        }

        [TestMethod]
        public void ScalarTypedef_IsNotConflatedWithItsSeparateEnum()
        {
            string source = File.ReadAllText(Path.Combine(LastErrorHeaderTests.RepositoryRoot(),
                "generation", "WinSDK", "RecompiledIdlHeaders", "shared", "wtypes.h"));
            StringAssert.Contains(source, "typedef unsigned short VARTYPE;");
            StringAssert.Contains(source, "enum VARENUM");
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape("typedef unsigned short VARTYPE;\nenum VARENUM { VT_EMPTY = 0 };\n" +
                "VARTYPE __stdcall Example(VARTYPE value);", sal: true);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            using var pe = new PEReader(File.OpenRead(fixture.Emit()));
            var reader = pe.GetMetadataReader();
            Assert.IsFalse(reader.TypeDefinitions.Select(reader.GetTypeDefinition).Any(type =>
                reader.GetString(type.Name) == "VARTYPE"), "Scalar identity is an explicit unsupported boundary.");
            var signature = reader.GetBlobReader(Method(reader, "Example").Signature);
            signature.ReadSignatureHeader();
            Assert.AreEqual(1, signature.ReadCompressedInteger());
            Assert.AreEqual(SignatureTypeCode.UInt16, signature.ReadSignatureTypeCode());
            Assert.AreEqual(SignatureTypeCode.UInt16, signature.ReadSignatureTypeCode());
            Assert.AreEqual(0, signature.RemainingBytes);
            var enumType = reader.TypeDefinitions.Select(reader.GetTypeDefinition)
                .Single(type => reader.GetString(type.Name) == "VARENUM");
            var storage = enumType.GetFields().Select(reader.GetFieldDefinition)
                .Single(field => reader.GetString(field.Name) == "value__");
            signature = reader.GetBlobReader(storage.Signature);
            signature.ReadSignatureHeader();
            Assert.AreEqual(SignatureTypeCode.Int32, signature.ReadSignatureTypeCode());
        }

        internal static string ShippedDeclarations()
        {
            string root = LastErrorHeaderTests.RepositoryRoot();
            string path = Path.Combine(LastErrorHeaderTests.SdkPackagePath(), "c", "include", "10.0.28000.0", "um", "winhttp.h");
            string shipped = File.ReadAllText(path);
            string current = File.ReadAllText(Path.Combine(root, "generation", "WinSDK", "RecompiledIdlHeaders", "um", "winhttp.h"));
            string callback = Slice(shipped, @"typedef\s+VOID\s+\(CALLBACK \* WINHTTP_STATUS_CALLBACK\)[\s\S]*?typedef WINHTTP_STATUS_CALLBACK \* LPWINHTTP_STATUS_CALLBACK;");
            string setter = Slice(shipped, @"WINHTTPAPI\s+WINHTTP_STATUS_CALLBACK\s+WINAPI\s+WinHttpSetStatusCallback[\s\S]*?;");
            Assert.AreEqual(callback, Slice(current, @"typedef\s+VOID\s+\(CALLBACK \* WINHTTP_STATUS_CALLBACK\)[\s\S]*?typedef WINHTTP_STATUS_CALLBACK \* LPWINHTTP_STATUS_CALLBACK;"));
            Assert.AreEqual(setter, Slice(current, @"WINHTTPAPI\s+WINHTTP_STATUS_CALLBACK\s+WINAPI\s+WinHttpSetStatusCallback[\s\S]*?;"));
            return @"#define CALLBACK __stdcall
#define WINAPI __stdcall
#define WINHTTPAPI
#define IN _In_
#define OPTIONAL
typedef void VOID;
typedef void* HINTERNET;
typedef void* LPVOID;
typedef unsigned long DWORD;
#ifdef _WIN64
typedef unsigned long long DWORD_PTR;
#else
typedef unsigned long DWORD_PTR;
#endif
" + callback + "\n" + setter;
        }

        private static string WinSdkConfig(string sdk) => "--config\n" + string.Join("\n",
            MetadataTasks.RspReader.GetSettingsValues(Path.Combine(sdk, "scraper.settings.rsp"), "--config"));

        private static PEReader EmitWithWinSdkReductions(LastErrorHeaderTests.Fixture fixture, string sdk)
        {
            var reductions = fixture.DiscoveredRemaps.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Where(line => line.StartsWith("REDUCE_PTR_LEVEL:", StringComparison.Ordinal))
                .Select(line => line.Substring("REDUCE_PTR_LEVEL:".Length)).ToHashSet(StringComparer.Ordinal);
            reductions.UnionWith(MetadataTasks.RspReader.GetSettingsValues(
                Path.Combine(sdk, "emitter.settings.rsp"), "--reducePointerLevel"));
            return new PEReader(File.OpenRead(fixture.Emit(reducePointerLevels: reductions)));
        }

        private static string Slice(string source, string pattern)
        {
            var matches = Regex.Matches(source, pattern);
            Assert.AreEqual(1, matches.Count, pattern);
            return matches[0].Value;
        }

        private static string Quote(string value) => "'" + value.Replace("'", "''") + "'";

        private static MethodDefinition Method(MetadataReader reader, string name) =>
            reader.MethodDefinitions.Select(reader.GetMethodDefinition).Single(method => reader.GetString(method.Name) == name);

        private static void AssertVoidPointer(ref BlobReader signature)
        {
            Assert.AreEqual(SignatureTypeCode.Pointer, signature.ReadSignatureTypeCode());
            Assert.AreEqual(SignatureTypeCode.Void, signature.ReadSignatureTypeCode());
        }

        private static void AssertCallback(ref BlobReader signature, TypeDefinitionHandle callback)
        {
            Assert.AreEqual(SignatureTypeCode.TypeHandle, signature.ReadSignatureTypeCode());
            Assert.AreEqual(callback, signature.ReadTypeHandle());
        }

        private static string AttributeName(MetadataReader reader, CustomAttribute attribute)
        {
            var parent = attribute.Constructor.Kind == HandleKind.MethodDefinition ?
                (EntityHandle)reader.GetMethodDefinition((MethodDefinitionHandle)attribute.Constructor).GetDeclaringType() :
                reader.GetMemberReference((MemberReferenceHandle)attribute.Constructor).Parent;
            return parent.Kind == HandleKind.TypeDefinition ?
                reader.GetString(reader.GetTypeDefinition((TypeDefinitionHandle)parent).Name) :
                reader.GetString(reader.GetTypeReference((TypeReferenceHandle)parent).Name);
        }
    }
}
