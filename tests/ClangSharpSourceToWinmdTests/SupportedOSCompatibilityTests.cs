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
        [TestMethod]
        public void OnlyConfiguredAvailability_ReachesFinalWinmd()
        {
            using var fixture = new LastErrorHeaderTests.Fixture();
            var result = fixture.Scrape(@"
#if _WIN32_WINNT >= 0x0601
int __stdcall Example(void);
int __stdcall GuardOnly(void);
#endif
", sal: true, extraSettings: "--additional\n-D_WIN32_WINNT=0x0A00\n" +
                "--with-attribute\nExample=SupportedOSPlatform(\"windows5.1.2600\")");
            Assert.AreEqual(0, result.ExitCode, result.Output);
            using var pe = new PEReader(File.OpenRead(fixture.Emit()));
            var reader = pe.GetMetadataReader();
            string[] Platforms(string name) => EnumAssociationHeaderTests.StringAttributes(reader,
                reader.MethodDefinitions.Select(reader.GetMethodDefinition)
                    .Single(method => reader.GetString(method.Name) == name).GetCustomAttributes(),
                "SupportedOSPlatformAttribute");
            CollectionAssert.AreEqual(new[] { "windows5.1.2600" }, Platforms("Example"));
            Assert.AreEqual(0, Platforms("GuardOnly").Length);
        }
    }
}
