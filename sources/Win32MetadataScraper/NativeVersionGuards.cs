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
        private readonly WindowsSdkReleases releases;
        private readonly Dictionary<CXFile, List<Guard>> files = new();
        private readonly Dictionary<CXFile, ILookup<string, int>> functionNames = new();
        private readonly Dictionary<string, int> candidates = new(StringComparer.Ordinal);

        public NativeVersionGuards(DeclarationPrefixTokens prefixes, HashSet<string> traversal, WindowsSdkReleases releases)
        {
            this.prefixes = prefixes;
            this.traversal = traversal;
            this.releases = releases;
        }

        public void Visit(Decl declaration)
        {
            if (declaration is not NamedDecl named ||
                declaration is not (FunctionDecl or CXXRecordDecl) ||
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
                    this.ReadGuards(path, source, this.prefixes.GetTokens(file), guards);
            }

            if (guards == null || named is not (FunctionDecl { HasBody: false } or
                CXXRecordDecl { IsCompleteDefinition: true, IsAbstract: true })) return;
            int version = GetMinimum(named, file, offset, guards);
            if (version != 0 && this.releases.GetBuild(version) == null) version = Unsupported;
            // A less restricted redeclaration makes the stronger floor unjustified.
            if (this.candidates.TryGetValue(named.Name, out int previous)) version = Math.Min(previous, version);
            this.candidates[named.Name] = version;
        }

        private int GetMinimum(NamedDecl named, CXFile file, uint offset, List<Guard> guards)
        {
            if (guards.Count == 0) return 0;
            named.Location.GetSpellingLocation(out var spellingFile, out _, out _, out uint spelling);
            named.Extent.Start.GetExpansionLocation(out var startFile, out _, out _, out uint start);
            named.Extent.End.GetExpansionLocation(out var endFile, out _, out _, out uint end);
            // DECLARE_INTERFACE_IID_ expands at the macro, but spells the name in its argument.
            if (!file.Equals(spellingFile) || !file.Equals(startFile) || !file.Equals(endFile) ||
                start > offset || offset >= end || spelling < offset || spelling >= end)
                return 0;

            int version = GetBound(guards, start, offset, end);
            if (version == 0 || named is not FunctionDecl) return version;

            // Active redeclarations are merged by Visit.
            if (named.PreviousDecl != null || named.MostRecentDecl != named) return version;

            // Clang sees only the active architecture. An identical prototype in a
            // skipped branch (e.g. RtlRestoreContext) must not split a shared import.
            var tokens = this.prefixes.GetTokens(file);
            int name = DeclarationPrefixTokens.LowerBound(tokens, offset);
            if (name >= tokens.Length || tokens[name].Text != named.Name) return version;
            if (!this.functionNames.TryGetValue(file, out var names))
            {
                names = Enumerable.Range(0, tokens.Length - 1)
                    .Where(i => tokens[i].Kind == CXTokenKind.CXToken_Identifier && tokens[i + 1].Text == "(")
                    .ToLookup(i => tokens[i].Text, StringComparer.Ordinal);
                this.functionNames.Add(file, names);
            }
            int first = DeclarationPrefixTokens.LowerBound(tokens, start);
            int last = DeclarationPrefixTokens.LowerBound(tokens, end);
            foreach (int other in names[named.Name])
            {
                int delta = other - name;
                if (delta == 0 || first + delta < 0 || last + delta > tokens.Length) continue;
                int i = first;
                while (i < last && tokens[i].Text == tokens[i + delta].Text) i++;
                if (i == last && GetBound(guards, tokens[first + delta].Offset, tokens[other].Offset,
                    tokens[last + delta - 1].Offset + 1) != version) return 0;
            }
            return version;
        }

        private static int GetBound(List<Guard> guards, uint start, uint offset, uint end)
        {
            int version = 0;
            foreach (var guard in guards)
            {
                if (offset <= guard.Start || offset >= guard.End) continue;
                if (guard.Version == Unsupported || start <= guard.Start || end > guard.End) return 0;
                version = Math.Max(version, guard.Version);
            }
            return version;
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
                string build = this.releases.GetBuild(group.Min(pair => pair.Value));
                if (build != null)
                    attributes.Add($"{group.Key}=SupportedOSPlatform(\"windows10.0.{build}\")");
            }
        }

        // A broad lower bound contributes zero; an unsupported predicate blocks inference.
        private const int Unsupported = -1;
        private sealed record Guard(uint Start, uint End, int Version);

        private void ReadGuards(string path, ReadOnlySpan<byte> source, Token[] tokens, List<Guard> guards)
        {
            var stack = new Stack<(uint Start, int? Version)>();
            var line = new List<string>();
            var reported = new HashSet<string>(StringComparer.Ordinal);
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
                if (line[0] is "if" or "elif" or "ifdef" or "ifndef")
                {
                    foreach (string token in line)
                    {
                        if (!token.StartsWith("NTDDI_", StringComparison.Ordinal) || token == "NTDDI_VERSION" ||
                            !reported.Add(token)) continue;
                        string issue;
                        if (!this.releases.Contains(token)) issue = "is not defined in sdkddkver.h";
                        else if (this.releases.IsUnresolved(token)) issue = "has no verified shipping build";
                        else continue;
                        int number = source[..(int)start].Count((byte)'\n') + 1;
                        Console.WriteLine($"SupportedOS: {path}({number}): {token} {issue}.");
                    }
                }
                switch (line[0])
                {
                    case "undef" when line.Count > 1 && (line[1] is "NTDDI_VERSION" or "WINVER" or "_WIN32_WINNT" || this.releases.Contains(line[1])):
                        // Without macro history the SDK release names are no longer reliable here.
                        guards.Clear();
                        return;
                    case "if":
                    case "ifdef":
                    case "ifndef":
                        stack.Push((start, this.ParseBound(line)));
                        break;
                    case "else":
                    case "elif":
                        if (!stack.TryPop(out var prior)) { guards.Clear(); return; }
                        // Alternate arms can declare the same API with a different shape or SAL.
                        stack.Push((prior.Start, prior.Version.HasValue || this.ParseBound(line).HasValue ? Unsupported : null));
                        break;
                    case "endif":
                        if (!stack.TryPop(out var scope)) { guards.Clear(); return; }
                        if (scope.Version.HasValue) guards.Add(new Guard(scope.Start, start, scope.Version.Value));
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

        private int? ParseBound(List<string> line)
        {
            if (!line.Any(token => token is "WINVER" or "_WIN32_WINNT" || token.StartsWith("NTDDI_", StringComparison.Ordinal)))
                return null;
            if (line[0] != "if") return Unsupported;
            int pos = 1, version = 0;
            var defined = new List<string>();
            var operands = new HashSet<string>(StringComparer.Ordinal);
            if (!Conjunction() || pos != line.Count || operands.Count == 0 || !defined.All(operands.Contains))
                return Unsupported;
            return version;

            bool Take(string token)
            {
                if (pos >= line.Count || line[pos] != token) return false;
                pos++;
                return true;
            }

            bool Conjunction()
            {
                do
                {
                    if (Take("("))
                    {
                        if (!Conjunction() || !Take(")")) return false;
                    }
                    else if (Take("defined"))
                    {
                        bool wrapped = Take("(");
                        if (pos >= line.Count) return false;
                        defined.Add(line[pos++]);
                        if (wrapped && !Take(")")) return false;
                    }
                    else
                    {
                        if (pos + 2 >= line.Count) return false;
                        string left = line[pos++], op = line[pos++], right = line[pos++];
                        if (op == "<=") (left, right) = (right, left);
                        else if (op != ">=") return false;
                        if (this.releases.LowerBound(left, right) is not int bound) return false;
                        operands.Add(left);
                        operands.Add(right);
                        version = Math.Max(version, bound);
                    }
                }
                while (Take("&&"));
                return true;
            }
        }
    }
}
