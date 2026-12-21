using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ClangSharpSourceToWinmdTests
{
    [TestClass]
    public class CiGuardrailTests
    {
        [TestMethod]
        public void WinmdGenerator_AllCopiesOfSignedDllsUseSignedInputs()
        {
            string root = RepositoryRoot();
            var package = XDocument.Load(Path.Combine(root, "sources", "GeneratorSdk", "nuget", "BuildSdk.nuspec"));
            var signedInputs = File.ReadLines(Path.Combine(root, "AzurePipelinesTemplates", "win32metadata-onebranch.yml"))
                .SkipWhile(line => line.Trim() != "files_to_sign: |")
                .Skip(1)
                .Select(line => line.Trim())
                .TakeWhile(line => line.EndsWith(';'))
                .Select(line => line.TrimEnd(';'))
                .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            // Signing one build output does not sign copies already in the scraper directories.
            var signedNames = signedInputs.Select(Path.GetFileName).ToHashSet(StringComparer.OrdinalIgnoreCase);
            Assert.IsTrue(signedNames.Contains("MetadataUtils.dll"), "Missing MetadataUtils.dll in OneBranch signing inputs.");
            foreach (var file in package.Descendants("file"))
            {
                string source = file.Attribute("src")!.Value.Replace('\\', '/');
                if (signedNames.Contains(Path.GetFileName(source)))
                    Assert.IsTrue(signedInputs.Contains(source), $"WinmdGenerator packages {source}, but OneBranch signs a different copy.");
            }
        }

        [TestMethod]
        public void Workflow_OrdinaryGenerationChecksAndRetention()
        {
            string root = RepositoryRoot();
            string workflow = Workflow();
            string tooling = Job(workflow, "tooling-tests");
            StringAssert.Contains(tooling, "needs: [changes]");
            StringAssert.Contains(tooling, "if: needs.changes.outputs.build_needed == 'true'");
            StringAssert.Contains(tooling, "fetch-depth: 0");
            StringAssert.Contains(tooling, "lfs: true");
            StringAssert.Contains(tooling, @".\scripts\TestTooling.ps1");
            Assert.AreEqual(1, Regex.Matches(workflow, @"\.\\scripts\\TestTooling\.ps1").Count);
            StringAssert.Contains(tooling, "retention-days: 30");
            StringAssert.Contains(Job(workflow, "workflow-tests"), "node --test .github/tests/pr-api-diff-comment.test.cjs");
            StringAssert.Contains(Job(workflow, "scrape"), "arch: [x64, x86, arm64]");

            string build = Job(workflow, "build-test");
            StringAssert.Contains(build, "needs: [changes, scrape]");
            foreach (string name in new[] { "changes", "scrape" })
                StringAssert.Contains(build, $"needs.{name}.result != 'success'");
            StringAssert.Contains(build, @".\scripts\BuildMetadataBin.ps1 -assetsScrapedSeparately");
            foreach (string script in new[] { "DoPackages", "DoSamples", "TestWinmdBinary" })
                StringAssert.Matches(build, new Regex(@"run: \|\n          \. \.\\scripts\\CommonUtils\.ps1\n          Install-VsDevShell\n          \.\\scripts\\" + script + @"\.ps1 -[sS]kipInstallTools\n"),
                    "Each reused-tools step needs its own VS environment.");
            Assert.IsFalse(build.Contains("DoTests.ps1"), "The full-build job must not rerun the parallel tooling suites.");
            Assert.IsFalse(build.Contains("TestTooling.ps1"));
            foreach (string artifact in new[] { "build-winmd", "build_logs", "full-test-results", "NuGetPackages" })
                StringAssert.Contains(build, $"name: {artifact}\n");
            foreach (string arch in new[] { "x64", "x86", "arm64" })
                StringAssert.Contains(build, $"name: generated_{arch}");

            string comparison = Job(workflow, "api-diff");
            StringAssert.Contains(comparison, "needs: [changes, build-test, workflow-tests, tooling-tests, sdk-patch-tests]");
            StringAssert.Contains(comparison, "    if: always()\n");
            StringAssert.Contains(comparison, "steps.comparison-checkout.outcome == 'success'");
            StringAssert.Contains(comparison, "Get-Win32MetadataLastReleaseWinmdPath");
            StringAssert.Contains(comparison, "baseline-source.txt");
            StringAssert.Contains(comparison, "comparison-inputs.txt");
            StringAssert.Contains(comparison, "retention-days: 90");
            StringAssert.Contains(comparison, "name: Documentation-only change");
            foreach (string name in new[] { "changes", "workflow-tests", "tooling-tests", "sdk-patch-tests", "scrape", "build-test", "api-diff" })
            {
                StringAssert.Matches(Job(workflow, name), new Regex(@"timeout-minutes: \d+"));
                Assert.IsFalse(Job(workflow, name).Contains("continue-on-error:"));
            }
            string upload = File.ReadAllText(Path.Combine(root, ".github", "actions", "upload-artifact-with-retry", "action.yml"));
            Assert.AreEqual(2, Regex.Matches(upload, "if-no-files-found: error").Count);
        }

        [DataTestMethod]
        [DataRow("true", "true", "success", "success")]
        [DataRow("true", "false", "success", "skipped")]
        [DataRow("false", "false", "skipped", "skipped")]
        public void Comparison_RequiresAllSelectedJobs(string build, string sdk, string toolingResult, string sdkResult)
        {
            var expected = new Dictionary<string, string>
            {
                ["changes"] = "success",
                ["build-test"] = "success",
                ["workflow-tests"] = "success",
                ["tooling-tests"] = toolingResult,
                ["sdk-patch-tests"] = sdkResult,
            };
            var cases = new List<object>();
            void AddCase(bool shouldPass, string? buildNeeded, string? sdkNeeded, string? job = null, string? state = null)
            {
                var outputs = new { build_needed = buildNeeded, sdk_patches_needed = sdkNeeded };
                var needs = expected.Where(pair => pair.Key != job || state != null).ToDictionary(
                    pair => pair.Key,
                    pair => new { result = pair.Key == job ? state : pair.Value, outputs = pair.Key == "changes" ? outputs : null });
                cases.Add(new { needs, shouldPass });
            }

            AddCase(true, build, sdk);
            AddCase(false, null, sdk);
            AddCase(false, build, "invalid");
            foreach (var dependency in expected)
            {
                foreach (string? state in new string?[] { "success", "skipped", "failure", "cancelled", null })
                {
                    if (state != dependency.Value)
                        AddCase(false, build, sdk, dependency.Key, state);
                }
            }

            // Exercise every result combination in one PowerShell process per change category.
            string gate = Script(Job(Workflow(), "api-diff"), "Require comparison dependencies");
            string script = "$gate = {\n" + gate + @"
}
foreach ($case in ($env:CASES | ConvertFrom-Json)) {
  $env:NEEDS = $case.needs | ConvertTo-Json -Depth 4 -Compress
  $passed = $true
  try { & $gate } catch { $passed = $false }
  if ($passed -ne $case.shouldPass) { throw ""Unexpected dependency result for $env:NEEDS"" }
}";
            var result = Run(script, new Dictionary<string, string> { ["CASES"] = JsonSerializer.Serialize(cases) });
            Assert.AreEqual(0, result.ExitCode, result.Output);
        }

        [DataTestMethod]
        [DataRow("missing", false)]
        [DataRow("dump", false)]
        [DataRow("incomplete", false)]
        [DataRow("diff", false)]
        [DataRow("changes", true)]
        public void ApiComparison_RejectsMissingInputsAndCommandFailures(string scenario, bool expectedSuccess)
        {
            using var directory = new TemporaryDirectory();
            string bin = Path.Combine(directory.Path, "bin");
            Directory.CreateDirectory(Path.Combine(bin, "baseline-artifact"));
            File.WriteAllText(Path.Combine(bin, "baseline-artifact", "Windows.Win32.winmd"), "baseline fixture");
            if (scenario != "missing")
                File.WriteAllText(Path.Combine(bin, "Windows.Win32.winmd"), "candidate fixture");
            File.WriteAllText(Path.Combine(bin, "baseline-source.txt"), "fixture target commit");
            string script = $@"
$env:GITHUB_OUTPUT = '{Quote(Path.Combine(directory.Path, "outputs.txt"))}'
function dotnet {{
  if ('{scenario}' -eq 'dump') {{ $global:LASTEXITCODE = 1; return }}
  $output = $args[([Array]::IndexOf($args, '--output') + 1)]
  if ('{scenario}' -eq 'incomplete') {{ '// ERROR decompiling fixture' | Set-Content $output }}
  else {{ 'fixture API dump' | Set-Content $output }}
  $global:LASTEXITCODE = 0
}}
function cmd {{
  '+changed' | Set-Content bin\api-diff.patch
  $global:LASTEXITCODE = if ('{scenario}' -eq 'diff') {{ 2 }} else {{ 1 }}
}}
" + Script(Job(Workflow(), "api-diff"), "Generate API surface diff");
            var result = Run(script, workingDirectory: directory.Path);
            Assert.AreEqual(expectedSuccess, result.ExitCode == 0, result.Output);
        }

        [DataTestMethod]
        [DataRow(1, 1, 0, 1, false)]
        [DataRow(0, 0, 0, 0, false)]
        [DataRow(0, 2, 1, 1, false)]
        [DataRow(0, 2, 0, 1, false)]
        [DataRow(0, 2, 0, 2, true)]
        public void ToolingEntryPoint_ValidatesExitAndActualTrxCounts(int exitCode, int executed, int failed, int passed, bool expectedSuccess)
        {
            using var directory = new TemporaryDirectory();
            string script = $@"
function dotnet {{
  $results = $args[([Array]::IndexOf($args, '--results-directory') + 1)]
  $logger = $args[([Array]::IndexOf($args, '--logger') + 1)]
  $file = $logger.Replace('trx;LogFileName=', '')
  '<TestRun><ResultSummary outcome=""Completed""><Counters executed=""{executed}"" failed=""{failed}"" passed=""{passed}"" /></ResultSummary></TestRun>' | Set-Content (Join-Path $results $file)
  $global:LASTEXITCODE = {exitCode}
}}
& '{Quote(Path.Combine(RepositoryRoot(), "scripts", "TestTooling.ps1"))}' -ResultsDirectory '{Quote(directory.Path)}'
";
            var result = Run(script);
            Assert.AreEqual(expectedSuccess, result.ExitCode == 0, result.Output);
            Assert.IsTrue(new FileInfo(Path.Combine(directory.Path, "tooling.log")).Length > 0);
        }

        [DataTestMethod]
        [DataRow(false, 0, 0, 0, 0, false)]
        [DataRow(true, 1, 1, 0, 1, false)]
        [DataRow(true, 0, 0, 0, 0, false)]
        [DataRow(true, 0, 2, 1, 1, false)]
        [DataRow(true, 0, 2, 0, 1, false)]
        [DataRow(true, 0, 2, 0, 2, true)]
        public void FinalWinmdEntryPoint_RunsOnlyIntegrityTestsAndRequiresPassingTrx(
            bool writeTrx, int exitCode, int executed, int failed, int passed, bool expectedSuccess)
        {
            using var directory = new TemporaryDirectory();
            string scripts = Path.Combine(directory.Path, "scripts");
            Directory.CreateDirectory(scripts);
            foreach (string name in new[] { "CommonUtils.ps1", "TestWinmdBinary.ps1" })
                File.Copy(Path.Combine(RepositoryRoot(), "scripts", name), Path.Combine(scripts, name));
            File.WriteAllText(Path.Combine(scripts, "CompareBinToLastRelease.ps1"),
                "param([switch]$SkipInstallTools)\n'compared' | Set-Content \"$PSScriptRoot\\..\\comparison.txt\"\n");
            string invocations = Path.Combine(directory.Path, "test-projects.txt");
            string project = Path.Combine(directory.Path, "tests", "Windows.Win32.Tests");
            string script = $@"
function dotnet {{
  if ($args[0] -ne 'test') {{ throw 'Unexpected dotnet command.' }}
  $args[1] | Add-Content '{Quote(invocations)}'
  if ({(writeTrx ? "$true" : "$false")}) {{
    $results = $args[([Array]::IndexOf($args, '--results-directory') + 1)]
    $logger = $args[([Array]::IndexOf($args, '--logger') + 1)]
    $file = $logger.Replace('trx;LogFileName=', '')
    '<TestRun><ResultSummary outcome=""Completed""><Counters executed=""{executed}"" failed=""{failed}"" passed=""{passed}"" /></ResultSummary></TestRun>' | Set-Content (Join-Path $results $file)
  }}
  $global:LASTEXITCODE = {exitCode}
}}
& '{Quote(Path.Combine(scripts, "TestWinmdBinary.ps1"))}' -SkipInstallTools
";
            var result = Run(script, workingDirectory: directory.Path);
            Assert.AreEqual(expectedSuccess, result.ExitCode == 0, result.Output);
            CollectionAssert.AreEqual(new[] { project }, File.ReadAllLines(invocations));
            Assert.AreEqual(expectedSuccess, File.Exists(Path.Combine(directory.Path, "comparison.txt")),
                "The informational comparison must not run after an integrity-test failure.");
        }

        private static string Workflow() => File.ReadAllText(Path.Combine(RepositoryRoot(), ".github", "workflows", "pr-validation.yml")).Replace("\r\n", "\n");
        private static string Job(string workflow, string name) =>
            Regex.Match(workflow, $@"^  {Regex.Escape(name)}:\n(?<body>.*?)(?=^  [a-z-]+:\n|\z)",
                RegexOptions.Multiline | RegexOptions.Singleline).Groups["body"].Value;
        private static string Script(string block, string step)
        {
            Match stepMatch = Regex.Match(block, $@"^      - name: {Regex.Escape(step)}\n(?<step>.*?)(?=^      - |\z)",
                RegexOptions.Multiline | RegexOptions.Singleline);
            Assert.IsTrue(stepMatch.Success);
            Match match = Regex.Match(stepMatch.Groups["step"].Value, @"        run: \|\n(?<script>.*)\z", RegexOptions.Singleline);
            Assert.IsTrue(match.Success);
            return Regex.Replace(match.Groups["script"].Value, "^          ", "", RegexOptions.Multiline);
        }
        private static string Quote(string value) => value.Replace("'", "''");
        private static string RepositoryRoot()
        {
            for (DirectoryInfo? directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
                if (File.Exists(Path.Combine(directory.FullName, "scripts", "TestTooling.ps1"))) return directory.FullName;
            throw new DirectoryNotFoundException("Cannot locate CI scripts.");
        }
        private static (int ExitCode, string Output) Run(string script, Dictionary<string, string>? environment = null, string? workingDirectory = null)
        {
            using var process = new Process();
            process.StartInfo = new ProcessStartInfo("pwsh")
            {
                UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true,
                WorkingDirectory = workingDirectory ?? RepositoryRoot()
            };
            foreach (string argument in new[] { "-NoProfile", "-NonInteractive", "-Command", script })
                process.StartInfo.ArgumentList.Add(argument);
            process.StartInfo.Environment.Remove("GITHUB_STEP_SUMMARY");
            if (environment != null)
                foreach (var entry in environment) process.StartInfo.Environment[entry.Key] = entry.Value;
            Assert.IsTrue(process.Start());
            var stdout = process.StandardOutput.ReadToEndAsync();
            var stderr = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(60000))
            {
                process.Kill(true);
                Assert.Fail("CI test child exceeded one minute.");
            }
            return (process.ExitCode, stdout.GetAwaiter().GetResult() + stderr.GetAwaiter().GetResult());
        }
        private sealed class TemporaryDirectory : IDisposable
        {
            public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "CiGuardrailTests-" + Guid.NewGuid().ToString("N"));
            public TemporaryDirectory() => Directory.CreateDirectory(this.Path);
            public void Dispose() => Directory.Delete(this.Path, true);
        }
    }
}
