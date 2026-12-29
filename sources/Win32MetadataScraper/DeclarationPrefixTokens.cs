using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using ClangSharp;
using ClangSharp.Interop;

namespace Win32MetadataScraper
{
    internal sealed class DeclarationPrefixTokens : IDisposable
    {
        internal readonly struct Token
        {
            public Token(CXTokenKind kind, uint offset, string text)
            {
                this.Kind = kind;
                this.Offset = offset;
                this.Text = text;
            }

            public CXTokenKind Kind { get; }
            public uint Offset { get; }
            public string Text { get; }
        }
        private readonly Dictionary<CXFile, Token[]> files = new();
        private readonly Dictionary<CXFile, (byte[] Bytes, string Hash)> constantSources = new();
        private TranslationUnit translationUnit;

        public DeclarationPrefixTokens(TranslationUnit translationUnit) =>
            this.translationUnit = translationUnit ?? throw new ArgumentNullException(nameof(translationUnit));

        public MetadataUtils.ScraperUtils.HeaderConstantOrigin GetConstantOrigin(string name, Cursor expression)
        {
            expression.Location.GetSpellingLocation(out var file, out _, out _, out uint offset);
            string path = file.Name.ToString();
            if (string.IsNullOrEmpty(path) || !Path.IsPathFullyQualified(path))
                return null;
            if (!this.constantSources.TryGetValue(file, out var source))
            {
                var contents = this.translationUnit.Handle.GetFileContents(file, out _);
                if (contents.IsEmpty) return null;
                var bytes = contents.ToArray();
                source = (bytes, Convert.ToHexString(SHA256.HashData(bytes)));
                this.constantSources.Add(file, source);
            }
            int end = checked((int)offset);
            if (end > source.Bytes.Length) return null;
            int start = end;
            while (start > 0 && source.Bytes[start - 1] != '\n') start--;
            // Only the compiler's exact defining directive proves macro ownership.
            string prefix = Encoding.UTF8.GetString(source.Bytes, start, end - start);
            if (!Regex.IsMatch(prefix, @"\A\s*#\s*define\s+" + Regex.Escape(name) + @"(?:\s|$)"))
                return null;
            return new MetadataUtils.ScraperUtils.HeaderConstantOrigin
            {
                Name = name, Header = Path.GetFullPath(path), HeaderHash = source.Hash,
            };
        }

        public uint GetDeclarationStart(Decl declaration, Attr annotation, bool allowMidlVirtual = false)
        {
            ObjectDisposedException.ThrowIf(this.translationUnit == null, this);
            if (!ReferenceEquals(declaration.TranslationUnit, this.translationUnit))
                throw new ArgumentException("Declaration belongs to another translation unit.", nameof(declaration));

            string name = (declaration as NamedDecl)?.Name;
            var annotations = declaration.Attrs.Where(attr => attr.Kind == CX_AttrKind.CX_AttrKind_Annotate)
                .Select(attr =>
                {
                    attr.Extent.Start.GetExpansionLocation(out var file, out _, out _, out uint start);
                    return (File: file, Start: start);
                }).ToArray();
            declaration.Extent.Start.GetExpansionLocation(out var sourceFile, out _, out _, out uint sourceStart);
            declaration.Extent.End.GetExpansionLocation(out var endFile, out _, out _, out uint sourceEnd);
            if (!sourceFile.Equals(endFile))
                throw Error(annotation, $"Cannot locate native declaration prefix for '{name}' across files.");

            var tokens = this.GetTokens(sourceFile);
            int end = LowerBound(tokens, sourceEnd);
            for (int index = LowerBound(tokens, sourceStart); index < end; index++)
            {
                var token = tokens[index];
                if (token.Kind == CXTokenKind.CXToken_Comment) continue;
                string text = token.Text;
                if (allowMidlVirtual && text == "virtual") continue;
                bool annotationMacro = annotations.Any(attr => attr.File.Equals(sourceFile) && attr.Start == token.Offset);
                if (text != "__attribute__" && text != "[" && !annotationMacro) return token.Offset;

                // Macro attribute extents can collapse to the invocation token.
                if (index + 1 < end)
                {
                    string next = tokens[index + 1].Text;
                    if (next == "(" || text == "[")
                    {
                        string open = text == "[" ? "[" : "(";
                        string close = text == "[" ? "]" : ")";
                        int depth = text == "[" ? 1 : 0;
                        do
                        {
                            index++;
                            string part = tokens[index].Text;
                            if (part == open) depth++;
                            else if (part == close) depth--;
                        } while (depth > 0 && index + 1 < end);
                    }
                }
            }
            throw Error(annotation, $"Cannot locate native declaration prefix for '{name}'.");
        }

        public void Dispose()
        {
            this.files.Clear();
            this.constantSources.Clear();
            this.translationUnit = null;
        }

        internal Token[] GetTokens(CXFile file)
        {
            if (this.files.TryGetValue(file, out var cached)) return cached;

            // Reconstruct physical locations once per file, not per annotation.
            // The native lookup scans source-location entries, including macro expansions.
            var unit = this.translationUnit.Handle;
            unit.GetFileContents(file, out var length);
            var range = CXSourceRange.Create(unit.GetLocationForOffset(file, 0),
                unit.GetLocationForOffset(file, checked((uint)length)));
            var tokens = unit.Tokenize(range);
            try
            {
                cached = new Token[tokens.Length];
                for (int i = 0; i < tokens.Length; i++)
                {
                    tokens[i].GetLocation(unit).GetExpansionLocation(out var tokenFile, out _, out _, out uint offset);
                    if (!tokenFile.Equals(file))
                        throw new FormatException("Cannot locate physical declaration tokens in their source file.");
                    using var spelling = tokens[i].GetSpelling(unit);
                    cached[i] = new Token(tokens[i].Kind, offset, spelling.ToString());
                }
                this.files.Add(file, cached);
                return cached;
            }
            finally { unit.DisposeTokens(tokens); }
        }

        internal static int LowerBound(Token[] tokens, uint offset)
        {
            int low = 0, high = tokens.Length;
            while (low < high)
            {
                int middle = low + (high - low) / 2;
                if (tokens[middle].Offset < offset) low = middle + 1;
                else high = middle;
            }
            return low;
        }

        private static FormatException Error(Attr attribute, string message)
        {
            attribute.Extent.Start.GetExpansionLocation(out var file, out uint line, out uint column, out _);
            return new FormatException($"{file.Name}:{line}:{column}: {message}");
        }
    }
}
