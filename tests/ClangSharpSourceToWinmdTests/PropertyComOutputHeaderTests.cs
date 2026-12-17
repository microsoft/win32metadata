using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ClangSharpSourceToWinmdTests
{
    [TestClass]
    public class PropertyComOutputHeaderTests
    {
        internal static readonly string[] PropertyFunctions =
        {
            "PSCreateAdapterFromPropertyStore::ppv", "PSCreateDelayedMultiplexPropertyStore::ppv",
            "PSCreateMultiplexPropertyStore::ppv", "PSCreatePropertyChangeArray::ppv",
            "PSCreatePropertyStoreFromObject::ppv", "PSCreatePropertyStoreFromPropertySetStorage::ppv",
            "PSCreateSimplePropertyChange::ppv", "PSEnumeratePropertyDescriptions::ppv",
            "PSGetItemPropertyHandler::ppv", "PSGetItemPropertyHandlerWithCreateObject::ppv",
            "PSGetPropertyDescription::ppv", "PSGetPropertyDescriptionByName::ppv",
            "PSGetPropertyDescriptionListFromString::ppv", "PSGetPropertySystem::ppv",
            "PSPropertyBag_ReadUnknown::ppv", "PSCreateMemoryPropertyStore::ppv",
        };
        internal static readonly string[] ItemFunctions =
        {
            "SHGetPropertyStoreFromIDList::ppv", "SHGetPropertyStoreFromParsingName::ppv",
        };
        internal static readonly (string Owner, string[] Selectors)[] Owners =
        {
            ("propsys.h", PropertyFunctions),
            ("ShObjIdl_core.h", ItemFunctions),
            ("shellapi.h", new[] { "SHGetPropertyStoreForWindow::ppv" }),
            ("Shlwapi.h", new[] { "SHGetViewStatePropertyBag::ppv" }),
        };
        internal static readonly string[] Selectors = Owners.SelectMany(owner => owner.Selectors).ToArray();

        [TestMethod]
        public void CompleteOwnerInventory_IdentifiesTwentyExactRecords()
        {
            string[] records = SdkBaseline.OriginalComRecords;
            Assert.AreEqual(20, Selectors.Length);
            foreach (string selector in Selectors) CollectionAssert.Contains(records, selector + "=[ComOutPtr]");

            var otherRecords = new Dictionary<string, string[]>
            {
                ["propsys.h"] = Array.Empty<string>(),
                ["ShObjIdl_core.h"] = new[] { "SHCreateAssociationRegistration::ppv", "SHCreateDefaultExtractIcon::ppv",
                    "SHAssocEnumHandlersForProtocolByApplication::enumHandlers", "IShellMenu::GetShellFolder::ppv" }
                    .Concat(ShellItemComOutputHeaderTests.ItemFunctions).Concat(ShellItemComOutputHeaderTests.TransferMethods).ToArray(),
                ["shellapi.h"] = new[] { "AssocCreateForClasses::ppv", "SHGetImageList::ppvObj" },
                ["Shlwapi.h"] = new[] { "AssocCreate::ppv", "IUnknown_GetSite::ppv",
                    "IUnknown_QueryService::ppvOut", "QISearch::ppv" },
            };
            foreach (var owner in Owners)
            {
                string text = SdkBaseline.ReadOriginal("RecompiledIdlHeaders/um/" + owner.Owner);
                string[] owned = records.Where(record =>
                {
                    string[] parts = record.Split('=')[0].Split("::");
                    if (parts.Length == 2) return Regex.IsMatch(text, FunctionPattern(record.Split('=')[0]));
                    Match definition = Regex.Match(text, @"#ifndef __" + Regex.Escape(parts[0]) +
                        @"_INTERFACE_DEFINED__[\s\S]+?#endif\s+/\* __" + Regex.Escape(parts[0]) + @"_INTERFACE_DEFINED__ \*/");
                    return definition.Success && Regex.IsMatch(definition.Value,
                        @"virtual HRESULT STDMETHODCALLTYPE " + Regex.Escape(parts[1]) + @"\([^;]+\b" + Regex.Escape(parts[2]) + @"\b");
                }).ToArray();
                CollectionAssert.AreEquivalent(owner.Selectors.Concat(otherRecords[owner.Owner])
                    .Select(selector => selector + "=[ComOutPtr]").ToArray(), owned, owner.Owner);
                foreach (string selector in owner.Selectors)
                    Assert.AreEqual(1, Regex.Matches(text, FunctionPattern(selector)).Count, selector);
            }
            foreach (string owner in new[] { "ShObjIdl.h", "ShlObj_core.h", "ShlObj.h",
                "PropIdl.h", "PropIdlBase.h", "propvarutil.h", "propapi.h" })
            {
                string text = SdkBaseline.ReadOriginal("RecompiledIdlHeaders/um/" + owner);
                foreach (string selector in Selectors)
                    Assert.AreEqual(0, Regex.Matches(text, FunctionPattern(selector)).Count, owner + ": " + selector);
            }
            foreach (var owner in new[] { ("propsys.idl", PropertyFunctions), ("ShObjIdl_core.idl", ItemFunctions) })
            {
                string idl = SdkBaseline.ReadOriginal("RecompiledIdlHeaders/um/" + owner.Item1);
                foreach (string selector in owner.Item2)
                    Assert.AreEqual(1, Regex.Matches(idl, @"cpp_quote\(""" + FunctionPattern(selector)).Count, selector);
            }
            string sdkUm = Path.Combine(LastErrorHeaderTests.SdkPackagePath(), "c", "include", "10.0.28000.0", "um");
            foreach (string owner in new[] { "shellapi.idl", "Shlwapi.idl" })
                Assert.IsFalse(File.Exists(Path.Combine(sdkUm, owner)), "Genuinely header-only owner: " + owner);
        }

        [TestMethod]
        public void NativeEdits_OnlyChangeSelectedSalBytes()
            => AssertNativeEditBytes(new[] { "propsys.idl", "shellapi.h", "Shlwapi.h" }, historical: false);

        [TestMethod]
        public void GeneratedHeaders_KeepSelectedSal()
            => AssertNativeEditBytes(new[] { "propsys.h" }, historical: true);

        private static void AssertNativeEditBytes(IEnumerable<string> owners, bool historical)
        {
            foreach (string owner in owners)
            {
                string original = SdkBaseline.ReadOriginal("RecompiledIdlHeaders/um/" + owner, checkoutBytes: true);
                Assert.IsTrue(original.All(character => character <= 127), owner);
                string[] selectors = owner.StartsWith("propsys", StringComparison.Ordinal) ? PropertyFunctions :
                    Owners.Single(entry => entry.Owner == owner).Selectors;
                string expected = original;
                foreach (string selector in selectors)
                {
                    string pattern = owner.EndsWith(".idl", StringComparison.Ordinal) ?
                        @"cpp_quote\(""" + FunctionPattern(selector) : FunctionPattern(selector);
                    Match declaration = Regex.Match(expected, pattern);
                    Assert.IsTrue(declaration.Success, selector);
                    Assert.AreEqual(1, Regex.Matches(declaration.Value, "_Outptr_").Count, selector);
                    expected = expected.Replace(declaration.Value, declaration.Value.Replace("_Outptr_", "_COM_Outptr_"));
                }
                if (!owner.StartsWith("propsys", StringComparison.Ordinal))
                    expected = ShellComOutputHeaderTests.PatchOwner(owner, expected);
                if (historical)
                    SdkBaseline.AssertGeneratedComOutputs("um/" + owner, expected);
                else
                    CollectionAssert.AreEqual(Encoding.ASCII.GetBytes(expected),
                        File.ReadAllBytes(Path.Combine(LastErrorHeaderTests.RepositoryRoot(), "generation", "WinSDK",
                            "RecompiledIdlHeaders", "um", owner)),
                        "No encoding, newline or unrelated native changes: " + owner);
            }
            // The shell family's byte audit includes both adjacent property functions in both native owners.
        }

        [DataTestMethod]
        [DataRow("i686-pc-windows-msvc")]
        [DataRow("x86_64-pc-windows-msvc")]
        [DataRow("aarch64-pc-windows-msvc")]
        public void ShippedNativeDeclarations_HeaderOnlyPreservesEveryFinalMetadataByte(string target)
            => AssertShippedDeclarations(target, Path.Combine(LastErrorHeaderTests.RepositoryRoot(),
                "generation", "WinSDK", "RecompiledIdlHeaders", "um"));

        internal static void AssertShippedDeclarations(string target, string headers)
        {
            const string prefix = @"
#define PSSTDAPI HRESULT __stdcall
#define SHSTDAPI HRESULT __stdcall
#define LWSTDAPI HRESULT __stdcall
typedef long HRESULT;
typedef unsigned long DWORD;
typedef unsigned int UINT;
typedef int BOOL;
typedef unsigned short WCHAR;
typedef const WCHAR* PCWSTR;
typedef const WCHAR* LPCWSTR;
typedef void* HWND;
struct GUID { unsigned long Data1; unsigned short Data2, Data3; unsigned char Data4[8]; };
typedef const GUID& REFIID;
struct PROPERTYKEY { GUID fmtid; DWORD pid; };
typedef const PROPERTYKEY& REFPROPERTYKEY;
struct PROPVARIANT { unsigned short vt; };
typedef const PROPVARIANT& REFPROPVARIANT;
struct ITEMIDLIST { unsigned short cb; };
typedef const ITEMIDLIST* PCIDLIST_ABSOLUTE;
enum GETPROPERTYSTOREFLAGS { GPS_DEFAULT = 0 };
enum PKA_FLAGS { PKA_SET = 0 };
enum PROPDESC_ENUMFILTER { PDEF_ALL = 0 };
struct IUnknown { virtual HRESULT __stdcall QueryInterface(REFIID riid, _COM_Outptr_ void** ppvObject) = 0; };
struct IPropertyStore : IUnknown {};
struct IDelayedPropertyStoreFactory : IUnknown {};
struct IPropertySetStorage : IUnknown {};
struct IPropertyBag : IUnknown {};
struct IBindCtx : IUnknown {};
";
            using var fixture = new LastErrorHeaderTests.Fixture();
            var remaps = Selectors.ToDictionary(selector => selector, _ => "[ComOutPtr]", StringComparer.Ordinal);
            string mappings = File.ReadAllText(Path.Combine(LastErrorHeaderTests.RepositoryRoot(),
                "generation", "WinSDK", "libMappings.rsp"));
            string imports = "--with-librarypath\n" + string.Join("\n", Selectors.Select(selector =>
                mappings.Split('\n').Single(line => line.StartsWith(selector.Split("::")[0] + "=", StringComparison.Ordinal)).Trim()));
            var result = fixture.Scrape(prefix + Declarations(legacy: true), target, sal: true, libraryPath: "", extraSettings: imports);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            byte[] expected = File.ReadAllBytes(fixture.Emit(remaps));
            result = fixture.Scrape(prefix + Declarations(legacy: false), target, sal: true, libraryPath: "", extraSettings: imports);
            Assert.AreEqual(0, result.ExitCode, result.Output);
            string output = fixture.Emit();
            ShellItemComOutputHeaderTests.AssertFinalFacts(output, Selectors);
            CollectionAssert.AreEqual(expected, File.ReadAllBytes(output));
            CollectionAssert.AreEqual(expected, File.ReadAllBytes(fixture.Emit(remaps)));

            string Declarations(bool legacy)
            {
                string declarations = "";
                foreach (var owner in Owners)
                {
                    string text = legacy ? SdkBaseline.ReadOriginal("RecompiledIdlHeaders/um/" + owner.Owner) :
                        File.ReadAllText(Path.Combine(headers, owner.Owner));
                    foreach (string selector in owner.Selectors)
                    {
                        var matches = Regex.Matches(text, FunctionPattern(selector));
                        Assert.AreEqual(1, matches.Count, selector);
                        declarations += matches[0].Value + "\n";
                        Assert.IsFalse(text.Contains(selector.Split("::")[0] + "_Proxy(", StringComparison.Ordinal));
                    }
                }
                return declarations;
            }
        }

        private static string FunctionPattern(string selector) => @"(?:PSSTDAPI|SHSTDAPI|LWSTDAPI|STDAPI)\s+" +
            Regex.Escape(selector.Split("::")[0]) + @"\([^;]+;";
    }
}
