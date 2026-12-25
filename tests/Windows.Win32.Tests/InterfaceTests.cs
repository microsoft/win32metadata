using System.Collections.Generic;
using System.IO;
using System.Linq;
using ICSharpCode.Decompiler.TypeSystem;
using MetadataUtils;
using Xunit;

namespace Windows.Win32.Tests
{
    public class InterfaceTests
    {
        private DecompilerTypeSystem typeSystem;

        public InterfaceTests()
        {
            this.typeSystem = DecompilerUtils.LoadDecompilerTypeSystem(TestCommon.TestUtils.Win32WinmdPath);
        }

        [Fact]
        public void IsFormatSupportedMeasuresTheInputBufferInBytes()
        {
            var type = DecompilerUtils.GetSelfDefinedWinmdToplevelTypes(this.typeSystem)
                .Single(type => type.FullName == "Windows.Win32.Media.KernelStreaming.IKsFormatSupport");
            var method = type.Methods.Single(method => method.Name == "IsFormatSupported");
            var attributes = method.Parameters.Single(parameter => parameter.Name == "pKsFormat").GetAttributes().ToArray();

            Assert.Contains(attributes, attribute => attribute.AttributeType.Name == "InAttribute");
            Assert.DoesNotContain(attributes, attribute => attribute.AttributeType.Name == "OutAttribute");
            Assert.DoesNotContain(attributes, attribute => attribute.AttributeType.Name == "NativeArrayInfoAttribute");
            var size = attributes.Single(attribute => attribute.AttributeType.Name == "MemorySizeAttribute");
            var index = (short)size.NamedArguments.Single(argument => argument.Name == "BytesParamIndex").Value;
            Assert.Equal("cbFormat", method.Parameters[index].Name);
        }

        [Theory]
        [MemberData(nameof(GetInterfaceData))]
        public void Interface_Layouts_Correct(InterfaceInfo info)
        {
            var winmdInterface = WinmdTestUtils.GetInterfaceInfo(this.typeSystem, info.Name);
            var jsonText = Newtonsoft.Json.JsonConvert.SerializeObject(winmdInterface, formatting: Newtonsoft.Json.Formatting.Indented);
            System.Diagnostics.Debug.WriteLine($"Read {info.Name} from winmd as:\n{jsonText}");

            Assert.Equal(info.Name, winmdInterface.Name);
            Assert.Equal(info.Methods.Length, winmdInterface.Methods.Length);

            for (int i = 0; i < winmdInterface.Methods.Length; i++)
            {
                Assert.Equal(info.Methods[i], winmdInterface.Methods[i]);
            }
        }

        public static IEnumerable<object[]> GetInterfaceData()
        {
            var jsonPath = TestCommon.TestUtils.GetAssetFile("InterfacesToVerify.json");
            var interfaceItems = Newtonsoft.Json.JsonConvert.DeserializeObject<InterfaceInfo[]>(File.ReadAllText(jsonPath));
            foreach (var item in interfaceItems)
            {
                yield return new object[] { item };
            }
        }
    }
}
