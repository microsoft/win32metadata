using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ClangSharpSourceToWinmdTests
{
    internal static class SdkBaseline
    {
        // The upstream SDK before any pilots. The tests must work after a squash merge.
        internal const string Revision = "c10005dc7454743f0e66fc79ef6be7f511e36c4f";

        internal static byte[] ReadOriginalBytes(string path)
        {
            var info = new System.Diagnostics.ProcessStartInfo("git")
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            foreach (string argument in new[] { "-C", LastErrorHeaderTests.RepositoryRoot(), "cat-file",
                "--filters", Revision + ":generation/WinSDK/" + path })
                info.ArgumentList.Add(argument);
            using var process = System.Diagnostics.Process.Start(info) ?? throw new InvalidOperationException("Git did not start.");
            using var output = new MemoryStream();
            var error = process.StandardError.ReadToEndAsync();
            process.StandardOutput.BaseStream.CopyTo(output);
            Assert.IsTrue(process.WaitForExit(30000), "Git native fixture timed out.");
            Assert.AreEqual(0, process.ExitCode, error.GetAwaiter().GetResult());
            return output.ToArray();
        }

        internal static string ReadOriginal(string path, bool checkoutBytes = false)
        {
            string text = Encoding.Latin1.GetString(ReadOriginalBytes(path));
            return checkoutBytes ? text : text.Replace("\r\n", "\n");
        }

        internal static void AssertGeneratedComOutputs(string path, string expected)
        {
            // /sal_local also changes unrelated annotations and moves retval to its own carrier.
            // Compare the ordered COM output declarations here; SdkPatchTests replays the entire header.
            static string[] Outputs(string text) => text.Replace("\r\n", "\n").Split('\n')
                .Where(line => line.Contains("_COM_Outptr_", StringComparison.Ordinal))
                .Select(line => line.Replace("_COM_Outptr_retval_", "_COM_Outptr_")).ToArray();
            string actual = File.ReadAllText(Path.Combine(LastErrorHeaderTests.RepositoryRoot(),
                "generation", "WinSDK", "RecompiledIdlHeaders", path), Encoding.Latin1);
            CollectionAssert.AreEqual(Outputs(expected), Outputs(actual), path);
        }

        internal static string[] OriginalComRecords => ReadOriginal("emitter.settings.rsp").Split('\n')
            .Where(line => line.Contains("[ComOutPtr]", StringComparison.Ordinal)).ToArray();

        internal static void AssertSettings(string path, string[] expected)
        {
            string[] actual = File.ReadAllText(Path.Combine(LastErrorHeaderTests.RepositoryRoot(),
                "generation", "WinSDK", path)).Replace("\r\n", "\n").Split('\n');
            for (int i = 0; i < Math.Min(expected.Length, actual.Length); i++)
                if (expected[i] != actual[i])
                    Assert.AreEqual(expected[i], actual[i], $"{path} line {i + 1}");
            Assert.AreEqual(expected.Length, actual.Length, $"{path} line count");
        }

        private static readonly string[] RetiredRecords =
        {
            "RPC_DISPATCH_FUNCTION",
            "CoGetDefaultContext::ppv=[ComOutPtr]",
            "IAddrExclusionControl::GetCurrentAddrExclusionList::ppEnumerator=[ComOutPtr]",
            "IAsyncManager::GetCallContext::pInterface=[ComOutPtr]",
            "IGlobalInterfaceTable::GetInterfaceFromGlobal::ppv=[ComOutPtr]",
            "IInternalUnknown::QueryInternalInterface::ppv=[ComOutPtr]",
            "IMarshal::UnmarshalInterface::ppv=[ComOutPtr]",
            "IRpcChannelBuffer3::GetCallContext::pInterface=[ComOutPtr]",
            "CreateDataCache::ppv=[ComOutPtr]",
            "BindMoniker::ppvResult=[ComOutPtr]",
            "CoGetObject::ppv=[ComOutPtr]",
            "CoGetObjectContext::ppv=[ComOutPtr]",
            "CoGetClassObject::ppv=[ComOutPtr]",
            "CoGetCallContext::ppInterface=[ComOutPtr]",
            "CoGetCancelObject::ppUnk=[ComOutPtr]",
            "CoAllowSetForegroundWindow::lpvReserved=[Reserved]",
            "CoDisableCallCancellation::pReserved=[Reserved]",
            "CoEnableCallCancellation::pReserved=[Reserved]",
            "CoInitialize::pvReserved=[Reserved]",
            "CoInitializeEx::pvReserved=[Reserved]",
            "CoInitializeSecurity::pReserved1=[Reserved]",
            "CoInitializeSecurity::pReserved3=[Reserved]",
            "CoGetClassObject::dwClsContext=[AssociatedEnum(\"CLSCTX\")]",
            "CoInitializeEx::dwCoInit=[AssociatedEnum(\"COINIT\")]",
            "CoInitializeSecurity::dwCapabilities=[AssociatedEnum(\"EOLE_AUTHENTICATION_CAPABILITIES\")]",
            "CoRegisterClassObject::flags=[AssociatedEnum(\"REGCLS\")]",
            "CoSetProxyBlanket::dwCapabilities=[AssociatedEnum(\"EOLE_AUTHENTICATION_CAPABILITIES\")]",
            "IClientSecurity::QueryBlanket::pCapabilites=[AssociatedEnum(\"EOLE_AUTHENTICATION_CAPABILITIES\")]",
            "IClientSecurity::SetBlanket::dwCapabilities=[AssociatedEnum(\"EOLE_AUTHENTICATION_CAPABILITIES\")]",
            "IStorage::MoveElementTo::grfFlags=[AssociatedEnum(\"STGMOVE\")]",
            "IStream::Commit::grfCommitFlags=[AssociatedEnum(\"STGC\")]",
            "IStream::LockRegion::dwLockType=[AssociatedEnum(\"LOCKTYPE\")]",
            "IStream::Stat::grfStatFlag=[AssociatedEnum(\"STATFLAG\")]",
            "IMoniker::BindToObject::ppvResult=[ComOutPtr]",
            "IMoniker::BindToStorage::ppvObj=[ComOutPtr]",
            "IDXGIAdapter::GetDesc::pDesc=[RetVal]",
            "ReadFileEx::lpOverlapped=[Retained]",
            "WriteFileEx::lpOverlapped=[Retained]",
            "WinHttpQueryHeadersEx::pBuffer=[ContainsInteriorPointers]",
        };

        internal static void AssertEmitterSettings()
        {
            var changes = new Dictionary<string, string[]>(StringComparer.Ordinal)
            {
                ["GetProcessHeap::return=[DoNotRelease]"] = new[] {
                    "GetProcessHeap::return=void*[-NativeTypeName]",
                    "LocalAlloc::return=void*[-NativeTypeName]",
                    "LocalFree::return=void*[-NativeTypeName]",
                    "LocalFree::hMem=void*[-NativeTypeName]",
                },
                ["LocalFree=[CanReturnErrorsAsSuccess]"] = Array.Empty<string>(),
                ["ClosePrinter::hPrinter=PRINTER_HANDLE"] = new[] { "ClosePrinter::hPrinter=void*[-NativeTypeName]" },
                ["OpenPrinterW::phPrinter=PRINTER_HANDLE*"] = new[] { "OpenPrinterW::phPrinter=void**[-NativeTypeName]" },
            };
            foreach (string record in RetiredRecords)
                changes.Add(record, Array.Empty<string>());
            foreach (string selector in new[] {
                ComOutputHeaderTests.Selectors, UrlMonComOutputHeaderTests.Selectors,
                ShellItemComOutputHeaderTests.Selectors, PropertyComOutputHeaderTests.Selectors,
                ShellComOutputHeaderTests.Selectors, DirectXComOutputHeaderTests.Selectors,
                MediaFoundationComOutputHeaderTests.Selectors, ServiceComOutputHeaderTests.Selectors,
                ClrComOutputHeaderTests.Selectors, AudioComOutputHeaderTests.Selectors,
                ImagingComOutputHeaderTests.Selectors, SyncComOutputHeaderTests.Selectors,
            }.SelectMany(group => group))
            {
                if (selector == DirectXComOutputHeaderTests.DWriteSelector)
                    changes.Add(selector + "=[ComOutPtr]void**", new[] { selector + "=void**" });
                else
                    changes.Add(selector + "=[ComOutPtr]", Array.Empty<string>());
            }

            string[] original = ReadOriginal("emitter.settings.rsp").Split('\n');
            var expected = new List<string>();
            foreach (string line in original)
            {
                if (changes.Remove(line, out var replacements))
                    expected.AddRange(replacements);
                else
                    expected.Add(line);
            }
            Assert.AreEqual(0, changes.Count, "Missing upstream records: " + string.Join(", ", changes.Keys));
            Assert.AreEqual(62, expected.Count(line => line.Contains("[ComOutPtr]", StringComparison.Ordinal)));
            AssertSettings("emitter.settings.rsp", expected.ToArray());
        }
    }
}
