using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.InteropServices;
using ClangSharp.Interop;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ClangSharpSourceToWinmdTests
{
    [TestClass]
    public class SupportedOSCompatibilityTests
    {
        [TestMethod]
        public void RequestedMacroBindings_RetainTheirPreprocessingRecords()
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape("#define AVAILABLE_VALUE 42\nint Example(void);",
                extraSettings: "--config\ngenerate-macro-bindings");
            Assert.AreEqual(0, result.ExitCode, result.Output);
            StringAssert.Contains(File.ReadAllText(fixture.GeneratedSource), "AVAILABLE_VALUE = 42");
        }

        [DataTestMethod]
        [DataRow("i686-pc-windows-msvc", "c", false)]
        [DataRow("x86_64-pc-windows-msvc", "c", false)]
        [DataRow("aarch64-pc-windows-msvc", "c", false)]
        [DataRow("i686-pc-windows-msvc", "c++", false)]
        [DataRow("x86_64-pc-windows-msvc", "c++", false)]
        [DataRow("aarch64-pc-windows-msvc", "c++", false)]
        [DataRow("i686-pc-windows-msvc", "c++", true)]
        [DataRow("x86_64-pc-windows-msvc", "c++", true)]
        [DataRow("aarch64-pc-windows-msvc", "c++", true)]
        public void ConstParameterAvailability_IsRejectedBeforeGeneration(string target, string language, bool carrier)
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            string header = carrier
                ? "struct Interface { virtual int __stdcall Method(const int value) = 0; };\n" +
                    "_Win32_AnnotateParameter_(Interface::Method, value, _Win32_SupportedOS_WindowsXP_);"
                : "int Example(_Win32_SupportedOS_WindowsXP_ const int value);";
            var result = fixture.Scrape(header, target, sal: true, language: language);
            Assert.AreNotEqual(0, result.ExitCode, result.Output);
            StringAssert.Contains(result.Output, "input.h:");
            StringAssert.Contains(result.Output, "requires");
            Assert.IsFalse(File.Exists(fixture.GeneratedSource));
        }

        [DataTestMethod]
        [DataRow("i686-pc-windows-msvc", false)]
        [DataRow("x86_64-pc-windows-msvc", false)]
        [DataRow("aarch64-pc-windows-msvc", false)]
        [DataRow("i686-pc-windows-msvc", true)]
        [DataRow("x86_64-pc-windows-msvc", true)]
        [DataRow("aarch64-pc-windows-msvc", true)]
        public void ConstLocalAvailability_IsRejectedBeforeGeneration(string target, bool staticLocal)
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape("void LocalOwner(void) {\n_Win32_SupportedOS_WindowsXP_ " +
                (staticLocal ? "static " : "") + "const int LocalConstant = 1;\n}\nint Projected(void);",
                target, sal: true);
            Assert.AreNotEqual(0, result.ExitCode, result.Output);
            StringAssert.Contains(result.Output, "input.h:");
            StringAssert.Contains(result.Output, "requires");
            Assert.IsFalse(File.Exists(fixture.GeneratedSource));
        }

        [DataTestMethod]
        [DataRow("i686-pc-windows-msvc")]
        [DataRow("x86_64-pc-windows-msvc")]
        [DataRow("aarch64-pc-windows-msvc")]
        public void ProjectedConstAvailability_PreservesFileMemberAndEnumConstants(string target)
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape(@"
_Win32_SupportedOS_WindowsXP_ extern const int DeclaredConstant;
const int DeclaredConstant = 7;
_Win32_SupportedOS_Windows7_ const int FileConstant = 3;
struct Record {
    _Win32_SupportedOS_Windows7_ static const int MemberConstant = 4;
    static const int UnannotatedConstant = 6;
};
enum Choice { EnumConstant _Win32_SupportedOS_Windows7_ = 5 };
", target, sal: true);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            using var pe = new PEReader(File.OpenRead(fixture.Emit()));
            var reader = pe.GetMetadataReader();
            var expected = new Dictionary<string, string?>
            {
                ["FileConstant"] = "windows6.1",
                ["MemberConstant"] = "windows6.1",
                ["EnumConstant"] = "windows6.1",
                ["DeclaredConstant"] = "windows5.1.2600",
                ["UnannotatedConstant"] = null,
            };
            var fields = reader.FieldDefinitions.Select(reader.GetFieldDefinition)
                .Where(field => expected.ContainsKey(reader.GetString(field.Name)))
                .ToDictionary(field => reader.GetString(field.Name));
            foreach (var fact in expected)
            {
                Assert.AreEqual(fact.Value, Platform(reader, fields[fact.Key].GetCustomAttributes()), fact.Key);
                Assert.IsFalse(fields[fact.Key].GetDefaultValue().IsNil, fact.Key);
            }
        }

        [DataTestMethod]
        [DataRow("i686-pc-windows-msvc")]
        [DataRow("x86_64-pc-windows-msvc")]
        [DataRow("aarch64-pc-windows-msvc")]
        public void UninitializedConstAvailability_IsRejectedBeforeGeneration(string target)
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape("_Win32_SupportedOS_WindowsXP_ extern const int ExternalValue;", target, sal: true);
            Assert.AreNotEqual(0, result.ExitCode, result.Output);
            StringAssert.Contains(result.Output, "input.h:");
            StringAssert.Contains(result.Output, "requires");
            Assert.IsFalse(File.Exists(fixture.GeneratedSource));
        }

        [DataTestMethod]
        [DataRow("i686-pc-windows-msvc")]
        [DataRow("x86_64-pc-windows-msvc")]
        [DataRow("aarch64-pc-windows-msvc")]
        public void CallbackAndSelectedNativeAliases_PreserveIndependentExplicitAvailability(string target)
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape(@"
_Win32_SupportedOS_Windows7_ typedef int __stdcall Function(int value);
typedef Function* Callback;
_Win32_SupportedOS_Windows2000_ typedef unsigned long NativeValue;
_Win32_SupportedOS_WindowsXP_ typedef NativeValue Alias;
typedef NativeValue UnannotatedAlias;
", target, sal: true, extraSettings: "--native-typedef\nNativeValue\nAlias\nUnannotatedAlias");
            Assert.AreEqual(0, result.ExitCode, result.Output);
            using var pe = new PEReader(File.OpenRead(fixture.Emit()));
            var reader = pe.GetMetadataReader();
            AssertType(reader, "Callback", "windows6.1");
            AssertType(reader, "NativeValue", "windows5.0");
            AssertType(reader, "Alias", "windows5.1.2600");
            AssertType(reader, "UnannotatedAlias", null);
        }

        [DataTestMethod]
        [DataRow("i686-pc-windows-msvc")]
        [DataRow("x86_64-pc-windows-msvc")]
        [DataRow("aarch64-pc-windows-msvc")]
        public void NamedMethodCarrier_PreservesExplicitAvailabilityWithoutContainerInheritance(string target)
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape(@"
struct _Win32_SupportedOS_Windows8_ __declspec(uuid(""ab0dc58b-f1cf-4fc7-a3bf-afed9bbf3c98"")) Interface {
    virtual int __stdcall Method(void) = 0;
    virtual _Win32_SupportedOS_Windows7_ int __stdcall Neighbor(void) = 0;
    virtual int __stdcall Unannotated(void) = 0;
};
_Win32_AnnotateMethod_(Interface::Method, _Win32_SupportedOS_WindowsXP_);
", target, sal: true);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            using var pe = new PEReader(File.OpenRead(fixture.Emit()));
            var reader = pe.GetMetadataReader();
            AssertMethod(reader, "Method", "windows5.1.2600");
            AssertMethod(reader, "Neighbor", "windows6.1");
            AssertMethod(reader, "Unannotated", null);
            AssertType(reader, "Interface", "windows8.0");
            Assert.IsFalse(reader.FieldDefinitions.Select(reader.GetFieldDefinition)
                .Any(field => reader.GetString(field.Name).Contains("_WIN32META_")));
        }

        [DataTestMethod]
        [DataRow("_Win32_SupportedOS_Windows7_", "_Win32_AnnotateMethod_(Interface::Method, _Win32_SupportedOS_WindowsXP_);")]
        [DataRow("", "_Win32_AnnotateMethod_(Interface::Method, _Win32_SupportedOS_WindowsXP_);\n_Win32_AnnotateMethod_(Interface::Method, _Win32_SupportedOS_Windows7_);")]
        [DataRow("", "_Win32_AnnotateParameter_(Interface::Method, value, _Win32_SupportedOS_WindowsXP_);")]
        public void InvalidAndConflictingCarriers_AreSourceLocated(string annotation, string carrier)
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape("struct Interface { virtual " + annotation +
                " int __stdcall Method(int value) = 0; };\n" + carrier, sal: true);
            Assert.AreNotEqual(0, result.ExitCode, result.Output);
            StringAssert.Contains(result.Output, "input.h:");
            Assert.IsFalse(File.Exists(fixture.GeneratedSource));
        }

        [DataTestMethod]
        [DataRow("struct Interface { virtual _Win32_SupportedOS_Windows7_ int Method(int value) = 0; virtual int Method(double value) = 0; };")]
        [DataRow("extern \"C++\" { _Win32_SupportedOS_Windows7_ int Example(int value); int Example(double value); }")]
        public void OverloadedAvailability_FailsBeforeGeneration(string header)
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape(header, sal: true);
            Assert.AreNotEqual(0, result.ExitCode, result.Output);
            StringAssert.Contains(result.Output, "input.h:");
            StringAssert.Contains(result.Output, "overloaded");
            Assert.IsFalse(File.Exists(fixture.GeneratedSource));
        }

        [TestMethod]
        public void NativeAssertions_DoNotBecomeAvailabilityMetadata()
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape(@"
static_assert(sizeof(int) == 4, ""native assertion"");
static_assert(1, ""Win32Metadata unrelated assertion"");
struct _Win32_SupportedOS_Windows7_ Record { static_assert(sizeof(int) == 4, ""native member assertion""); int field; };
_Win32_SupportedOS_Windows7_ int Inside(void);
int After(void);
", sal: true);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            using (var pe = new PEReader(File.OpenRead(fixture.Emit())))
            {
                AssertType(pe.GetMetadataReader(), "Record", "windows6.1");
                AssertMethod(pe.GetMetadataReader(), "Inside", "windows6.1");
                AssertMethod(pe.GetMetadataReader(), "After", null);
            }
            var failing = fixture.Scrape("static_assert(0, \"native failure must survive\");", sal: true);
            Assert.AreNotEqual(0, failing.ExitCode, failing.Output);
            StringAssert.Contains(failing.Output, "native failure must survive");
            StringAssert.Contains(failing.Output, "input.h:");
            Assert.IsFalse(File.Exists(fixture.GeneratedSource));
        }

        [DataTestMethod]
        [DataRow("i686-pc-windows-msvc", false)]
        [DataRow("x86_64-pc-windows-msvc", false)]
        [DataRow("aarch64-pc-windows-msvc", false)]
        [DataRow("i686-pc-windows-msvc", true)]
        [DataRow("x86_64-pc-windows-msvc", true)]
        [DataRow("aarch64-pc-windows-msvc", true)]
        public void PchReuse_PreservesExplicitAvailabilityWithOrWithoutPreprocessingRecords(string target, bool detailed)
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var headers = new Dictionary<string, string>
            {
                ["cached.h"] = "#include \"win32metadata_annotations.h\"\n#include \"sal.h\"\n" +
                    "#if !defined(ROOT_SEEN)\n#define ROOT_SEEN\nextern \"C\" {\n" +
                    "_Win32_SupportedOS_Windows7_ int Cached(void);\n" +
                    "#define FIRST 1\n#include \"repeat.h\"\n#undef FIRST\n}\n" +
                    "#else\nextern \"C\" int RootSecondUnannotated(void);\n#endif\n",
                ["repeat.h"] = "#if FIRST\n_Win32_SupportedOS_WindowsXP_ int First(void);\n" +
                    "#else\nint SecondUnannotated(void);\n#endif\n",
            };
            const string input = "#include \"cached.h\"\n#define FIRST 0\n#include \"repeat.h\"\nint After(void);";
            string settings = "--traverse\n" + Path.Combine(fixture.DirectoryPath, "cached.h") +
                "\n" + Path.Combine(fixture.DirectoryPath, "repeat.h");
            var result = fixture.Scrape("#include \"cached.h\"\n" + input, target, sal: true, headers: headers, extraSettings: settings);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            byte[] expected = File.ReadAllBytes(fixture.Emit());
            string pch = CreatePch(fixture, target, detailed);
            result = fixture.Scrape(input, target, sal: true, extraSettings: settings + "\n--additional\n-include-pch\n" + pch);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            string output = fixture.Emit();
            CollectionAssert.AreEqual(expected, File.ReadAllBytes(output));
            using var pe = new PEReader(File.OpenRead(output));
            var reader = pe.GetMetadataReader();
            AssertMethod(reader, "Cached", "windows6.1");
            AssertMethod(reader, "First", "windows5.1.2600");
            foreach (string name in new[] { "RootSecondUnannotated", "SecondUnannotated", "After" })
                AssertMethod(reader, name, null);
        }

        private static string CreatePch(LastErrorHeaderTests.Fixture fixture, string target, bool detailed)
        {
            NativeLibrary.Load(Path.Combine(AppContext.BaseDirectory, RuntimeInformation.RuntimeIdentifier, "libclang.dll"));
            string path = Path.Combine(fixture.DirectoryPath, "cached.pch");
            var args = new List<string> { "-x", "c++-header", "-std=c++17", "-target", target,
                "-DWIN32METADATA", "-D_USE_DECLSPECS_FOR_SAL=1", "-D_PREFAST_=1", "-Wno-ignored-attributes",
                "-I" + fixture.DirectoryPath };
            using var index = CXIndex.Create(excludeDeclarationsFromPch: false, displayDiagnostics: false);
            var error = CXTranslationUnit.TryParse(index, Path.Combine(fixture.DirectoryPath, "cached.h"),
                args.ToArray(), ReadOnlySpan<CXUnsavedFile>.Empty,
                CXTranslationUnit_Flags.CXTranslationUnit_ForSerialization |
                (detailed ? CXTranslationUnit_Flags.CXTranslationUnit_DetailedPreprocessingRecord : 0) |
                CXTranslationUnit_Flags.CXTranslationUnit_IncludeAttributedTypes |
                CXTranslationUnit_Flags.CXTranslationUnit_VisitImplicitAttributes, out var unit);
            Assert.AreEqual(CXErrorCode.CXError_Success, error);
            using (unit)
            {
                for (uint i = 0; i < unit.NumDiagnostics; i++)
                {
                    using var diagnostic = unit.GetDiagnostic(i);
                    Assert.IsTrue(diagnostic.Severity < CXDiagnosticSeverity.CXDiagnostic_Error,
                        diagnostic.Format(CXDiagnostic.DefaultDisplayOptions).ToString());
                }
                Assert.AreEqual(CXSaveError.CXSaveError_None, unit.Save(path, CXSaveTranslationUnit_Flags.CXSaveTranslationUnit_None));
            }
            return path;
        }

        private static void AssertMethod(MetadataReader reader, string name, string? version)
        {
            var method = reader.MethodDefinitions.Select(reader.GetMethodDefinition)
                .Single(method => reader.GetString(method.Name) == name);
            Assert.AreEqual(version, Platform(reader, method.GetCustomAttributes()), name);
        }

        private static void AssertType(MetadataReader reader, string name, string? version)
        {
            var type = reader.TypeDefinitions.Select(reader.GetTypeDefinition)
                .Single(type => reader.GetString(type.Name) == name);
            Assert.AreEqual(version, Platform(reader, type.GetCustomAttributes()), name);
        }

        private static string? Platform(MetadataReader reader, CustomAttributeHandleCollection attributes)
        {
            var values = attributes.Select(reader.GetCustomAttribute)
                .Where(attribute => ParameterHeaderTests.AttributeName(reader, attribute) == "SupportedOSPlatformAttribute")
                .Select(attribute =>
                {
                    var blob = reader.GetBlobReader(attribute.Value);
                    Assert.AreEqual((ushort)1, blob.ReadUInt16());
                    string? version = blob.ReadSerializedString();
                    Assert.AreEqual((ushort)0, blob.ReadUInt16());
                    Assert.AreEqual(0, blob.RemainingBytes);
                    return version;
                }).ToArray();
            Assert.IsTrue(values.Length <= 1, "Availability is not repeatable.");
            return values.SingleOrDefault();
        }
    }
}
