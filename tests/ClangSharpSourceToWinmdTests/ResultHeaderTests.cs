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
    public class ResultHeaderTests
    {
        [DataTestMethod]
        [DataRow("i686-pc-windows-msvc")]
        [DataRow("x86_64-pc-windows-msvc")]
        [DataRow("aarch64-pc-windows-msvc")]
        public void CallbackResult_IsOnlyAnInvokeFlagAndKeepsRealSignatureAndLpIndirection(string target)
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            string declarations = CallbackHeaderTests.ShippedDeclarations().Replace("\r\n", "\n").Replace("typedef\nVOID\n(CALLBACK",
                "_Win32_PreserveResult_\ntypedef\nVOID\n(CALLBACK", StringComparison.Ordinal);
            Assert.IsTrue(declarations.Contains("_Win32_PreserveResult_", StringComparison.Ordinal));
            declarations += "\ntypedef int (__cdecl *Neighbor)(int value);\n" +
                "void __stdcall Probe(LPWINHTTP_STATUS_CALLBACK address, Neighbor neighbor);";
            var result = fixture.Scrape(declarations, target, sal: true);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            using var pe = new PEReader(File.OpenRead(fixture.Emit()));
            var reader = pe.GetMetadataReader();
            var callback = NativeTypedefHeaderTests.Type(reader, "WINHTTP_STATUS_CALLBACK");
            var invoke = callback.GetMethods().Select(reader.GetMethodDefinition)
                .Single(method => reader.GetString(method.Name) == "Invoke");
            Assert.IsTrue(invoke.ImplAttributes.HasFlag(MethodImplAttributes.PreserveSig));
            Assert.IsFalse(reader.GetMethodDefinition(callback.GetMethods().First()).ImplAttributes.HasFlag(MethodImplAttributes.PreserveSig));
            Assert.IsFalse(NativeTypedefHeaderTests.Type(reader, "Neighbor").GetMethods().Select(reader.GetMethodDefinition)
                .Any(method => method.ImplAttributes.HasFlag(MethodImplAttributes.PreserveSig)));
            Assert.IsFalse(reader.CustomAttributes.Select(reader.GetCustomAttribute).Any(attribute =>
                ParameterHeaderTests.AttributeName(reader, attribute) is "PreserveSigAttribute" or "RetValAttribute" or "NativeAnnotationAttribute" or "CppAttributeList"));
            var signature = reader.GetBlobReader(invoke.Signature);
            signature.ReadSignatureHeader();
            Assert.AreEqual(5, signature.ReadCompressedInteger());
            foreach (var code in new[] { SignatureTypeCode.Void, SignatureTypeCode.Pointer, SignatureTypeCode.Void,
                SignatureTypeCode.UIntPtr, SignatureTypeCode.UInt32, SignatureTypeCode.Pointer, SignatureTypeCode.Void, SignatureTypeCode.UInt32 })
                Assert.AreEqual(code, signature.ReadSignatureTypeCode());
            Assert.AreEqual(0, signature.RemainingBytes);
            var convention = reader.GetBlobReader(callback.GetCustomAttributes().Select(reader.GetCustomAttribute)
                .Single(attribute => ParameterHeaderTests.AttributeName(reader, attribute) == "UnmanagedFunctionPointerAttribute").Value);
            Assert.AreEqual((ushort)1, convention.ReadUInt16());
            Assert.AreEqual(1, convention.ReadInt32(), "The real Windows callback remains Winapi.");
            Assert.AreEqual((ushort)0, convention.ReadUInt16());
            Assert.AreEqual(0, convention.RemainingBytes);
            foreach (var parameter in invoke.GetParameters().Select(reader.GetParameter))
                Assert.IsTrue(parameter.Attributes.HasFlag(ParameterAttributes.In), "Preserve actual IN SAL, not a blanket default.");
            signature = reader.GetBlobReader(reader.MethodDefinitions.Select(reader.GetMethodDefinition)
                .Single(method => reader.GetString(method.Name) == "Probe").Signature);
            signature.ReadSignatureHeader();
            Assert.AreEqual(2, signature.ReadCompressedInteger());
            Assert.AreEqual(SignatureTypeCode.Void, signature.ReadSignatureTypeCode());
            Assert.AreEqual(SignatureTypeCode.Pointer, signature.ReadSignatureTypeCode());
            NativeTypedefHeaderTests.AssertReference(reader, ref signature, "WINHTTP_STATUS_CALLBACK");
            NativeTypedefHeaderTests.AssertReference(reader, ref signature, "Neighbor");
            Assert.AreEqual(0, signature.RemainingBytes);
        }

        [DataTestMethod]
        [DataRow("i686-pc-windows-msvc", "c")]
        [DataRow("x86_64-pc-windows-msvc", "c")]
        [DataRow("aarch64-pc-windows-msvc", "c")]
        [DataRow("i686-pc-windows-msvc", "c++")]
        [DataRow("x86_64-pc-windows-msvc", "c++")]
        [DataRow("aarch64-pc-windows-msvc", "c++")]
        public void CallbackResultAndParameterFacts_KeepTypedPayloadsAndAbsence(string target, string language)
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            const string declaration = "_Win32_PreserveResult_ typedef long (__cdecl *ResultCallback)(" +
                "_In_ _Win32_Retained_ void* retained, _Out_writes_(2) _Win32_ContainsInteriorPointers_ void* buffer, int unspecified);";
            foreach (bool metadata in new[] { true, false })
            {
                var result = fixture.Scrape(declaration, target, sal: true, language: language, metadata: metadata);
                Assert.AreEqual(0, result.ExitCode, result.Output);
                using var pe = new PEReader(File.OpenRead(fixture.Emit()));
                var reader = pe.GetMetadataReader();
                var callback = NativeTypedefHeaderTests.Type(reader, "ResultCallback");
                var invoke = callback.GetMethods().Select(reader.GetMethodDefinition)
                    .Single(method => reader.GetString(method.Name) == "Invoke");
                Assert.AreEqual(metadata, invoke.ImplAttributes.HasFlag(MethodImplAttributes.PreserveSig));
                var signature = reader.GetBlobReader(invoke.Signature);
                signature.ReadSignatureHeader();
                Assert.AreEqual(3, signature.ReadCompressedInteger());
                foreach (var code in new[] { SignatureTypeCode.Int32, SignatureTypeCode.Pointer, SignatureTypeCode.Void,
                    SignatureTypeCode.Pointer, SignatureTypeCode.Void, SignatureTypeCode.Int32 })
                    Assert.AreEqual(code, signature.ReadSignatureTypeCode());
                Assert.AreEqual(0, signature.RemainingBytes);
                var allParameters = invoke.GetParameters().Select(reader.GetParameter).ToArray();
                Assert.IsFalse(allParameters.Any(parameter => parameter.Attributes.HasFlag(ParameterAttributes.Retval)));
                Assert.IsFalse(allParameters.SelectMany(parameter => parameter.GetCustomAttributes()).Select(reader.GetCustomAttribute)
                    .Any(attribute => ParameterHeaderTests.AttributeName(reader, attribute) == "RetValAttribute"));
                var parameters = allParameters.Where(parameter => parameter.SequenceNumber != 0).ToArray();
                Assert.AreEqual(3, parameters.Length, "No synthetic retval parameter is introduced.");
                Assert.AreEqual(ParameterAttributes.In, parameters[0].Attributes);
                Assert.AreEqual(ParameterAttributes.Out, parameters[1].Attributes);
                Assert.AreEqual(ParameterAttributes.In, parameters[2].Attributes, "Unspecified scalar SAL keeps the existing In default.");
                Assert.IsFalse(parameters[2].GetCustomAttributes().Select(reader.GetCustomAttribute).Any(attribute =>
                    ParameterHeaderTests.AttributeName(reader, attribute) is "RetainedAttribute" or "ContainsInteriorPointersAttribute" or "NativeArrayInfoAttribute"));
                var capacity = reader.GetBlobReader(parameters[1].GetCustomAttributes().Select(reader.GetCustomAttribute)
                    .Single(attribute => ParameterHeaderTests.AttributeName(reader, attribute) == "NativeArrayInfoAttribute").Value);
                Assert.AreEqual((ushort)1, capacity.ReadUInt16());
                Assert.AreEqual((ushort)1, capacity.ReadUInt16());
                Assert.AreEqual((byte)0x53, capacity.ReadByte());
                Assert.AreEqual((byte)0x08, capacity.ReadByte());
                Assert.AreEqual("CountConst", capacity.ReadSerializedString());
                Assert.AreEqual(2, capacity.ReadInt32());
                Assert.AreEqual(0, capacity.RemainingBytes);
                foreach (var pair in new[] { (0, "RetainedAttribute"), (1, "ContainsInteriorPointersAttribute") })
                {
                    var facts = parameters[pair.Item1].GetCustomAttributes().Select(reader.GetCustomAttribute)
                        .Where(attribute => ParameterHeaderTests.AttributeName(reader, attribute) == pair.Item2).ToArray();
                    Assert.AreEqual(metadata ? 1 : 0, facts.Length, pair.Item2);
                    if (metadata)
                    {
                        var blob = reader.GetBlobReader(facts[0].Value);
                        Assert.AreEqual((ushort)1, blob.ReadUInt16());
                        Assert.AreEqual((ushort)0, blob.ReadUInt16());
                        Assert.AreEqual(0, blob.RemainingBytes);
                    }
                }
                var convention = reader.GetBlobReader(callback.GetCustomAttributes().Select(reader.GetCustomAttribute)
                    .Single(attribute => ParameterHeaderTests.AttributeName(reader, attribute) == "UnmanagedFunctionPointerAttribute").Value);
                Assert.AreEqual((ushort)1, convention.ReadUInt16());
                Assert.AreEqual(2, convention.ReadInt32(), "Cdecl cannot become Winapi.");
                Assert.AreEqual((ushort)0, convention.ReadUInt16());
                Assert.AreEqual(0, convention.RemainingBytes);
            }
        }

        [DataTestMethod]
        [DataRow("i686-pc-windows-msvc")]
        [DataRow("x86_64-pc-windows-msvc")]
        [DataRow("aarch64-pc-windows-msvc")]
        public void ShippedFunction_HeaderLegacyBothAndNeither(string target)
        {
            string header = Owner("objbase.h");
            string declaration = Regex.Match(header, @"_Check_return_ WINOLEAPI  CoInitialize\([^;]+;").Value;
            Assert.IsFalse(string.IsNullOrEmpty(declaration));
            const string types = "#define WINOLEAPI __declspec(dllimport) HRESULT __stdcall\n" +
                "typedef long HRESULT;\ntypedef void* LPVOID;\n";
            using var fixture = new LastErrorHeaderTests.Fixture();
            byte[]? expected = null;
            foreach (var mode in new[] { (Header: false, Legacy: true), (Header: true, Legacy: false),
                (Header: true, Legacy: true), (Header: false, Legacy: false) })
            {
                var result = fixture.Scrape(types + (mode.Header ? "_Win32_PreserveResult_\n" : "") +
                    declaration, target, sal: true);
                Assert.AreEqual(0, result.ExitCode, result.Output);
                string output = fixture.Emit(mode.Legacy ? new Dictionary<string, string>
                    { ["CoInitialize"] = "[PreserveSig]" } : null);
                AssertResult(output, "CoInitialize", mode.Header || mode.Legacy);
                if (expected == null) expected = File.ReadAllBytes(output);
                if (mode.Header) CollectionAssert.AreEqual(expected, File.ReadAllBytes(output));
            }
        }

        [DataTestMethod]
        [DataRow("i686-pc-windows-msvc")]
        [DataRow("x86_64-pc-windows-msvc")]
        [DataRow("aarch64-pc-windows-msvc")]
        public void ShippedComMethod_PreservesOnlyAuthoredResult(string target)
        {
            string header = Owner("ObjIdlbase.h");
            string Method(string name)
            {
                string method = Regex.Match(header, @"virtual /\* \[local\] \*/ HRESULT STDMETHODCALLTYPE " +
                    name + @"\([\s\S]*?\) = 0;").Value;
                Assert.IsFalse(string.IsNullOrEmpty(method), name);
                return method;
            }
            const string prefix = "typedef long HRESULT; typedef unsigned long ULONG;\n" +
                "#define STDMETHODCALLTYPE __stdcall\n" +
                "struct __declspec(uuid(\"0c733a30-2a1c-11ce-ade5-00aa0044773d\")) ISequentialStream {\n";
            using var fixture = new LastErrorHeaderTests.Fixture();
            string read = Method("Read"), write = Method("Write");
            var result = fixture.Scrape(prefix + read + write + "};", target, sal: true);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            byte[] expected = File.ReadAllBytes(fixture.Emit(new Dictionary<string, string>
                { ["ISequentialStream::Read"] = "[PreserveSig]" }));
            result = fixture.Scrape(prefix + "_Win32_PreserveResult_\n" + read + write + "};", target, sal: true);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            string output = fixture.Emit();
            AssertResult(output, "Read", true);
            AssertResult(output, "Write", false);
            CollectionAssert.AreEqual(expected, File.ReadAllBytes(output));
            CollectionAssert.AreEqual(expected, File.ReadAllBytes(fixture.Emit(new Dictionary<string, string>
                { ["ISequentialStream::Read"] = "[PreserveSig]" })));
        }

        [TestMethod]
        public void ResultAndNativeRetval_RemainIndependent()
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape(@"struct __declspec(uuid(""64abea93-aac7-4f3b-a257-976deba89f04"")) IExample {
_Win32_PreserveResult_ virtual int __stdcall Method(_Out_ _Win32_Retval_ int* value) = 0;
};", sal: true);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            string output = fixture.Emit();
            AssertResult(output, "Method", true);
            using var pe = new PEReader(File.OpenRead(output));
            var reader = pe.GetMetadataReader();
            var method = reader.MethodDefinitions.Select(reader.GetMethodDefinition)
                .Single(m => reader.GetString(m.Name) == "Method");
            ParameterHeaderTests.AssertAttribute(reader, reader.GetParameter(method.GetParameters().Single()), "RetValAttribute");
        }

        [DataTestMethod]
        [DataRow("Win32Metadata.PreserveResult()")]
        [DataRow("Win32Metadata.PreserveResult(true)")]
        [DataRow("Win32Metadata.PreserveResult=false")]
        public void MalformedResult_IsSourceLocated(string payload)
        {
            Reject("__attribute__((annotate(\"" + payload + "\"))) int __stdcall Example(void);");
        }

        [DataTestMethod]
        [DataRow("_Win32_PreserveResult_ typedef int Alias;")]
        [DataRow("typedef _Win32_PreserveResult_ int (__stdcall *Callback)(void);")]
        [DataRow("typedef int (__stdcall *Callback)(void); _Win32_PreserveResult_ typedef Callback Alias;")]
        [DataRow("struct _Win32_PreserveResult_ Value { int field; };")]
        [DataRow("enum _Win32_PreserveResult_ Value { One = 1 };")]
        [DataRow("struct Value { _Win32_PreserveResult_ int field; };")]
        [DataRow("int __stdcall Example(_Win32_PreserveResult_ int* value);")]
        [DataRow("int __stdcall _Win32_PreserveResult_ Example(void);")]
        [DataRow("int __stdcall Example(void) _Win32_PreserveResult_;")]
        [DataRow("_Win32_PreserveResult_ int Example(void) { return 0; }")]
        [DataRow("_Win32_PreserveResult_ _Win32_PreserveResult_ int __stdcall Example(void);")]
        [DataRow("__attribute__((annotate(\"Win32Metadata.PreserveResult\", 1))) int __stdcall Example(void);")]
        [DataRow("int __stdcall Example(void);\n_Win32_PreserveResult_ int __stdcall Example(void);")]
        [DataRow("struct Value { virtual int __stdcall _Win32_PreserveResult_ Method(void) = 0; };")]
        public void WrongSitesArgumentsDuplicatesAndLateDeclarations_Fail(string declaration) => Reject(declaration);

        [DataTestMethod]
        [DataRow("_Win32_Retained_ int __stdcall Example(void);")]
        [DataRow("_Win32_ContainsInteriorPointers_ int __stdcall Example(void);")]
        [DataRow("struct Value { _Win32_Retained_ int* field; };")]
        [DataRow("struct Value { _Win32_ContainsInteriorPointers_ int* field; };")]
        [DataRow("int __stdcall Example(_Win32_Retained_ _Win32_Retained_ int* value);")]
        [DataRow("int __stdcall Example(_Out_writes_(2) _Win32_ContainsInteriorPointers_ _Win32_ContainsInteriorPointers_ int* value);")]
        [DataRow("int __stdcall Example(__attribute__((annotate(\"Win32Metadata.Retained=true\"))) int* value);")]
        [DataRow("int __stdcall Example(__attribute__((annotate(\"Win32Metadata.ContainsInteriorPointers()\"))) int* value);")]
        public void LifetimeMarkers_KeepStrictPlacementAndValuelessContracts(string declaration) => Reject(declaration);

        [DataTestMethod]
        [DataRow("i686-pc-windows-msvc")]
        [DataRow("x86_64-pc-windows-msvc")]
        [DataRow("aarch64-pc-windows-msvc")]
        public void NativeResultPrefix_KeepsTheFirstSdkRetvalParameter(string target)
        {
            string definition = AudioComOutputHeaderTests.Definition(Owner("Iads.h"), "IADsPropertyList");
            Match declaration = Regex.Match(definition, @"virtual[^;]*?\bNext\s*\([^;]+;");
            Assert.IsTrue(declaration.Success);
            byte[]? signature = null;
            foreach (bool preserveResult in new[] { false, true })
            {
                using var fixture = new LastErrorHeaderTests.Fixture();
                string native = (preserveResult ? "_Win32_PreserveResult_ " : "") + declaration.Value;
                var result = fixture.Scrape("#define STDMETHODCALLTYPE __stdcall\n#include <rpcsal.h>\n" +
                    "typedef long HRESULT; struct VARIANT { int value; };\n" +
                    "struct __declspec(uuid(\"c6f602b6-8f69-11d0-8528-00c04fd8d503\")) IADsPropertyList {\n" +
                    native + "\n};", target, sal: true,
                    extraSettings: "--include-directory\n" + MidlHeaderTests.SharedHeaders() + "\n");
                Assert.AreEqual(0, result.ExitCode, result.Output);
                using var pe = new PEReader(File.OpenRead(fixture.Emit()));
                var reader = pe.GetMetadataReader();
                var method = NativeTypedefHeaderTests.Type(reader, "IADsPropertyList").GetMethods()
                    .Select(reader.GetMethodDefinition).Single(m => reader.GetString(m.Name) == "Next");
                if (signature == null) signature = reader.GetBlobBytes(method.Signature);
                else CollectionAssert.AreEqual(signature, reader.GetBlobBytes(method.Signature));
                Assert.AreEqual(preserveResult, method.ImplAttributes.HasFlag(MethodImplAttributes.PreserveSig));
                var parameter = method.GetParameters().Select(reader.GetParameter).Single(p => p.SequenceNumber == 1);
                Assert.AreEqual("pVariant", reader.GetString(parameter.Name));
                Assert.IsTrue(parameter.Attributes.HasFlag(ParameterAttributes.Out));
                ParameterHeaderTests.AssertAttribute(reader, parameter, "RetValAttribute");
            }
        }

        [TestMethod]
        public void CoreLifetimeInventory_IsExhaustedButLegacyResultFactsRemain()
        {
            string root = LastErrorHeaderTests.RepositoryRoot();
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (string owner in new[] { "winhttp.h", "errhandlingapi.h", "handleapi.h",
                "combaseapi.h", "objbase.h", "ObjIdl.h", "ObjIdlbase.h" })
            {
                string header = Owner(owner);
                Assert.IsFalse(header.Contains("_Win32_PreserveResult_", StringComparison.Ordinal), owner);
                foreach (Match match in Regex.Matches(header, @"\b(\w+)\s*\("))
                    names.Add(match.Groups[1].Value);
                foreach (Match match in Regex.Matches(header, @"\b(I\w+)\s*:"))
                    names.Add(match.Groups[1].Value);
            }
            foreach (string sidecar in new[] { "emitter.settings.rsp", "scraper.settings.rsp",
                "Partitions/WinHttp/settings.rsp", "Partitions/Foundation/settings.rsp", "Partitions/Com/settings.rsp" })
            {
                string content = File.ReadAllText(Path.Combine(root, "generation", "WinSDK",
                    sidecar.Replace('/', Path.DirectorySeparatorChar)));
                Assert.IsFalse(content.Contains("PreserveSig", StringComparison.Ordinal), sidecar);
                Assert.IsFalse(content.Contains("PreserveResult", StringComparison.Ordinal), sidecar);
                foreach (string line in content.Split('\n').Where(line => line.Contains("[Retained]") ||
                    line.Contains("[ContainsInteriorPointers]")))
                {
                    string selector = line.Split('=')[0];
                    Assert.IsFalse(selector.Contains('*'), "A wildcard must not silently resupply a retired marker: " + line);
                    Assert.IsFalse(names.Contains(selector.Split(new[] { "::" }, StringSplitOptions.None)[0]), line);
                }
            }
            Assert.AreEqual(1, Regex.Matches(Owner("winhttp.h"), "_Win32_ContainsInteriorPointers_").Count);
            Assert.AreEqual(2, Regex.Matches(Owner("fileapi.h"), "_Win32_Retained_").Count);
            string emitter = File.ReadAllText(Path.Combine(root, "generation", "WinSDK", "emitter.settings.rsp"));
            foreach (string selector in new[] { "IEnumUnknown::Next", "IEnumString::Next", "IEnumString::Skip",
                "ISequentialStream::Read", "ISequentialStream::Write", "IEnumMoniker::Next", "IEnumMoniker::Skip",
                "IPersistStream::IsDirty", "IMoniker::IsEqual", "IPersistFile::IsDirty", "IPersistStorage::IsDirty",
                "IEnumFORMATETC::Next", "IDataObject::QueryGetData", "IDataObject::GetCanonicalFormatEtc",
                "CoInitialize", "CoInitializeEx", "CoGetTreatAsClass", "IEnumVARIANT::Next", "IEnumVARIANT::Skip" })
                StringAssert.Contains(emitter, selector + "=[CanReturnMultipleSuccessValues]");
            StringAssert.Contains(emitter, "IUnknown::QueryInterface=[CanReturnErrorsAsSuccess]");
        }

        [DataTestMethod]
        [DataRow("CanReturnMultipleSuccessValues")]
        [DataRow("CanReturnErrorsAsSuccess")]
        public void LegacyResultAttributes_AreNotEquivalentToPreserveSigAndMustNotBeDropped(string legacyName)
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            const string declaration = "int __stdcall Example(void);";
            var remaps = new Dictionary<string, string> { ["Example"] = "[" + legacyName + "]" };
            var result = fixture.Scrape(declaration, sal: true);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            string output = fixture.Emit(remaps);
            byte[] legacy = File.ReadAllBytes(output);
            AssertShape(false, legacyName + "Attribute");
            result = fixture.Scrape("_Win32_PreserveResult_\n" + declaration, sal: true);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            output = fixture.Emit();
            Assert.IsFalse(legacy.SequenceEqual(File.ReadAllBytes(output)),
                "Replacing a legacy custom attribute with PreserveSig is not an exact metadata migration.");
            AssertShape(true);
            fixture.Emit(remaps);
            AssertShape(true, legacyName + "Attribute");

            void AssertShape(bool preserveSig, params string[] expectedAttributes)
            {
                using var pe = new PEReader(File.OpenRead(output));
                var reader = pe.GetMetadataReader();
                var method = reader.MethodDefinitions.Select(reader.GetMethodDefinition)
                    .Single(m => reader.GetString(m.Name) == "Example");
                Assert.AreEqual(preserveSig, method.ImplAttributes.HasFlag(MethodImplAttributes.PreserveSig));
                var names = method.GetCustomAttributes().Select(reader.GetCustomAttribute)
                    .Select(attribute => ParameterHeaderTests.AttributeName(reader, attribute)).ToArray();
                CollectionAssert.AreEqual(expectedAttributes, names);
            }
        }

        [DataTestMethod]
        [DataRow("c")]
        [DataRow("c++")]
        public void RedeclarationsAndOrdinaryBuilds_KeepAbsenceAndOneResult(string language)
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            const string declaration = "#pragma once\n_Win32_PreserveResult_ int __stdcall Example(void);\n" +
                "int __stdcall Example(void);";
            foreach (bool metadata in new[] { false, true })
            {
                var result = fixture.Scrape(declaration, metadata: metadata, language: language,
                    sal: true, repeatInclude: true, transitive: true);
                Assert.AreEqual(0, result.ExitCode, result.Output);
                AssertResult(fixture.Emit(), "Example", metadata);
            }
        }

        internal static void AssertResult(string output, string name, bool preserved)
        {
            using var pe = new PEReader(File.OpenRead(output));
            var reader = pe.GetMetadataReader();
            var method = reader.MethodDefinitions.Select(reader.GetMethodDefinition)
                .Single(m => reader.GetString(m.Name) == name);
            Assert.AreEqual(preserved, method.ImplAttributes.HasFlag(MethodImplAttributes.PreserveSig), name);
            Assert.AreEqual(0, method.GetCustomAttributes().Count, "PreserveSig is an implementation flag, not a custom attribute.");
            var signature = reader.GetBlobReader(method.Signature);
            signature.ReadSignatureHeader();
            signature.ReadCompressedInteger();
            Assert.AreEqual(SignatureTypeCode.Int32, signature.ReadSignatureTypeCode(), "Native HRESULT remains intact.");
        }

        private static string Owner(string name) => File.ReadAllText(Path.Combine(LastErrorHeaderTests.RepositoryRoot(),
            "generation", "WinSDK", "RecompiledIdlHeaders", "um", name));

        private static void Reject(string declaration)
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape(declaration, sal: true);
            Assert.AreNotEqual(0, result.ExitCode, result.Output);
            StringAssert.Contains(result.Output, "input.h:");
            Assert.IsFalse(File.Exists(fixture.GeneratedSource));
        }
    }
}
