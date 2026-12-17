using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Moq;
using Xunit;

namespace MetadataUtils.Tests
{
    public class ConstantsScraperTests
    {
        [Fact]
        public void NativeAssociatedBindings_ForwardAliasesKeepPublicTypesAndPositions()
        {
            const string bindings = "namespace Test.Namespace.Win32 { public static partial class Apis { " +
                "public const long FORWARD_ALIAS = 9223372036854775807L; public const long SIGNED_LIMIT = 9223372036854775807L; } }\n";
            WithHeaderGlobals(string.Empty, "#define CHAINED_ALIAS FORWARD_ALIAS\n#define FORWARD_ALIAS SIGNED_LIMIT\n" +
                "#define FIRST_CONTROL 3\n#define SIGNED_LIMIT (0x7fffffffffffffff)\n#define LAST_CONTROL 5\n", new(), (directory, run) =>
            {
                string path = Path.Combine(directory, "Test.headerBindings.cs");
                File.WriteAllText(path, bindings);
                run();
                string outputPath = Path.Combine(directory, "Test.Namespace.Win32.constants.cs");
                string first = File.ReadAllText(outputPath);
                Assert.Equal(new[] { "CHAINED_ALIAS:System_UInt64:9223372036854775807",
                    "FORWARD_ALIAS:System_UInt64:9223372036854775807", "FIRST_CONTROL:System_UInt32:3",
                    "SIGNED_LIMIT:System_UInt64:9223372036854775807", "LAST_CONTROL:System_UInt32:5" },
                    IncrementalConstantApi(first));
                run();
                Assert.Equal(first, File.ReadAllText(outputPath));
                Assert.Equal(bindings, File.ReadAllText(path));
                Assert.Equal(new[] { "FORWARD_ALIAS:System_Int64:9223372036854775807",
                    "SIGNED_LIMIT:System_Int64:9223372036854775807" }, IncrementalConstantApi(bindings));
            });
        }

        [Fact]
        public void NativeAssociatedBindings_UnmatchedFallbackKeepsTypeValueAndAnnotations()
        {
            const string bindings = "namespace Test.Namespace.Win32 { public static partial class Apis { " +
                "[System.Obsolete(\"native fact\")] public const short TYPED_FALLBACK = -32767; } }\n";
            WithHeaderGlobals(string.Empty, "#define ALIAS TYPED_FALLBACK\n#define CONTROL 5\n" +
                "#define TYPED_FALLBACK ((short)0x8001)\n", new(), (directory, run) =>
            {
                string path = Path.Combine(directory, "Test.headerBindings.cs");
                File.WriteAllText(path, bindings);
                run();
                string globalsPath = Path.Combine(directory, "Test.headerGlobals.cs");
                Assert.Equal(bindings, File.ReadAllText(globalsPath));
                string ordinary = File.ReadAllText(Path.Combine(directory, "Test.Namespace.Win32.constants.cs"));
                Assert.Equal(new[] { "ALIAS:System_Int16:-32767", "CONTROL:System_UInt32:5",
                    "TYPED_FALLBACK:System_Int16:-32767" }, IncrementalConstantApi(ordinary, bindings));
                run();
                Assert.Equal(bindings, File.ReadAllText(path));
                Assert.Equal(bindings, File.ReadAllText(globalsPath));
            });
        }

        [Theory]
        [InlineData("2L", "1", "")]
        [InlineData("-1L", "(0xffffffff)", "")]
        [InlineData("1L", "1", "[System.Obsolete(\"must not disappear\")] ")]
        public void NativeAssociatedBindings_PublicConflictsStillRefuse(string nativeValue, string ordinaryValue, string attributes)
        {
            string bindings = "namespace Test.Namespace.Win32 { public static partial class Apis { " +
                attributes + $"public const long NATIVE_TARGET = {nativeValue};" + " } }\n";
            WithHeaderGlobals(string.Empty, "#define NATIVE_TARGET " + ordinaryValue + "\n", new(), (directory, run) =>
            {
                string path = Path.Combine(directory, "Test.headerBindings.cs");
                File.WriteAllText(path, bindings);
                Assert.Contains("conflicts with ordinary constant", Assert.Throws<InvalidOperationException>(run).Message);
                Assert.Equal(bindings, File.ReadAllText(path));
            });
        }

        [Theory]
        [InlineData("Windows.Win32.Graphics.Gdi", false,
            "DCB_DIRTY:DCB_ACCUMULATE:2:SET_BOUNDS_RECT_FLAGS:uint;MM_MAX:MM_ANISOTROPIC:8:HDC_MAP_MODE:int;MM_MAX_FIXEDSCALE:MM_TWIPS:6:HDC_MAP_MODE:int;MM_MIN:MM_TEXT:1:HDC_MAP_MODE:int;MWT_MAX:MWT_RIGHTMULTIPLY:3:MODIFY_WORLD_TRANSFORM_MODE:uint;MWT_MIN:MWT_IDENTITY:1:MODIFY_WORLD_TRANSFORM_MODE:uint")]
        [InlineData("Windows.Win32.NetworkManagement.Snmp", false,
            "ASN_RFC1157_GETNEXTREQUEST:SNMP_PDU_GETNEXT:161:SNMP_PDU_TYPE:uint;ASN_RFC1157_GETREQUEST:SNMP_PDU_GET:160:SNMP_PDU_TYPE:uint;ASN_RFC1157_GETRESPONSE:SNMP_PDU_RESPONSE:162:SNMP_PDU_TYPE:uint;ASN_RFC1157_SETREQUEST:SNMP_PDU_SET:163:SNMP_PDU_TYPE:uint;SNMP_EXTENSION_GET_BULK:SNMP_PDU_GETBULK:165:SNMP_PDU_TYPE:uint")]
        [InlineData("Windows.Win32.Security.Cryptography", false,
            "NCRYPT_RNG_OPERATION:BCRYPT_RNG_OPERATION:32:BCRYPT_OPERATION:uint;CERT_SELECT_LAST:CERT_SELECT_BY_TLS_SIGNATURES:11:CERT_SELECT_CRITERIA_TYPE:uint;CARD_BLOCK_PADDING:BCRYPT_BLOCK_PADDING:1:BCRYPT_FLAGS:uint")]
        [InlineData("Windows.Win32.System.Diagnostics.Debug", true,
            "WCTP_OPEN_ALL_FLAGS:WCT_ASYNC_OPEN_FLAG:1:OPEN_THREAD_WAIT_CHAIN_SESSION_FLAGS:uint")]
        [InlineData("Windows.Win32.System.Restore", false,
            "END_NESTED_SYSTEM_CHANGE_NORP:END_NESTED_SYSTEM_CHANGE:103:RESTOREPOINTINFO_EVENT_TYPE:uint")]
        [InlineData("Windows.Win32.System.Rpc", true,
            "RPC_C_PROTECT_LEVEL_CALL:RPC_C_AUTHN_LEVEL_CALL:3:RPC_C_AUTHN_LEVEL:uint;RPC_C_PROTECT_LEVEL_CONNECT:RPC_C_AUTHN_LEVEL_CONNECT:2:RPC_C_AUTHN_LEVEL:uint;RPC_C_PROTECT_LEVEL_DEFAULT:RPC_C_AUTHN_LEVEL_DEFAULT:0:RPC_C_AUTHN_LEVEL:uint;RPC_C_PROTECT_LEVEL_NONE:RPC_C_AUTHN_LEVEL_NONE:1:RPC_C_AUTHN_LEVEL:uint;RPC_C_PROTECT_LEVEL_PKT:RPC_C_AUTHN_LEVEL_PKT:4:RPC_C_AUTHN_LEVEL:uint;RPC_C_PROTECT_LEVEL_PKT_INTEGRITY:RPC_C_AUTHN_LEVEL_PKT_INTEGRITY:5:RPC_C_AUTHN_LEVEL:uint;RPC_C_PROTECT_LEVEL_PKT_PRIVACY:RPC_C_AUTHN_LEVEL_PKT_PRIVACY:6:RPC_C_AUTHN_LEVEL:uint")]
        public void HeaderEnumAliases_SdkBoundaryConstantsKeepNativeTypes(string ownerNamespace, bool parenthesized, string data)
        {
            var cases = data.Split(';').Select(item => item.Split(':')).ToArray();
            string header = string.Join("\n", cases.Select(item =>
                $"#define {item[0]} " + (parenthesized ? $"({item[1]})" : item[1]))) + "\n#define UNRELATED_CONTROL 5\n";
            string backing = $"namespace {ownerNamespace} {{ public static partial class Apis {{ " +
                string.Join(" ", cases.Select(item => $"public const int {item[1]} = {item[2]};")) + " } }\n";
            string enums = $"namespace {ownerNamespace} {{ " + string.Join(" ", cases.GroupBy(item => item[3]).Select(group =>
                $"public enum {group.Key} : {group.First()[4]} {{ " +
                string.Join(", ", group.Select(item => $"{item[1]} = {item[2]}")) + " }")) + " }\n";
            WithHeaderGlobals(string.Empty, header, new(), (directory, run) =>
            {
                string backingPath = Path.Combine(directory, "Owner.headerConstants.cs");
                string enumPath = Path.Combine(directory, "Owner.headerEnums.cs");
                File.WriteAllText(backingPath, backing);
                File.WriteAllText(enumPath, enums);
                run();
                string outputPath = Path.Combine(directory, ownerNamespace + ".constants.cs");
                string first = File.ReadAllText(outputPath);
                Assert.Equal(cases.Select(item => $"{item[0]}:System_Int32:{item[2]}")
                    .Append("UNRELATED_CONTROL:System_UInt32:5")
                    .Concat(cases.Select(item => $"{item[1]}:System_Int32:{item[2]}")),
                    ConstantApi(ownerNamespace, first, backing));
                run();
                Assert.Equal(first, File.ReadAllText(outputPath));
                Assert.Equal(backing, File.ReadAllText(backingPath));
                Assert.Equal(enums, File.ReadAllText(enumPath));
            }, ownerNamespace: ownerNamespace);
        }

        [Theory]
        [InlineData("Test.Namespace.Win32", "Test.Namespace.Win32", true)]
        [InlineData("Other.Owner", "Other.Owner", false)]
        [InlineData("Test.Namespace.Win32", "Other.Owner", false)]
        public void HeaderEnumAliases_RequireTheTraversedOwnersNativeBacking(string enumNamespace, string backingNamespace, bool exported)
        {
            WithHeaderGlobals(string.Empty, "#define BOUNDARY_ALIAS ENUM_TARGET\n" +
                "#define CHAINED_ALIAS BOUNDARY_ALIAS\n#define UNRELATED_CONTROL 5\n", new(), (directory, run) =>
            {
                string group = $"namespace {enumNamespace} {{ public enum Group : uint {{ ENUM_TARGET = 17 }} }}\n";
                string backing = $"namespace {backingNamespace} {{ public static partial class Apis {{ public const int ENUM_TARGET = 17; }} }}\n";
                string groupPath = Path.Combine(directory, "Owner.headerEnums.cs");
                string backingPath = Path.Combine(directory, "Owner.headerConstants.cs");
                File.WriteAllText(groupPath, group);
                File.WriteAllText(backingPath, backing);
                run();
                string outputPath = Path.Combine(directory, "Test.Namespace.Win32.constants.cs");
                string first = File.ReadAllText(outputPath);
                if (exported)
                {
                    Assert.Contains("public const int BOUNDARY_ALIAS = ENUM_TARGET;", first);
                    Assert.Contains("public const int CHAINED_ALIAS = BOUNDARY_ALIAS;", first);
                    Assert.Equal(new[]
                    {
                        "BOUNDARY_ALIAS:System_Int32:17", "CHAINED_ALIAS:System_Int32:17",
                        "UNRELATED_CONTROL:System_UInt32:5", "ENUM_TARGET:System_Int32:17",
                    }, IncrementalConstantApi(first, backing));
                }
                else
                {
                    Assert.Equal(new[] { "UNRELATED_CONTROL:System_UInt32:5" }, IncrementalConstantApi(first));
                }
                run();
                Assert.Equal(first, File.ReadAllText(outputPath));
                Assert.Equal(group, File.ReadAllText(groupPath));
                Assert.Equal(backing, File.ReadAllText(backingPath));
            });
        }

        [Fact]
        public void HeaderEnumAliases_SharedNamesKeepTheOwningNativeType()
        {
            WithHeaderGlobals(string.Empty, "#define BOUNDARY_ALIAS ENUM_TARGET\n#define UNRELATED_CONTROL 5\n",
                new(), (directory, run) =>
                {
                    string backing = "namespace Test.Namespace.Win32 { public static partial class Apis { public const int ENUM_TARGET = 17; } }\n";
                    string unrelated = "namespace Other.Owner { public static partial class Apis { public const ulong ENUM_TARGET = 19; } }\n";
                    File.WriteAllText(Path.Combine(directory, "Owner.headerConstants.cs"), backing);
                    File.WriteAllText(Path.Combine(directory, "Other.headerConstants.cs"), unrelated);
                    File.WriteAllText(Path.Combine(directory, "Owner.headerEnums.cs"),
                        "namespace Test.Namespace.Win32 { public enum Group : uint { ENUM_TARGET = 17 } }\n");
                    run();
                    string output = File.ReadAllText(Path.Combine(directory, "Test.Namespace.Win32.constants.cs"));
                    Assert.Equal(new[] { "BOUNDARY_ALIAS:System_Int32:17", "UNRELATED_CONTROL:System_UInt32:5",
                        "ENUM_TARGET:System_Int32:17" }, IncrementalConstantApi(output, backing));
                    Assert.Equal(unrelated, File.ReadAllText(Path.Combine(directory, "Other.headerConstants.cs")));
                });
        }

        [Fact]
        public void HeaderAssociatedGlobals_SignedLimitStillRejectsUnsignedOrdinaryOverlap()
        {
            const string globals = "namespace Test.Namespace.Win32 { public static partial class Apis { " +
                "public const long SIGNED_LIMIT = 0x7fffffffffffffff; } }\n";
            WithHeaderGlobals(globals, "#define SIGNED_LIMIT (0x7fffffffffffffff)\n", new(), (directory, run) =>
            {
                Assert.Contains("conflicts with ordinary constant", Assert.Throws<InvalidOperationException>(run).Message);
                string ordinary = File.ReadAllText(Path.Combine(directory, "Test.Namespace.Win32.constants.cs"));
                Assert.Equal(new[] { "SIGNED_LIMIT:System_UInt64:9223372036854775807" }, IncrementalConstantApi(ordinary));
                Assert.Equal(globals, File.ReadAllText(Path.Combine(directory, "Test.headerGlobals.cs")));
            });
        }

        [Fact]
        public void CompilerOnlyConstants_DoNotEnableOrdinaryAliases()
        {
            WithHeaderGlobals(string.Empty, "#define COMPILER_ALIAS COMPILER_ONLY\n" +
                "#define CHAINED_ALIAS COMPILER_ALIAS\n#define STALE_ALIAS STALE_TARGET\n#define UNRELATED_CONTROL 5\n",
                new(), (directory, run) =>
                {
                    string backing = "namespace Other.Owner { public static partial class Apis { public const int COMPILER_ONLY = 7; } }\n";
                    string backingPath = Path.Combine(directory, "Other.headerConstants.cs");
                    File.WriteAllText(backingPath, backing);
                    string output = Path.Combine(directory, "Test.Namespace.Win32.constants.cs");
                    File.WriteAllText(output, "namespace Test.Namespace.Win32 { public static partial class Apis { public const uint STALE_TARGET = 8; } }\n");
                    run();
                    string first = File.ReadAllText(output);
                    Assert.DoesNotContain("COMPILER_ALIAS", first);
                    Assert.DoesNotContain("CHAINED_ALIAS", first);
                    Assert.DoesNotContain("STALE_ALIAS", first);
                    Assert.Equal(new[] { "UNRELATED_CONTROL:System_UInt32:5" }, IncrementalConstantApi(first));
                    run();
                    Assert.Equal(first, File.ReadAllText(output));
                    Assert.Equal(backing, File.ReadAllText(backingPath));
                });
        }

        [Theory]
        [InlineData(".cs")]
        [InlineData(".headerGlobals.cs")]
        public void PublicConstants_SharedCompilerNameStillEnablesTypedForwardAlias(string suffix)
        {
            WithHeaderGlobals(string.Empty, "#define FORWARD_ALIAS PUBLIC_TARGET\n", new(), (directory, run) =>
            {
                string publicSource = "namespace Test.Namespace.Win32 { public static partial class Apis { public const uint PUBLIC_TARGET = 0xffffffff; } }\n";
                string publicPath = Path.Combine(directory, "Public" + suffix);
                File.WriteAllText(publicPath, publicSource);
                string backing = "namespace Other.Owner { public static partial class Apis { public const int PUBLIC_TARGET = 7; } }\n";
                string backingPath = Path.Combine(directory, "Other.headerConstants.cs");
                File.WriteAllText(backingPath, backing);
                run();
                string output = Path.Combine(directory, "Test.Namespace.Win32.constants.cs");
                string first = File.ReadAllText(output);
                Assert.Contains("public const uint FORWARD_ALIAS = PUBLIC_TARGET;", first);
                Assert.Equal(new[]
                {
                    "FORWARD_ALIAS:System_UInt32:4294967295",
                    "PUBLIC_TARGET:System_UInt32:4294967295",
                }, IncrementalConstantApi(first, publicSource));
                run();
                Assert.Equal(first, File.ReadAllText(output));
                Assert.Equal(publicSource, File.ReadAllText(publicPath));
                Assert.Equal(backing, File.ReadAllText(backingPath));
            });
        }

        [Fact]
        public void OrdinaryConstants_StillEnableFollowingAliases()
        {
            WithHeaderGlobals(string.Empty, "#define PUBLIC_TARGET 0xffffffff\n#define PUBLIC_ALIAS PUBLIC_TARGET\n",
                new(), (directory, run) =>
                {
                    run();
                    string output = File.ReadAllText(Path.Combine(directory, "Test.Namespace.Win32.constants.cs"));
                    Assert.Equal(new[]
                    {
                        "PUBLIC_TARGET:System_UInt32:4294967295",
                        "PUBLIC_ALIAS:System_UInt32:4294967295",
                    }, IncrementalConstantApi(output));
                });
        }

        [Fact]
        public void HeaderAssociatedGlobals_ForwardAliasSurvivesRepeatedConstantsScrape()
        {
            const string globals = "namespace Test.Namespace.Win32 { public static partial class Apis { " +
                "public const uint SHARED_CONTROL = 0xffffffff; } }\n";
            WithHeaderGlobals(globals, "#define FORWARD_ALIAS SHARED_CONTROL\n#define SHARED_CONTROL 0xffffffff\n",
                new(), (directory, run) =>
                {
                    run();
                    string first = File.ReadAllText(Path.Combine(directory, "Test.Namespace.Win32.constants.cs"));
                    File.WriteAllText(Path.Combine(directory, "first-ordinary-output.raw"), first);
                    File.Copy(Path.Combine(directory, "Test.headerGlobals.cs"), Path.Combine(directory, "first-fallback.raw"));
                    string[] firstApi = IncrementalConstantApi(first);
                    File.WriteAllLines(Path.Combine(directory, "first-bound-api.raw"), firstApi);
                    run();
                    string second = File.ReadAllText(Path.Combine(directory, "Test.Namespace.Win32.constants.cs"));
                    File.WriteAllText(Path.Combine(directory, "second-ordinary-output.raw"), second);
                    File.Copy(Path.Combine(directory, "Test.headerGlobals.cs"), Path.Combine(directory, "second-fallback.raw"));
                    string[] secondApi = IncrementalConstantApi(second);
                    File.WriteAllLines(Path.Combine(directory, "second-bound-api.raw"), secondApi);
                    Assert.Equal(new[]
                    {
                        "FORWARD_ALIAS:System_UInt32:4294967295",
                        "SHARED_CONTROL:System_UInt32:4294967295",
                    }, firstApi);
                    Assert.Equal(firstApi, secondApi);
                    Assert.Equal(first, second);
                });
        }

        private static string[] IncrementalConstantApi(string source, params string[] companions)
        {
            return ConstantApi("Test.Namespace.Win32", source, companions);
        }

        private static string[] ConstantApi(string ownerNamespace, string source, params string[] companions)
        {
            var compilation = CSharpCompilation.Create("IncrementalConstantApi",
                new[] { source }.Concat(companions).Select(text => CSharpSyntaxTree.ParseText(text)),
                new[] { MetadataReference.CreateFromFile(typeof(object).Assembly.Location) },
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            Assert.Empty(compilation.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));
            return compilation.GetTypeByMetadataName(ownerNamespace + ".Apis").GetMembers().OfType<IFieldSymbol>()
                .Select(field => field.Name + ":" + field.Type.SpecialType + ":" +
                    Convert.ToString(field.ConstantValue, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        }

        [Fact]
        public void HeaderAssociatedGlobals_KeepOrdinaryDeclarationOrderAndUnmatchedFallback()
        {
            const string shared = "public const uint SHARED_CONTROL = 4294967295;";
            string globals = "// Retain the complete configured preamble.\nusing System;\nnamespace Test.Namespace.Win32\n{\n" +
                "    public static partial class Apis\n    {\n        " + shared +
                "\n        public const uint HEADER_ONLY = 42;\n    }\n}\n";
            WithHeaderGlobals(globals, "#define BEFORE_CONTROL 11\n#define SHARED_CONTROL 0xffffffff\n" +
                "#define AFTER_CONTROL 12\n#define ALIAS_CONTROL HEADER_ONLY\n", new(), (directory, run) =>
            {
                run();
                string ordinary = File.ReadAllText(Path.Combine(directory, "Test.Namespace.Win32.constants.cs"));
                Assert.Contains(shared.Replace("4294967295", "0xffffffff"), ordinary);
                Assert.True(ordinary.IndexOf("BEFORE_CONTROL", StringComparison.Ordinal) <
                    ordinary.IndexOf("SHARED_CONTROL", StringComparison.Ordinal));
                Assert.True(ordinary.IndexOf("SHARED_CONTROL", StringComparison.Ordinal) <
                    ordinary.IndexOf("AFTER_CONTROL", StringComparison.Ordinal));
                Assert.Contains("public const uint ALIAS_CONTROL = HEADER_ONLY;", ordinary);
                Assert.Equal(globals,
                    File.ReadAllText(Path.Combine(directory, "Test.headerGlobals.cs")));
            });
        }

        [Theory]
        [InlineData("uint", "8", "")]
        [InlineData("int", "7", "")]
        [InlineData("uint", "7", "[Obsolete(\"header annotation\")]")]
        public void HeaderAssociatedGlobals_ConflictingFallbackIsNotSilentlyDiscarded(string type, string value, string annotation)
        {
            string globals = "using System;\nnamespace Test.Namespace.Win32 { public static partial class Apis { " +
                annotation + "public const " + type + " SHARED_CONTROL = " + value + "; } }\n";
            WithHeaderGlobals(globals, "#define SHARED_CONTROL 7\n", new(), (directory, run) =>
            {
                var error = Assert.Throws<InvalidOperationException>(run);
                Assert.Contains("conflicts with ordinary constant", error.Message);
                Assert.Equal(globals, File.ReadAllText(Path.Combine(directory, "Test.headerGlobals.cs")));
            });
        }

        [Fact]
        public void HeaderAssociatedGlobals_EquivalentAnnotationRemainsOnOrdinaryOwner()
        {
            const string globals = "using System;\nnamespace Test.Namespace.Win32 { public static partial class Apis { " +
                "[Obsolete(\"matching annotation\")]public const uint SHARED_CONTROL = 7; } }\n";
            WithHeaderGlobals(globals, "#define BEFORE_CONTROL 1\n#define SHARED_CONTROL 7\n",
                new() { ["SHARED_CONTROL"] = "Obsolete(\"matching annotation\")" }, (directory, run) =>
            {
                run();
                string ordinary = File.ReadAllText(Path.Combine(directory, "Test.Namespace.Win32.constants.cs"));
                Assert.Contains("[Obsolete(\"matching annotation\")]", ordinary);
                Assert.Contains("public const uint SHARED_CONTROL = 7;", ordinary);
                Assert.Equal(globals, File.ReadAllText(Path.Combine(directory, "Test.headerGlobals.cs")));
            });
        }

        [Fact]
        public void HeaderAssociatedGlobals_AnnotationAliasesCannotDiscardDifferentBoundAttribute()
        {
            const string globals = "using Mark = System.CLSCompliantAttribute;\nnamespace Test.Namespace.Win32 { " +
                "public static partial class Apis { [Mark(true)]public const uint SHARED_CONTROL = 7; } }\n";
            WithHeaderGlobals(globals, "#define SHARED_CONTROL 7\n", new() { ["SHARED_CONTROL"] = "Mark(true)" },
                (directory, run) =>
                {
                    Assert.Throws<InvalidOperationException>(run);
                    Assert.Equal(globals, File.ReadAllText(Path.Combine(directory, "Test.headerGlobals.cs")));
                }, "using Mark = System.Runtime.InteropServices.ComVisibleAttribute;");
        }

        [Fact]
        public void HeaderAssociatedGlobals_AnnotationMustBeBoundBeforeConsumingFallback()
        {
            const string globals = "namespace Test.Namespace.Win32 { public static partial class Apis { " +
                "[Unresolved]public const uint SHARED_CONTROL = 7; } }\n";
            WithHeaderGlobals(globals, "#define SHARED_CONTROL 7\n", new() { ["SHARED_CONTROL"] = "Unresolved" },
                (directory, run) =>
                {
                    Assert.Throws<InvalidOperationException>(run);
                    Assert.Equal(globals, File.ReadAllText(Path.Combine(directory, "Test.headerGlobals.cs")));
                });
        }

        private static void WithHeaderGlobals(string globals, string header, Dictionary<string, string> attributes,
            Action<string, Action> assertion, string constantsHeaderText = "using System;", string ownerNamespace = "Test.Namespace.Win32")
        {
            string directory = Path.Combine(AppContext.BaseDirectory, "constant-ownership-cases", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, "Test.headerGlobals.cs"), globals);
            string input = Path.Combine(directory, "input.h");
            File.WriteAllText(input, header);
            assertion(directory, () => ConstantsScraper.ScrapeConstants(Array.Empty<string>(), ownerNamespace, directory,
                constantsHeaderText, new(), new() { [input] = ownerNamespace }, new(), new(), new(), attributes));
        }

        [Theory]

        // No multicharacter literals = no change
        [InlineData(
            "0x3231564E, 0x0000, 0x0010, 0x80, 0x00, 0x00, 0xaa, 0x00, 0x38, 0x9b, 0x71",
            "0x3231564E, 0x0000, 0x0010, 0x80, 0x00, 0x00, 0xaa, 0x00, 0x38, 0x9b, 0x71"
        )]
        [InlineData(
            "842094158, 0, 16, 128, 0, 0, 170, 0, 56, 155, 113",
            "842094158, 0, 16, 128, 0, 0, 170, 0, 56, 155, 113"
        )]
        [InlineData(
            "0x3231564E, 0, 16, 128, 0, 0, 0xaa, 0, 56, 155, 113",
            "0x3231564E, 0, 16, 128, 0, 0, 0xaa, 0, 56, 155, 113"
        )]

        // Multicharacter literals with varying amounts of leading/trailing space are
        // transformed into hexadecimal constants
        [InlineData(
            "'802P', 0x0000, 0x0010, 0x80, 0x00, 0x00, 0xaa, 0x00, 0x38, 0x9b, 0x71",
            "0x38303250, 0x0000, 0x0010, 0x80, 0x00, 0x00, 0xaa, 0x00, 0x38, 0x9b, 0x71"
        )]
        [InlineData(
            "'802P' , 0x0000, 0x0010, 0x80, 0x00, 0x00, 0xaa, 0x00, 0x38, 0x9b, 0x71",
            "0x38303250, 0x0000, 0x0010, 0x80, 0x00, 0x00, 0xaa, 0x00, 0x38, 0x9b, 0x71"
        )]
        [InlineData(
            "     '802P', 0x0000, 0x0010, 0x80, 0x00, 0x00, 0xaa, 0x00, 0x38, 0x9b, 0x71",
            "0x38303250, 0x0000, 0x0010, 0x80, 0x00, 0x00, 0xaa, 0x00, 0x38, 0x9b, 0x71"
        )]
        public void GetCanonicalGuidConstantIntegerArgs_VariousGuidConstantForms_CanonicalFormReturned(string actual, string expected)
        {
            // Arrange
            var implType = typeof(ConstantsScraper).GetNestedType("ConstantsScraperImpl", BindingFlags.NonPublic);
            var implInstance = Activator.CreateInstance(implType, true);
            var method = implType.GetMethod("GetCanonicalGuidConstantIntegerArgs", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.InvokeMethod);

            // Act
            actual = method.Invoke(implInstance, new object[] { actual }) as string;

            // Assert
            Assert.Equal(expected, actual);
        }

        [Theory]
        [InlineData("MAKEINTRESOURCE(19)", "[NativeTypeName(\"LPCWSTR\")]", "public const ushort TEST_RESOURCE = 19;")]
        [InlineData("MAKEINTRESOURCE(0)", "[NativeTypeName(\"LPCWSTR\")]", "public const ushort TEST_RESOURCE = 0;")]
        [InlineData("MAKEINTRESOURCE(-42)", "[NativeTypeName(\"LPCWSTR\")]", "public const ushort TEST_RESOURCE = unchecked((ushort) -42);")]
        [InlineData("MAKEINTRESOURCEA(1)", "[NativeTypeName(\"LPCSTR\")]", "public const ushort TEST_RESOURCE = 1;")]
        public void ScrapeConstantsFromTraversedFiles_MakeIntResourceConstantsPresent_UnsignedShortIntegersWritten(string actual, string expectedAttribute, string expectedConst)
        {
            // Arrange
            var mockFileSystem = new MockFileSystem(new Dictionary<string, MockFileData>
            {
                {
                    @"C:\test.h",
                    new MockFileData(
                        @$"
                        /* test.h */
                        #define TEST_RESOURCE {actual}
                        @"
                    )
                }
            });
            var fileMap = new Dictionary<string, string>(new[] {
                new KeyValuePair<string, string>("test.h", "Test.Namespace.Win32")
            });

            // Act
            {
                using var scraper = new TestableConstantsScraper(mockFileSystem);
                scraper.ScrapeConstantsFromTraversedFiles(fileMap);
            }

            // Assert
            Assert.Collection(mockFileSystem.GetFile("output.txt").TextContents.Split("\n"),
                e => { },
                e => { /* namespace */ },
                e => { /* { */ },
                e => { /*   class */ },
                e => { /*   { */ },
                e => Assert.Equal(expectedAttribute, e.Trim()),
                e => Assert.Equal(expectedConst, e.Trim()),
                e => { },
                e => { /*   } */ },
                e => { /* } */ },
                e => { }
            );
        }

        private class TestableConstantsScraper : IDisposable
        {
            private readonly object _instance;
            private readonly System.Reflection.MethodInfo _scrapeConstantsFromTraversedFiles;
            private bool _disposed;

            public TestableConstantsScraper(MockFileSystem mockFileSystem)
            {
                var scraperImplType = typeof(ConstantsScraper).GetNestedType("ConstantsScraperImpl", BindingFlags.NonPublic);
                this._scrapeConstantsFromTraversedFiles = scraperImplType.GetMethod("ScrapeConstantsFromTraversedFiles", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.InvokeMethod);
                this._instance = Activator.CreateInstance(scraperImplType, true);

                var fileSystemProperty = scraperImplType.GetProperty("_fileSystem", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.SetProperty);
                fileSystemProperty.SetValue(this._instance, mockFileSystem);

                var scraperOutputDirField = scraperImplType.GetField("scraperOutputDir", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.SetField);
                scraperOutputDirField.SetValue(this._instance, @"C:\");

                var regexHelperField = scraperImplType.GetField("regexConstHelper", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.SetField);
                regexHelperField.SetValue(this._instance, Mock.Of<IRegexConstHelper>());

                var writtenConstants = new Dictionary<string, string>();
                var writtenConstantsField = scraperImplType.GetField("writtenConstants", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.SetField);
                writtenConstantsField.SetValue(this._instance, writtenConstants);

                var requiredNamespaces = new WildcardDictionary(new());
                var requiredNamespacesField = scraperImplType.GetField("requiredNamespaces", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.SetField);
                requiredNamespacesField.SetValue(this._instance, requiredNamespaces);

                var scannedNamesToNamespaces = new Dictionary<string, string>();
                var scannedNamesToNamespacesField = scraperImplType.GetField("scannedNamesToNamespaces", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.SetField);
                scannedNamesToNamespacesField.SetValue(this._instance, scannedNamesToNamespaces);

                var enumMemberNameToEnumObj = new Dictionary<string, List<EnumObject>>();
                var enumMemberNameToEnumObjField = scraperImplType.GetField("enumMemberNameToEnumObj", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.SetField);
                enumMemberNameToEnumObjField.SetValue(this._instance, enumMemberNameToEnumObj);

                var outputStream = mockFileSystem.File.OpenWrite("output.txt");
                var constantWriter = new ConstantWriter(outputStream, "Test.Namespace.Win32", "", new());
                var namespacesToConstantWriters = new Dictionary<string, IConstantWriter>()
                {
                    { "Test.Namespace.Win32", constantWriter }
                };
                var namespacesToConstantWritersField = scraperImplType.GetField("namespacesToConstantWriters", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.SetField);
                namespacesToConstantWritersField.SetValue(this._instance, namespacesToConstantWriters);
            }

            public void ScrapeConstantsFromTraversedFiles(Dictionary<string, string> fileMap)
            {
                this._scrapeConstantsFromTraversedFiles.Invoke(this._instance, new[] { fileMap });
            }

            protected virtual void Dispose(bool disposing)
            {
                if (!this._disposed)
                {
                    if (disposing)
                    {
                        ((IDisposable)this._instance).Dispose();
                    }

                    this._disposed = true;
                }
            }

            public void Dispose()
            {
                this.Dispose(disposing: true);
                GC.SuppressFinalize(this);
            }
        }
    }
}
