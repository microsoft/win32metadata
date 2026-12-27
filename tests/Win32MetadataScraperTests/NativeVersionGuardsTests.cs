using System;
using System.IO;
using System.Text.RegularExpressions;
using Win32MetadataScraper;
using Xunit;

namespace Win32MetadataScraperTests
{
    public class NativeVersionGuardsTests
    {
        private const string Definitions = """
            #define NTDDI_VERSION 0x0A000010
            #define NTDDI_WIN10_RS4 0x0A000005
            #define NTDDI_WIN10_RS5 0x0A000006
            #define NTDDI_WIN10_MN 0x0A000009
            #define NTDDI_WIN11_GE 0x0A000010
            #define WINAPI_FAMILY_PARTITION(x) 1

            """;

        [Theory]
        [InlineData("i686-pc-windows-msvc")]
        [InlineData("x86_64-pc-windows-msvc")]
        [InlineData("aarch64-pc-windows-msvc")]
        public void NestedGuardsApplyToWholeDeclarationsOnly(string target)
        {
            string output = Generate("""
                #if (NTDDI_VERSION >= NTDDI_WIN10_RS4)
                #if WINAPI_FAMILY_PARTITION(1)
                void Earlier(void);
                #if NTDDI_WIN11_GE <= \
                    NTDDI_VERSION
                void Latest(void);
                #endif
                void AlsoEarlier(void);
                #endif
                #endif
                void Unguarded(void);
                """, target: target);
            Assert.Equal(3, Regex.Matches(output, "SupportedOSPlatform").Count);
            AssertFloor(output, "Earlier", 17134);
            AssertFloor(output, "Latest", 26100);
            AssertFloor(output, "AlsoEarlier", 17134);
        }

        [Fact]
        public void ExplicitMinimumWinsUntilRemovedAndInferenceIsOptIn()
        {
            const string header = """
                #if NTDDI_VERSION >= NTDDI_WIN10_RS4
                void VirtualAlloc2(void);
                #endif
                """;
            string configured = Generate(header, settings: "--with-attribute\nVirtualAlloc2=SupportedOSPlatform(\"windows10.0.10240\")");
            AssertFloor(configured, "VirtualAlloc2", 10240);
            Assert.Single(Regex.Matches(configured, "SupportedOSPlatform"));
            AssertFloor(Generate(header), "VirtualAlloc2", 17134);
            Assert.DoesNotContain("SupportedOSPlatform", Generate(header, enabled: false));
        }

        [Fact]
        public void UnsupportedConditionsAndRedeclarationsDoNotInventMinima()
        {
            string output = Generate("""
                /* #if NTDDI_VERSION >= NTDDI_WIN10_RS4 */
                void NoGuard(void);
                #if NTDDI_VERSION >= NTDDI_WIN10_RS4 /* alternate
                    feature */ || defined(FEATURE)
                void Alternative(void);
                #endif
                #if NTDDI_VERSION >= NTDDI_WIN10_MN
                void UnknownRelease(void);
                #endif
                #if NTDDI_VERSION >= NTDDI_WIN10_RS5
                void ChangedSignature(int value);
                #elif NTDDI_VERSION >= NTDDI_WIN10_RS4
                void ChangedSignature(void);
                #endif
                #if NTDDI_VERSION < NTDDI_WIN10_RS4
                void OldShape(int value);
                #else
                void OldShape(void);
                #endif
                void Repeated(void);
                #if NTDDI_VERSION >= NTDDI_WIN10_RS4
                void Repeated(void);
                #if NTDDI_VERSION < 0x0A000011
                void Bounded(void);
                #endif
                #endif
                """);
            Assert.Contains("Bounded", output);
            Assert.Contains("Repeated", output);
            Assert.DoesNotContain("SupportedOSPlatform", output);
        }

        [Fact]
        public void RedefinedReleaseIsNotTreatedAsTheSdkConstant()
        {
            string output = Generate("""
                #undef NTDDI_WIN10_RS4
                #define NTDDI_WIN10_RS4 0x0A000008
                #if NTDDI_VERSION >= NTDDI_WIN10_RS4
                void Remapped(void);
                #endif
                """);
            Assert.Contains("Remapped", output);
            Assert.DoesNotContain("SupportedOSPlatform", output);
        }

        [Fact]
        public void InterfaceAndCallbackReceiveTheirOwnMinimum()
        {
            string output = Generate("""
                #if NTDDI_VERSION >= NTDDI_WIN10_RS5
                struct IExample { virtual void Run() = 0; };
                typedef void (*Callback)(int value);
                #endif
                """);
            Assert.Equal(2, Regex.Matches(output, "SupportedOSPlatform").Count);
            AssertFloor(output, "IExample", 17763);
            AssertFloor(output, "Callback", 17763);
        }

        private static void AssertFloor(string source, string name, int build) =>
            Assert.Matches($@"SupportedOSPlatform\(""windows10\.0\.{build}""\)[^;{{}}]*\b{name}\b", source);

        private static string Generate(string header, string settings = "", bool enabled = true,
            string target = "x86_64-pc-windows-msvc")
        {
            string directory = Directory.CreateTempSubdirectory("version-guards-").FullName;
            try
            {
                string include = Path.Combine(directory, "input.h");
                string source = Path.Combine(directory, "main.cpp");
                string output = Path.Combine(directory, "output.cs");
                string rsp = Path.Combine(directory, "settings.rsp");
                File.WriteAllText(include, Definitions + "// caf\u00e9\n" + header + "\n");
                File.WriteAllText(source, "#include \"input.h\"\n");
                File.WriteAllText(rsp, $"""
                    --file
                    {source}
                    --traverse
                    {include}
                    --output
                    {output}
                    --namespace
                    Example
                    --additional=--target={target}
                    --config
                    compatible-codegen
                    {(enabled ? "native-supported-os-inference" : "")}
                    {settings}
                    """);
                string[] args = { Path.Combine(directory, "remaps.rsp"), "@" + rsp };
                int result = (int)typeof(RemapDiscovery).Assembly.EntryPoint.Invoke(null, new object[] { args });
                Assert.True(result >= 0, $"Scraper failed with exit code {result}");
                return File.ReadAllText(output);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }
    }
}
