using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.RegularExpressions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ClangSharpSourceToWinmdTests
{
    [TestClass]
    public class DirectXComOutputHeaderTests
    {
        private const string RetvalBoundary = "IPresentationManager::GetPresentRetiringFence::fence";

        [DataTestMethod]
        [DataRow("i686-pc-windows-msvc")]
        [DataRow("x86_64-pc-windows-msvc")]
        [DataRow("aarch64-pc-windows-msvc")]
        public void NativeRetvalBoundary_EmitsOneCanonicalFactWithMatchingLegacyCom(string target)
        {
            string original = File.ReadAllText(Path.Combine(LastErrorHeaderTests.RepositoryRoot(),
                "generation", "WinSDK", "RecompiledIdlHeaders", "um", "Presentation.h"));
            Match match = Regex.Match(original,
                @"MIDL_INTERFACE\(""(?<uuid>[^""\r\n]+)""\)\s+IPresentationManager\s*:\s*public IUnknown\s*\{[^{}]*?" +
                @"(?<method>virtual HRESULT STDMETHODCALLTYPE GetPresentRetiringFence\([^;]+;)");
            string declaration = match.Groups["method"].Value;
            StringAssert.Contains(declaration, "[retval][out]");
            StringAssert.Contains(declaration, "_Out_");
            string header = @"typedef long HRESULT;
struct GUID { unsigned long a; unsigned short b, c; unsigned char d[8]; };
typedef const GUID& REFIID;
#define STDMETHODCALLTYPE __stdcall
struct __declspec(uuid(""" + match.Groups["uuid"].Value + @""")) IPresentationManager {
" + declaration + "\n};";
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape(header, target, sal: true);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            string output = fixture.Emit(new Dictionary<string, string> { [RetvalBoundary] = "[ComOutPtr]" });
            byte[] baseline = File.ReadAllBytes(output);
            string saved = Path.ChangeExtension(output, "old.winmd");
            File.Copy(output, saved);
            result = fixture.Scrape(header.Replace("_Out_", "_COM_Outptr_"), target, sal: true);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            output = fixture.Emit();
            using var oldPe = new PEReader(new MemoryStream(baseline));
            using var newPe = new PEReader(File.OpenRead(output));
            var oldReader = oldPe.GetMetadataReader();
            var newReader = newPe.GetMetadataReader();
            var oldMethod = Method(oldReader);
            var newMethod = Method(newReader);
            Assert.AreEqual(oldMethod.Attributes, newMethod.Attributes);
            Assert.AreEqual(oldMethod.ImplAttributes, newMethod.ImplAttributes);
            CollectionAssert.AreEqual(oldReader.GetBlobBytes(oldMethod.Signature), newReader.GetBlobBytes(newMethod.Signature));
            var oldParameters = oldMethod.GetParameters().Select(oldReader.GetParameter).ToArray();
            var newParameters = newMethod.GetParameters().Select(newReader.GetParameter).ToArray();
            CollectionAssert.AreEqual(oldParameters.Select(parameter => parameter.Attributes).ToArray(),
                newParameters.Select(parameter => parameter.Attributes).ToArray());
            string[] oldAttributes = Attributes(oldReader, oldParameters.Last());
            string[] newAttributes = Attributes(newReader, newParameters.Last());
            CollectionAssert.AreEqual(new[] { "ComOutPtrAttribute:01000000", "RetValAttribute:01000000" }, oldAttributes);
            CollectionAssert.AreEqual(oldAttributes, newAttributes);
            CollectionAssert.AreEqual(baseline, File.ReadAllBytes(output),
                "Authoritative native RetVal is singleton and canonical with either legacy COM or stock COM SAL.");
            var comparison = LastErrorHeaderTests.Run("dotnet", Path.Combine(AppContext.BaseDirectory, "WinmdUtils.dll"),
                "compare", "--first", saved, "--second", output);
            Assert.AreEqual(0, comparison.ExitCode, comparison.Output);
            StringAssert.Contains(comparison.Output, "No unknown differences found.", "Projected API shape is unchanged.");

            static MethodDefinition Method(MetadataReader reader) => reader.MethodDefinitions.Select(reader.GetMethodDefinition)
                .Single(method => reader.GetString(method.Name) == "GetPresentRetiringFence");
            static string[] Attributes(MetadataReader reader, Parameter parameter) => parameter.GetCustomAttributes()
                .Select(reader.GetCustomAttribute).Select(attribute => ParameterHeaderTests.AttributeName(reader, attribute) +
                    ":" + Convert.ToHexString(reader.GetBlobBytes(attribute.Value))).ToArray();
        }
    }
}
