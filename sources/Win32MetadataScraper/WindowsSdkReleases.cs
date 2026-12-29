using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Win32MetadataScraper
{
    internal sealed class WindowsSdkReleases
    {
        // sdkddkver.h defines the ordering, not the shipping builds. See the release
        // evidence in shift-left-annotation-spec.md. Null means reviewed but unresolved.
        private static readonly Dictionary<string, string> ShippingBuilds = new(StringComparer.Ordinal)
        {
            ["NTDDI_WINTHRESHOLD"] = "10240",
            ["NTDDI_WIN10"] = "10240",
            ["NTDDI_WIN10_TH2"] = "10586",
            ["NTDDI_WIN10_RS1"] = "14393",
            ["NTDDI_WIN10_RS2"] = "15063",
            ["NTDDI_WIN10_RS3"] = "16299",
            ["NTDDI_WIN10_RS4"] = "17134",
            ["NTDDI_WIN10_RS5"] = "17763",
            ["NTDDI_WIN10_19H1"] = "18362",
            ["NTDDI_WIN10_VB"] = "19041",
            ["NTDDI_WIN10_MN"] = "20348",
            ["NTDDI_WIN10_FE"] = "20348",
            ["NTDDI_WIN10_CO"] = "22000",
            ["NTDDI_WIN10_NI"] = "22621",
            ["NTDDI_WIN10_CU"] = null,
            ["NTDDI_WIN11_ZN"] = "25398",
            ["NTDDI_WIN11_GA"] = "26100",
            ["NTDDI_WIN11_GE"] = "26100",
            ["NTDDI_WIN11_DT"] = "26100.7019",
            ["NTDDI_WIN11_BR"] = "28000",
        };

        private readonly Dictionary<string, int> versions = new(StringComparer.Ordinal);
        private readonly Dictionary<int, string> builds = new();

        public WindowsSdkReleases(IEnumerable<string> includeDirectories)
        {
            string header = includeDirectories?.Select(dir => Path.Combine(dir, "sdkddkver.h")).FirstOrDefault(File.Exists)
                ?? throw new FileNotFoundException("native-supported-os-inference requires sdkddkver.h on the include path.");
            var define = new Regex(@"^\s*#\s*define\s+(NTDDI_(?!VERSION\b)\w+|_WIN32_WINNT_\w+)\s+(.+)");
            foreach (string line in File.ReadLines(header))
            {
                var match = define.Match(line);
                if (!match.Success) continue;
                string name = match.Groups[1].Value;
                string value = Regex.Replace(match.Groups[2].Value, @"//.*|/\*.*?\*/", "").Trim().Trim('(', ')').Trim();
                if (!TryHex(value, out int version) && !this.versions.TryGetValue(value, out version))
                    throw new InvalidDataException($"{header}: cannot resolve {name} to an SDK version ({value}).");

                this.versions.Add(name, version);
                if (version is >= 0 and < 0x0A000000) continue;
                if (!ShippingBuilds.TryGetValue(name, out string build))
                    throw new InvalidDataException($"{header}: add a reviewed entry for {name} to WindowsSdkReleases.ShippingBuilds.");
                if (this.builds.TryGetValue(version, out string previous) && previous != build)
                    throw new InvalidDataException($"{header}: {name} conflicts with another mapping for 0x{version:X8}.");
                this.builds[version] = build;
            }
            if (this.builds.Count == 0)
                throw new InvalidDataException($"{header}: no Windows 10 or later NTDDI releases found.");
        }

        public bool Contains(string name) => this.versions.ContainsKey(name);

        public bool IsUnresolved(string name) => this.versions.TryGetValue(name, out int value) &&
            this.builds.TryGetValue(value, out string build) && build == null;

        public string GetBuild(int version) => this.builds.GetValueOrDefault(version);

        public int? LowerBound(string variable, string value)
        {
            if (variable == "NTDDI_VERSION")
            {
                if (!value.StartsWith("NTDDI_", StringComparison.Ordinal) || !this.versions.TryGetValue(value, out int version))
                    return null;
                return version < 0x0A000000 ? 0 : version;
            }

            // WINVER and _WIN32_WINNT only identify a family, not a specific build.
            if (variable is not ("WINVER" or "_WIN32_WINNT")) return null;
            if (TryHex(value, out int family))
            {
                if (!this.versions.ContainsValue(family)) return null;
            }
            else if (!value.StartsWith("_WIN32_WINNT_", StringComparison.Ordinal) || !this.versions.TryGetValue(value, out family))
                return null;
            return family is >= 0x0400 and <= 0x0A00 ? 0 : null;
        }

        private static bool TryHex(string value, out int number)
        {
            number = 0;
            return value.StartsWith("0x", StringComparison.OrdinalIgnoreCase) &&
                int.TryParse(value.AsSpan(2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out number);
        }
    }
}
