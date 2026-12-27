using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ClangSharp;
using ClangSharp.Interop;
using Token = Win32MetadataScraper.DeclarationPrefixTokens.Token;

namespace Win32MetadataScraper
{
    internal sealed class NativeVersionGuards
    {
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
                string path = file.Name.ToString();
                if (string.IsNullOrEmpty(path) ||
                    this.traversal.Count != 0 && !this.traversal.Contains(Path.GetFullPath(path)))
                {
                    this.files.Add(file, null);
                    return;
                }

                guards = new List<Guard>();
                this.files.Add(file, guards);
                var source = named.TranslationUnit.Handle.GetFileContents(file, out _);
                if (source.IndexOf("NTDDI_VERSION"u8) >= 0)
                    ReadGuards(source, this.prefixes.GetTokens(file), guards);
            }

            if (guards == null || !IsTarget(named)) return;
            int build = 0;
            if (guards.Count != 0)
            {
                named.Extent.Start.GetExpansionLocation(out var startFile, out _, out _, out uint start);
                named.Extent.End.GetExpansionLocation(out var endFile, out _, out _, out uint end);
                if (file.Equals(startFile) && file.Equals(endFile) && start <= offset && offset < end)
                {
                    foreach (var guard in guards)
                    {
                        if (offset <= guard.Start || offset >= guard.End) continue;
                        if (guard.Build == 0 || start <= guard.Start || end > guard.End)
                        {
                            build = 0;
                            break;
                        }
                        build = Math.Max(build, guard.Build);
                    }
                }
            }

            // A less restricted redeclaration makes the stronger floor unjustified.
            if (this.candidates.TryGetValue(named.Name, out int previous)) build = Math.Min(previous, build);
            this.candidates[named.Name] = build;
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

        // Only a single, unconditional lower bound can be expressed by SupportedOSPlatform.
        // Zero marks an enclosing version predicate that we cannot represent.
        private readonly record struct Guard(uint Start, uint End, int Build);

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
                    if (tokens[i].Kind == CXTokenKind.CXToken_Comment && gap.StartsWith("/*"u8))
                        gap = gap[(gap.IndexOf("*/"u8) + 2)..];
                    if (EndsLine(gap)) break;
                    if (tokens[++i].Kind != CXTokenKind.CXToken_Comment) line.Add(tokens[i].Text);
                }
                if (line.Count == 0) continue;
                switch (line[0])
                {
                    case "undef" when line.Count > 1 && (line[1] == "NTDDI_VERSION" || Build(line[1]) != 0):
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
                        stack.Push((prior.Start, prior.Build.HasValue || ParseBound(line).HasValue ? 0 : null));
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
            if (line[0] != "if") return 0;
            int first = 1, last = line.Count - 1;
            while (first < last && line[first] == "(" && line[last] == ")") { first++; last--; }
            if (last - first != 2) return 0;
            if (line[first] == "NTDDI_VERSION" && line[first + 1] == ">=") return Build(line[last]);
            if (line[last] == "NTDDI_VERSION" && line[first + 1] == "<=") return Build(line[first]);
            return 0;
        }

        // sdkddkver.h ordinals are not build numbers. Skip branches without a distinct client release.
        private static int Build(string release) => release switch
        {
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
            _ => 0,
        };
    }
}
