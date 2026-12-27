using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ClangSharpSourceToWinmdTests
{
    [TestClass]
    public class SupportedOSCompatibilityTests
    {
        private const string Settings = "--config\nnative-supported-os-inference\n--additional\n" +
            "-DNTDDI_VERSION=0x0A000010\n-DNTDDI_WIN8=0x06020000\n-DNTDDI_WIN10_RS4=0x0A000005\n" +
            "-DNTDDI_WIN10_CO=0x0A00000B\n-DNTDDI_WIN11_GE=0x0A000010\n";

        [DataTestMethod]
        [DataRow("i686-pc-windows-msvc")]
        [DataRow("x86_64-pc-windows-msvc")]
        [DataRow("aarch64-pc-windows-msvc")]
        public void BuildGuardsFillMissingMinimaWithoutReplacingConfiguredAttributes(string target)
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape("// caf\u00e9\n" + @"
#define WINAPI_FAMILY_PARTITION(x) 1
#define DECLARE_INTERFACE_IID_(name, base, iid) struct __declspec(uuid(iid)) name : base
struct IUnknown { virtual int __stdcall QueryInterface(void*, void**) = 0; };
#if WINAPI_FAMILY_PARTITION(1)
#if (NTDDI_VERSION >= NTDDI_WIN8)
void Legacy(void);
#if NTDDI_VERSION >= NTDDI_WIN10_RS4
void Configured(void);
void Earlier(void);
#if NTDDI_WIN11_GE <= \
    NTDDI_VERSION
void Latest(void);
#endif
void AlsoEarlier(void);
#endif
#if (NTDDI_VERSION >= NTDDI_WIN10_CO)
void Example(void);
DECLARE_INTERFACE_IID_(IExample, IUnknown, ""929BB1AA-725F-433B-ABD7-273075A835F2"") { virtual void __stdcall Run() = 0; };
typedef void (__stdcall *Callback)(int value);
#endif
#endif
#endif
void Unguarded(void);
", target, sal: true, remap: "Renamed", extraSettings: Settings +
                "--with-attribute\nConfigured=SupportedOSPlatform(\"windows10.0.10240\")");
            Assert.AreEqual(0, result.ExitCode, result.Output);
            using var pe = new PEReader(File.OpenRead(fixture.Emit()));
            var reader = pe.GetMetadataReader();
            CollectionAssert.AreEqual(new[] { "windows10.0.10240" }, Platforms(reader, "Configured"));
            CollectionAssert.AreEqual(new[] { "windows10.0.17134" }, Platforms(reader, "Earlier"));
            CollectionAssert.AreEqual(new[] { "windows10.0.26100" }, Platforms(reader, "Latest"));
            CollectionAssert.AreEqual(new[] { "windows10.0.17134" }, Platforms(reader, "AlsoEarlier"));
            CollectionAssert.AreEqual(new[] { "windows10.0.22000" }, Platforms(reader, "Renamed"));
            foreach (string name in new[] { "IExample", "Callback" })
                CollectionAssert.AreEqual(new[] { "windows10.0.22000" }, EnumAssociationHeaderTests.StringAttributes(reader,
                    NativeTypedefHeaderTests.Type(reader, name).GetCustomAttributes(), "SupportedOSPlatformAttribute"), name);
            Assert.AreEqual(0, Platforms(reader, "Legacy").Length);
            Assert.AreEqual(0, Platforms(reader, "Unguarded").Length);
        }

        [TestMethod]
        public void AmbiguousGuardsAndUnrestrictedRedeclarationsDoNotSetMinima()
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape(@"
/* #if NTDDI_VERSION >= NTDDI_WIN10_RS4 */
void NoGuard(void);
#if NTDDI_VERSION >= NTDDI_WIN10_RS4 /* alternate
    feature */ || defined(FEATURE)
void Alternative(void);
#endif
#define NTDDI_WIN10_MN 0x0A000009
#if NTDDI_VERSION >= NTDDI_WIN10_MN
void UnknownRelease(void);
#endif
#if NTDDI_VERSION >= NTDDI_WIN10_CO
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
", sal: true, extraSettings: Settings);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            using var pe = new PEReader(File.OpenRead(fixture.Emit()));
            var reader = pe.GetMetadataReader();
            foreach (string name in new[] { "NoGuard", "Alternative", "UnknownRelease", "ChangedSignature", "OldShape", "Repeated", "Bounded" })
                Assert.AreEqual(0, Platforms(reader, name).Length, name);
        }

        [TestMethod]
        public void RedefinedReleaseDoesNotUseSdkMapping()
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape(@"
#undef NTDDI_WIN10_RS4
#define NTDDI_WIN10_RS4 0x0A000008
#if NTDDI_VERSION >= NTDDI_WIN10_RS4
void Redefined(void);
#endif
", sal: true, extraSettings: Settings);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            using var pe = new PEReader(File.OpenRead(fixture.Emit()));
            Assert.AreEqual(0, Platforms(pe.GetMetadataReader(), "Redefined").Length);
        }

        [TestMethod]
        public void OnlyConfiguredAvailability_ReachesFinalWinmd()
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape(@"
#if NTDDI_VERSION >= NTDDI_WIN10_RS4
int __stdcall Example(void);
int __stdcall GuardOnly(void);
#endif
", sal: true, extraSettings: "--additional\n-DNTDDI_VERSION=0x0A000010\n-DNTDDI_WIN10_RS4=0x0A000005\n" +
                "--with-attribute\nExample=SupportedOSPlatform(\"windows5.1.2600\")");
            Assert.AreEqual(0, result.ExitCode, result.Output);
            using var pe = new PEReader(File.OpenRead(fixture.Emit()));
            var reader = pe.GetMetadataReader();
            CollectionAssert.AreEqual(new[] { "windows5.1.2600" }, Platforms(reader, "Example"));
            Assert.AreEqual(0, Platforms(reader, "GuardOnly").Length);
        }

        private static string[] Platforms(MetadataReader reader, string name) =>
            EnumAssociationHeaderTests.StringAttributes(reader,
                reader.MethodDefinitions.Select(reader.GetMethodDefinition)
                    .Single(method => reader.GetString(method.Name) == name).GetCustomAttributes(),
                "SupportedOSPlatformAttribute");
    }
}
