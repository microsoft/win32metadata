using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using ClangSharp;
using ClangSharp.Interop;
using Token = Win32MetadataScraper.DeclarationPrefixTokens.Token;

namespace Win32MetadataScraper
{
    internal sealed class NativeVersionGuards
    {
        private static readonly byte[] VersionToken = Encoding.ASCII.GetBytes("NTDDI_VERSION");
        private readonly DeclarationPrefixTokens prefixes;
        private readonly HashSet<string> traversal;
        private readonly Dictionary<CXFile, List<Guard>> files = new();
        private readonly Dictionary<string, int> candidates = new(StringComparer.Ordinal);

        public NativeVersionGuards(DeclarationPrefixTokens prefixes, HashSet<string> traversal)
        {
            this.prefixes = prefixes;
            this.traversal = traversal;
        }

        public void Visit(Decl declaration)
        {
            if (declaration is not NamedDecl named ||
                declaration is not (FunctionDecl or TypedefDecl or CXXRecordDecl) ||
                declaration is CXXMethodDecl || string.IsNullOrEmpty(named.Name))
                return;

            var context = named.DeclContext;
            while (context is LinkageSpecDecl linkage) context = linkage.DeclContext;
            if (context is not TranslationUnitDecl) return;

            named.Location.GetExpansionLocation(out var file, out _, out _, out uint offset);
            if (file.Handle == IntPtr.Zero) return;
            if (!this.files.TryGetValue(file, out var guards))
            {
                using var fileName = file.Name;
                string path = fileName.ToString();
                if (string.IsNullOrEmpty(path) ||
                    this.traversal.Count != 0 && !this.traversal.Contains(Path.GetFullPath(path)))
                {
                    this.files.Add(file, null);
                    return;
                }

                guards = new List<Guard>();
                this.files.Add(file, guards);
                var source = named.TranslationUnit.Handle.GetFileContents(file, out _);
                if (source.IndexOf(VersionToken) >= 0)
                    ReadGuards(source, this.prefixes.GetTokens(file), guards);
            }

            if (guards == null || !IsTarget(named)) return;
            int build = GetMinimum(named, file, offset, guards);
            // A less restricted redeclaration makes the stronger floor unjustified.
            if (this.candidates.TryGetValue(named.Name, out int previous)) build = Math.Min(previous, build);
            this.candidates[named.Name] = build;
        }

        private static int GetMinimum(NamedDecl named, CXFile file, uint offset, List<Guard> guards)
        {
            if (guards.Count == 0) return 0;
            named.Location.GetSpellingLocation(out var spellingFile, out _, out _, out uint spelling);
            named.Extent.Start.GetExpansionLocation(out var startFile, out _, out _, out uint start);
            named.Extent.End.GetExpansionLocation(out var endFile, out _, out _, out uint end);
            // DECLARE_INTERFACE_IID_ expands at the macro, but spells the name in its argument.
            if (!file.Equals(spellingFile) || !file.Equals(startFile) || !file.Equals(endFile) ||
                start > offset || offset >= end || spelling < offset || spelling >= end)
                return 0;

            int build = 0;
            foreach (var guard in guards)
            {
                if (offset <= guard.Start || offset >= guard.End) continue;
                if (guard.Build == Unsupported || start <= guard.Start || end > guard.End) return 0;
                build = Math.Max(build, guard.Build);
            }
            return build;
        }

        public void Merge(List<string> attributes, Dictionary<string, string> remaps, List<string> excludes)
        {
            var configured = new HashSet<string>(StringComparer.Ordinal);
            foreach (string entry in attributes)
            {
                int separator = entry.IndexOf('=');
                if (separator > 0 && entry.AsSpan(separator + 1).Contains("SupportedOSPlatform", StringComparison.Ordinal))
                    configured.Add(entry[..separator]);
            }

            var excluded = new HashSet<string>(excludes, StringComparer.Ordinal);
            if (configured.Contains("*")) return;
            foreach (var group in this.candidates.Where(pair => !excluded.Contains(pair.Key))
                .GroupBy(pair => remaps.GetValueOrDefault(pair.Key) ?? pair.Key, StringComparer.Ordinal))
            {
                if (configured.Contains(group.Key) || group.Any(pair => configured.Contains(pair.Key))) continue;
                int build = group.Min(pair => pair.Value);
                if (build != 0)
                    attributes.Add($"{group.Key}=SupportedOSPlatform(\"windows10.0.{build}\")");
            }
        }

        private static bool IsTarget(NamedDecl declaration)
        {
            if (declaration is FunctionDecl function) return !function.HasBody;
            if (declaration is CXXRecordDecl record) return record.IsCompleteDefinition && record.IsAbstract;
            var type = RemapDiscovery.UnwrapType(((TypedefDecl)declaration).UnderlyingType);
            return type is FunctionProtoType || type is PointerType pointer &&
                RemapDiscovery.UnwrapType(pointer.PointeeType) is FunctionProtoType;
        }

        // A broad lower bound contributes zero; an unsupported predicate blocks inference.
        private const int Unsupported = -1;
        private sealed record Guard(uint Start, uint End, int Build);

        private static void ReadGuards(ReadOnlySpan<byte> source, Token[] tokens, List<Guard> guards)
        {
            var stack = new Stack<(uint Start, int? Build)>();
            var line = new List<string>();
            for (int i = 0; i < tokens.Length; i++)
            {
                if (tokens[i].Text != "#") continue;
                uint start = tokens[i].Offset;
                line.Clear();
                while (i + 1 < tokens.Length)
                {
                    var gap = source[(int)tokens[i].Offset..(int)tokens[i + 1].Offset];
                    // A multi-line block comment is replaced by a space before directives are parsed.
                    if (tokens[i].Kind == CXTokenKind.CXToken_Comment && tokens[i].Text.StartsWith("/*", StringComparison.Ordinal))
                        gap = gap[(gap.LastIndexOf((byte)'/') + 1)..];
                    if (EndsLine(gap)) break;
                    if (tokens[++i].Kind != CXTokenKind.CXToken_Comment) line.Add(tokens[i].Text);
                }
                if (line.Count == 0) continue;
                switch (line[0])
                {
                    case "undef" when line.Count > 1 && (line[1] == "NTDDI_VERSION" || Build(line[1]) != Unsupported):
                        // Without macro history the SDK release names are no longer reliable here.
                        guards.Clear();
                        return;
                    case "if":
                    case "ifdef":
                    case "ifndef":
                        stack.Push((start, ParseBound(line)));
                        break;
                    case "else":
                    case "elif":
                        if (!stack.TryPop(out var prior)) { guards.Clear(); return; }
                        // Alternate arms can declare the same API with a different shape or SAL.
                        stack.Push((prior.Start, prior.Build.HasValue || ParseBound(line).HasValue ? Unsupported : null));
                        break;
                    case "endif":
                        if (!stack.TryPop(out var scope)) { guards.Clear(); return; }
                        if (scope.Build.HasValue) guards.Add(new Guard(scope.Start, start, scope.Build.Value));
                        break;
                }
            }
            if (stack.Count != 0) guards.Clear();
        }

        private static bool EndsLine(ReadOnlySpan<byte> gap)
        {
            for (int i = 0; i < gap.Length; i++)
            {
                if (gap[i] != '\n') continue;
                int previous = i - 1;
                if (previous >= 0 && gap[previous] == '\r') previous--;
                if (previous < 0 || gap[previous] != '\\') return true;
            }
            return false;
        }

        private static int? ParseBound(List<string> line)
        {
            if (!line.Contains("NTDDI_VERSION") && !line.Contains("WINVER") && !line.Contains("_WIN32_WINNT"))
                return null;
            if (line[0] != "if") return Unsupported;
            int first = 1, last = line.Count - 1;
            while (first < last && line[first] == "(" && line[last] == ")") { first++; last--; }
            if (last - first != 2) return Unsupported;
            if (line[first + 1] == "<=") (first, last) = (last, first);
            else if (line[first + 1] != ">=") return Unsupported;
            if (line[first] == "NTDDI_VERSION") return Build(line[last]);
            if (line[first] is "_WIN32_WINNT" or "WINVER" &&
                line[last] is "_WIN32_WINNT_WIN7" or "_WIN32_WINNT_WIN8" or "_WIN32_WINNT_WINBLUE" or
                    "_WIN32_WINNT_WINTHRESHOLD" or "_WIN32_WINNT_WIN10" or "0x0601" or "0x0602" or "0x0603" or "0x0A00")
                return 0;
            return Unsupported;
        }

        // sdkddkver.h ordinals are not build numbers. Skip branches without a distinct client release.
        private static int Build(string release) => release switch
        {
            "NTDDI_WIN7" or "NTDDI_WIN8" or "NTDDI_WINBLUE" or "NTDDI_WINTHRESHOLD" or "NTDDI_WIN10" => 0,
            "NTDDI_WIN10_TH2" => 10586,
            "NTDDI_WIN10_RS1" => 14393,
            "NTDDI_WIN10_RS2" => 15063,
            "NTDDI_WIN10_RS3" => 16299,
            "NTDDI_WIN10_RS4" => 17134,
            "NTDDI_WIN10_RS5" => 17763,
            "NTDDI_WIN10_19H1" => 18362,
            "NTDDI_WIN10_VB" => 19041,
            "NTDDI_WIN10_CO" => 22000,
            "NTDDI_WIN10_NI" => 22621,
            "NTDDI_WIN11_GE" => 26100,
            _ => Unsupported,
        };
    }
}
