using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ClangSharpSourceToWinmdTests
{
    [TestClass]
    public class ComOutputHeaderTests
    {
        [DataTestMethod]
        [DataRow("i686-pc-windows-msvc")]
        [DataRow("x86_64-pc-windows-msvc")]
        [DataRow("aarch64-pc-windows-msvc")]
        public void NativeSalVariants_DoNotInferComFromNamesIidsOrBorrowedPointers(string target)
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape(@"
int __stdcall Variants(
    _COM_Outptr_ void** required,
    _COM_Outptr_result_maybenull_ void** nullableResult,
    _COM_Outptr_opt_ void** optionalStorage,
    _COM_Outptr_opt_result_maybenull_ void** optionalBoth,
    _COM_Outptr_ void*** deep,
    _Outptr_ void** ppvObject,
    _In_ const void* riid,
    _In_ void** borrowed,
    void** unmarked);
_COM_Outptr_ void** __stdcall WrongSite(void);
", target, sal: true);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            using var pe = new PEReader(File.OpenRead(fixture.Emit()));
            var reader = pe.GetMetadataReader();
            var method = reader.MethodDefinitions.Select(reader.GetMethodDefinition)
                .Single(m => reader.GetString(m.Name) == "Variants");
            var parameters = method.GetParameters().Select(reader.GetParameter).ToArray();
            for (int i = 0; i < parameters.Length; i++)
            {
                if (i < 5) ParameterHeaderTests.AssertAttribute(reader, parameters[i], "ComOutPtrAttribute");
                else Assert.IsFalse(parameters[i].GetCustomAttributes().Select(reader.GetCustomAttribute)
                    .Any(a => ParameterHeaderTests.AttributeName(reader, a) == "ComOutPtrAttribute"));
            }
            CollectionAssert.AreEqual(new[] { ParameterAttributes.Out, ParameterAttributes.Out,
                ParameterAttributes.Out | ParameterAttributes.Optional, ParameterAttributes.Out | ParameterAttributes.Optional,
                ParameterAttributes.Out, ParameterAttributes.Out, ParameterAttributes.In, ParameterAttributes.In,
                ParameterAttributes.In | ParameterAttributes.Out }, parameters.Select(p => p.Attributes).ToArray());
            var signature = reader.GetBlobReader(method.Signature);
            signature.ReadSignatureHeader();
            Assert.AreEqual(9, signature.ReadCompressedInteger());
            Assert.AreEqual(SignatureTypeCode.Int32, signature.ReadSignatureTypeCode());
            for (int i = 0; i < 9; i++)
            {
                for (int depth = 0; depth < (i == 4 ? 3 : i == 6 ? 1 : 2); depth++)
                    Assert.AreEqual(SignatureTypeCode.Pointer, signature.ReadSignatureTypeCode());
                Assert.AreEqual(SignatureTypeCode.Void, signature.ReadSignatureTypeCode());
            }
            Assert.AreEqual(0, signature.RemainingBytes);
            var wrong = reader.MethodDefinitions.Select(reader.GetMethodDefinition)
                .Single(m => reader.GetString(m.Name) == "WrongSite");
            Assert.IsFalse(wrong.GetParameters().Select(reader.GetParameter).SelectMany(p => p.GetCustomAttributes())
                .Select(reader.GetCustomAttribute).Any(a => ParameterHeaderTests.AttributeName(reader, a) == "ComOutPtrAttribute"));
        }

        [TestMethod]
        public void NativeSalComposition_PreservesExplicitInputAndMatchingLegacyDeduplicates()
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape("int __stdcall Example(_In_ _COM_Outptr_ void** value);", sal: true);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            byte[] expected = File.ReadAllBytes(fixture.Emit());
            using (var pe = new PEReader(File.OpenRead(fixture.Emit(
                new Dictionary<string, string> { ["Example::value"] = "[ComOutPtr]" }))))
            {
                var reader = pe.GetMetadataReader();
                var parameter = reader.GetParameter(reader.MethodDefinitions.Select(reader.GetMethodDefinition)
                    .Single(m => reader.GetString(m.Name) == "Example").GetParameters().Single());
                Assert.AreEqual(ParameterAttributes.In | ParameterAttributes.Out, parameter.Attributes);
                ParameterHeaderTests.AssertAttribute(reader, parameter, "ComOutPtrAttribute");
            }
            CollectionAssert.AreEqual(expected, File.ReadAllBytes(fixture.Emit()));
        }

        [TestMethod]
        public void MalformedNativeSal_IsACompilerFailureNotAnInventedOwnedFact()
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape("int __stdcall Example(_COM_Outptr_(unexpected) void** value);", sal: true);
            Assert.AreNotEqual(0, result.ExitCode, result.Output);
            StringAssert.Contains(result.Output, "input.h:");
            Assert.IsFalse(File.Exists(fixture.GeneratedSource));
        }
    }
}
