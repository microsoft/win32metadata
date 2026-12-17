using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using ClangSharpSourceToWinmd;
using MetadataUtils;
using Microsoft.CodeAnalysis;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ClangSharpSourceToWinmdTests
{
    [TestClass]
    public class CrossArchMetadataTests
    {
        [DataTestMethod]
        [DataRow("x64")]
        [DataRow("crossarch")]
        public void EmitHeaderGlobals_RepeatedScrapeKeepsOrdinaryOwnershipAndInputs(string architecture)
        {
            using var fixture = new MetadataFixture();
            string directory = fixture.SourceDirectory;
            string header = Path.Combine(directory, "input.h");
            File.WriteAllText(header, "#define FORWARD_ALIAS SHARED_CONTROL\n#define SHARED_CONTROL 0xffffffff\n");
            if (architecture == "crossarch")
            {
                foreach (string arch in new[] { "x86", "x64", "arm64" })
                {
                    string path = Directory.CreateDirectory(Path.Combine(directory, arch)).FullName;
                    File.WriteAllText(Path.Combine(path, "Test.headerBindings.cs"),
                        "namespace Test { public static partial class Apis { public const long SHARED_CONTROL = 4294967295L; } }\n");
                }
            }
            else
            {
                File.WriteAllText(Path.Combine(directory, "Test.headerGlobals.cs"),
                    "namespace Test { public static partial class Apis { public const uint SHARED_CONTROL = 0xffffffff; } }\n");
            }

            string unmatched = Path.Combine(Directory.CreateDirectory(Path.Combine(directory, "common")).FullName, "Unmatched.headerGlobals.cs");
            File.WriteAllText(unmatched, "namespace Test.Unmatched { public static partial class Apis { public const uint HEADER_ONLY = 42; } }\n");
            var originalInputs = Directory.GetFiles(directory, "*", SearchOption.AllDirectories).ToDictionary(path => path, File.ReadAllBytes);
            var ordinaryOutputs = new List<byte[]>();
            var images = new List<byte[]>();
            var completeFieldApis = new List<string[]>();
            for (int pass = 0; pass < 2; pass++)
            {
                ConstantsScraper.ScrapeConstants(
                    Array.Empty<string>(), "Test", directory, "using System;",
                    new(), new() { [header] = "Test" }, new(), new(), new(), new());
                AssertOriginalInputs();
                ordinaryOutputs.Add(File.ReadAllBytes(Path.Combine(directory, "Test.constants.cs")));
                var beforeEmission = Directory.GetFiles(directory, "*.cs", SearchOption.AllDirectories)
                    .Where(file => !file.EndsWith(".modified.cs", StringComparison.Ordinal)).ToDictionary(path => path, File.ReadAllBytes);
                string output = fixture.GenerateFromExistingSources(architecture);
                foreach (var input in beforeEmission)
                {
                    CollectionAssert.AreEqual(input.Value, File.ReadAllBytes(input.Key), input.Key);
                }

                AssertOriginalInputs();
                images.Add(File.ReadAllBytes(output));
                using var pe = new PEReader(new MemoryStream(images[pass]));
                MetadataReader reader = pe.GetMetadataReader();
                var completeApi = new List<string>();
                foreach (var handle in reader.TypeDefinitions)
                {
                    TypeDefinition type = reader.GetTypeDefinition(handle);
                    string owner = reader.GetString(type.Namespace) + "." + reader.GetString(type.Name);
                    foreach (var fieldHandle in type.GetFields())
                    {
                        FieldDefinition field = reader.GetFieldDefinition(fieldHandle);
                        ConstantHandle value = field.GetDefaultValue();
                        string constant = value.IsNil ? string.Empty : ReadConstant(reader, value);
                        string attributes = string.Join(",", field.GetCustomAttributes()
                            .Select(attribute => Convert.ToHexString(reader.GetBlobBytes(reader.GetCustomAttribute(attribute).Value))));
                        completeApi.Add(owner + "." + reader.GetString(field.Name) + "|" +
                            Convert.ToHexString(reader.GetBlobBytes(field.Signature)) + "|" + (int)field.Attributes + "|" + constant + "|" + attributes);
                    }
                }

                completeFieldApis.Add(completeApi.ToArray());
                CollectionAssert.AreEqual(
                    new[]
                    {
                        "Test.Apis.FORWARD_ALIAS|0609|32854|UInt32:FFFFFFFF|",
                        "Test.Apis.SHARED_CONTROL|0609|32854|UInt32:FFFFFFFF|",
                    },
                    completeApi.Where(row => row.StartsWith("Test.Apis.", StringComparison.Ordinal)).ToArray());
                CollectionAssert.AreEqual(
                    new[] { "Test.Unmatched.Apis.HEADER_ONLY|0609|32854|UInt32:2A000000|" },
                    completeApi.Where(row => row.StartsWith("Test.Unmatched.Apis.", StringComparison.Ordinal)).ToArray());
            }

            CollectionAssert.AreEqual(ordinaryOutputs[0], ordinaryOutputs[1]);
            CollectionAssert.AreEqual(completeFieldApis[0], completeFieldApis[1]);
            CollectionAssert.AreEqual(images[0], images[1]);

            void AssertOriginalInputs()
            {
                foreach (var input in originalInputs)
                {
                    CollectionAssert.AreEqual(input.Value, File.ReadAllBytes(input.Key), input.Key);
                }
            }

            static string ReadConstant(MetadataReader reader, ConstantHandle handle)
            {
                Constant constant = reader.GetConstant(handle);
                return constant.TypeCode + ":" + Convert.ToHexString(reader.GetBlobBytes(constant.Value));
            }
        }

        [TestMethod]
        public void EmitHeaderGlobals_OnlyConsumesOrdinaryOwnersInTheSameArchitecture()
        {
            using var fixture = new MetadataFixture();
            string directory = fixture.SourceDirectory;
            const string declaration = "namespace Test { public static partial class Apis { public const uint CONTROL = ";
            foreach (var (arch, value) in new[] { ("x86", 1), ("x64", 2), ("arm64", 3) })
            {
                string path = Directory.CreateDirectory(Path.Combine(directory, arch)).FullName;
                string source = declaration + value + "; } }";
                File.WriteAllText(Path.Combine(path, "Test.headerGlobals.modified.cs"), source);
                if (arch != "arm64")
                    File.WriteAllText(Path.Combine(path, "Test.constants.modified.cs"), source);
            }

            ScraperUtils.PreserveOrdinaryConstantCompilationOwnership(directory);
            string Globals(string arch) => File.ReadAllText(Path.Combine(directory, arch, "Test.headerGlobals.modified.cs"));
            Assert.IsFalse(Globals("x86").Contains("CONTROL"));
            Assert.IsFalse(Globals("x64").Contains("CONTROL"));
            StringAssert.Contains(Globals("arm64"), "CONTROL = 3");
        }

        [DataTestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void EmitHeaderGlobals_ConflictingArchitectureCannotHideBehindMatchingSibling(bool scrape)
        {
            using var fixture = new MetadataFixture();
            string directory = fixture.SourceDirectory;
            string header = Path.Combine(directory, "input.h");
            File.WriteAllText(header, "#define SHARED_CONTROL 7\n");
            const string declaration = "namespace Test { public static partial class Apis { public const uint SHARED_CONTROL = ";
            File.WriteAllText(Path.Combine(directory, "Test.constants.cs"), declaration + "7; } }");
            foreach (string arch in new[] { "x86", "x64", "arm64" })
            {
                string path = Directory.CreateDirectory(Path.Combine(directory, arch)).FullName;
                File.WriteAllText(Path.Combine(path, scrape ? "Test.headerBindings.cs" : "Test.headerGlobals.cs"),
                    declaration + (arch == "arm64" ? "8" : "7") + "; } }");
            }

            var error = Assert.ThrowsException<InvalidOperationException>(() =>
            {
                if (scrape)
                    ConstantsScraper.ScrapeConstants(Array.Empty<string>(), "Test", directory, "using System;",
                        new(), new() { [header] = "Test" }, new(), new(), new(), new());
                else
                    fixture.GenerateFromExistingSources();
            });
            StringAssert.Contains(error.Message, "SHARED_CONTROL conflicts with ordinary constant");
            StringAssert.Contains(error.Message, "arm64");
            if (!scrape)
            {
                string copy = Path.Combine(directory, "obj", "crossarch", "x86", "Test.headerGlobals.modified.cs");
                StringAssert.Contains(File.ReadAllText(copy), "SHARED_CONTROL");
            }
        }

        [TestMethod]
        public void EmitEnums_ArchitectureVariants_KeepNativeNamesValuesAndFlags()
        {
            using var fixture = new MetadataFixture();
            string winmd = fixture.Generate(
                string.Empty,
                "public enum Register { X64Register = 1 }",
                "public enum Register { Arm64Register = 2 }",
                new[] { "Register" });
            using var stream = File.OpenRead(winmd);
            using var pe = new PEReader(stream);
            MetadataReader reader = pe.GetMetadataReader(MetadataReaderOptions.None);
            TypeDefinition[] definitions = reader.TypeDefinitions
                .Select(reader.GetTypeDefinition)
                .Where(type => reader.GetString(type.Namespace) == "Test")
                .ToArray();
            Assert.AreEqual(2, definitions.Length);

            var architectures = new HashSet<Architecture>();
            foreach (TypeDefinition type in definitions)
            {
                Assert.AreEqual("Register", reader.GetString(type.Name));
                CustomAttribute[] attributes = type.GetCustomAttributes().Select(reader.GetCustomAttribute).ToArray();
                Assert.IsTrue(attributes.Any(attribute => GetAttributeName(reader, attribute) == "FlagsAttribute"));
                CustomAttribute architectureAttribute = attributes.Single(attribute => GetAttributeName(reader, attribute) == "SupportedArchitectureAttribute");
                BlobReader value = reader.GetBlobReader(architectureAttribute.Value);
                Assert.AreEqual(1, value.ReadUInt16());
                Architecture architecture = (Architecture)value.ReadInt32();
                architectures.Add(architecture);

                FieldDefinition member = type.GetFields().Select(reader.GetFieldDefinition)
                    .Single(field => reader.GetString(field.Name) != "value__");
                string expectedName = architecture == Architecture.X64 ? "X64Register" : "Arm64Register";
                int expectedValue = architecture == Architecture.X64 ? 1 : 2;
                Assert.AreEqual(expectedName, reader.GetString(member.Name));
                Constant constant = reader.GetConstant(member.GetDefaultValue());
                Assert.AreEqual(expectedValue, reader.GetBlobReader(constant.Value).ReadInt32());
            }

            CollectionAssert.AreEquivalent(new[] { Architecture.X64, Architecture.Arm64 }, architectures.ToArray());
        }

        [DataTestMethod]
        [DataRow(Architecture.X64, Architecture.Arm64, false)]
        [DataRow(Architecture.X64, Architecture.X64, true)]
        [DataRow(Architecture.All, Architecture.Arm64, true)]
        [DataRow(Architecture.X64 | Architecture.Arm64, Architecture.Arm64, true)]
        public void DuplicateConstants_RequireOverlappingArchitectures(Architecture first, Architecture second, bool expectDuplicate)
        {
            using var fixture = new MetadataFixture();
            string winmd = fixture.Generate(
                GetSource(Architecture.X86),
                GetSource(Architecture.X64),
                GetSource(Architecture.Arm64));

            AssertToolExitCode("showDuplicateConstants", winmd, expectDuplicate ? -1 : 0);

            string GetSource(Architecture architecture)
            {
                return (first.HasFlag(architecture) ? "public enum First { Shared = 1 }" : string.Empty) +
                    (second.HasFlag(architecture) ? "public enum Second { Shared = 2 }" : string.Empty);
            }
        }

        [DataTestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void BrokenArchTypes_InspectMatchingVariantWithoutHidingInvalidReferences(bool invalidReference)
        {
            using var fixture = new MetadataFixture();
            string x64FieldType = invalidReference ? "Arm64Only" : "RegisterValue";
            string winmd = fixture.Generate(
                string.Empty,
                "public struct X64Only { public int Value; }" +
                "public struct RegisterValue { public X64Only Value; }" +
                $"public struct X64Owner {{ public {x64FieldType} Value; }}",
                "public struct Arm64Only { public int Value; }" +
                "public struct RegisterValue { public Arm64Only Value; }" +
                "public struct Arm64Owner { public RegisterValue Value; }");

            AssertToolExitCode("showBrokenArchTypes", winmd, invalidReference ? -1 : 0);
        }

        private static string GetAttributeName(MetadataReader reader, CustomAttribute attribute)
        {
            EntityHandle parent = attribute.Constructor.Kind == HandleKind.MemberReference
                ? reader.GetMemberReference((MemberReferenceHandle)attribute.Constructor).Parent
                : reader.GetMethodDefinition((MethodDefinitionHandle)attribute.Constructor).GetDeclaringType();
            return parent.Kind == HandleKind.TypeDefinition
                ? reader.GetString(reader.GetTypeDefinition((TypeDefinitionHandle)parent).Name)
                : reader.GetString(reader.GetTypeReference((TypeReferenceHandle)parent).Name);
        }

        private static string AssertToolExitCode(string command, string winmd, int expected)
        {
            using var process = new Process();
            process.StartInfo = new ProcessStartInfo("dotnet")
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            process.StartInfo.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "WinmdUtils.dll"));
            process.StartInfo.ArgumentList.Add(command);
            process.StartInfo.ArgumentList.Add("--winmd");
            process.StartInfo.ArgumentList.Add(winmd);
            process.Start();
            string output = process.StandardOutput.ReadToEnd();
            string error = process.StandardError.ReadToEnd();
            process.WaitForExit();

            Assert.AreEqual(expected, process.ExitCode, output + error);
            return output;
        }

        internal sealed class MetadataFixture : IDisposable
        {
            private readonly string directory = Path.Combine(Path.GetTempPath(), "Win32MetadataTests-" + Guid.NewGuid().ToString("N"));

            internal string SourceDirectory => this.directory;

            public MetadataFixture()
            {
                Directory.CreateDirectory(this.directory);
                File.WriteAllText(Path.Combine(this.directory, "Attributes.manual.cs"), @"
using System;
namespace Windows.Win32.Foundation.Metadata
{
    [Flags]
    public enum Architecture { None = 0, X86 = 1, X64 = 2, Arm64 = 4, All = 7 }
    public class SupportedArchitectureAttribute : Attribute
    {
        public SupportedArchitectureAttribute(Architecture architecture) { }
    }
}");
            }

            public string Generate(string x86, string x64, string arm64, IEnumerable<string>? flags = null)
            {
                foreach (var source in new[] { ("x86", x86), ("x64", x64), ("arm64", arm64) })
                {
                    string architectureDirectory = Path.Combine(this.directory, source.Item1);
                    Directory.CreateDirectory(architectureDirectory);
                    File.WriteAllText(
                        Path.Combine(architectureDirectory, "Test.cs"),
                        "using System; using Windows.Win32.Foundation.Metadata; namespace Test { " + source.Item2 + " }");
                }

                return this.GenerateFromExistingSources(flags: flags);
            }

            internal string GenerateFromExistingSources(string architecture = "crossarch", IEnumerable<string>? flags = null)
            {
                var compilation = ClangSharpSourceCompilation.Create(
                    this.directory,
                    architecture,
                    new Dictionary<string, string>(),
                    new Dictionary<string, Dictionary<string, string>>(),
                    flags ?? Array.Empty<string>(),
                    new Dictionary<string, string>(),
                    new Dictionary<string, string>(),
                    new HashSet<string>(),
                    Array.Empty<string>(),
                    new Dictionary<string, string>(),
                    new Dictionary<string, string>());
                Diagnostic[] errors = compilation.GetDiagnostics()
                    .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ToArray();
                Assert.AreEqual(0, errors.Length, string.Join(Environment.NewLine, errors.Select(error => error.ToString())));

                string output = Path.Combine(this.directory, "Test.winmd");
                ClangSharpSourceWinmdGenerator generator = ClangSharpSourceWinmdGenerator.GenerateWindmdForCompilation(
                    compilation,
                    new Dictionary<string, string>(),
                    new HashSet<string>(),
                    new HashSet<string>(),
                    new Version(1, 0, 0, 0),
                    output);
                Assert.IsTrue(generator.WroteWinmd, string.Join(Environment.NewLine, generator.GetDiagnostics()));
                return output;
            }

            public void Dispose()
            {
                Directory.Delete(this.directory, true);
            }
        }
    }
}
