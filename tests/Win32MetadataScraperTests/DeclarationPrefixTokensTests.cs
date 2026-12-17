using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using ClangSharp;
using ClangSharp.Interop;
using Win32MetadataScraper;
using Xunit;
using static ClangSharp.Interop.CXTranslationUnit_Flags;

namespace Win32MetadataScraperTests
{
    public class DeclarationPrefixTokensTests
    {
        private const string Header = "#pragma once\n" +
            "#define ATTRIBUTE(Value) __attribute__((annotate(Value)))\n" +
            "#define LAST_ERROR ATTRIBUTE(\"Win32Metadata.SetLastError\")\n" +
            "#define INPUT ATTRIBUTE(\"SAL_name\") ATTRIBUTE(\"SAL_pre\")\n" +
            "#define ASSOCIATED(Name) ATTRIBUTE(\"Win32Metadata.AssociatedEnum(\" #Name \")\")\n" +
            "// caf\u00e9: token offsets must remain byte offsets.\n" +
            "LAST_ERROR int Valid(void);\n" +
            "int LAST_ERROR Misplaced(void);\n" +
            "enum VER_FLAGS { VersionFlag = 1 };\n" +
            "int VerSetConditionMask(\n" +
            "    ASSOCIATED(VER_FLAGS) INPUT unsigned long TypeMask);\n" +
            "struct Interface { virtual LAST_ERROR int Method(void) = 0; };";

        [Theory]
        [InlineData("i686-pc-windows-msvc")]
        [InlineData("x86_64-pc-windows-msvc")]
        [InlineData("aarch64-pc-windows-msvc")]
        public void IncludedMacroPrefixes_KeepPhysicalPlacementAndByteOffsets(string target)
        {
            using var fixture = new Fixture();
            using var index = CXIndex.Create(false, false);
            using var unit = fixture.Parse(index, Header, target);
            using var prefixes = new DeclarationPrefixTokens(unit);
            var declarations = Declarations(unit);
            foreach (var item in new[] {
                (Name: "Valid", Type: "int Valid", Virtual: false),
                (Name: "Misplaced", Type: "int LAST_ERROR", Virtual: false),
                (Name: "TypeMask", Type: "unsigned long TypeMask", Virtual: false),
                (Name: "Method", Type: "int Method", Virtual: true) })
            {
                var declaration = declarations.Single(d => d.Name == item.Name);
                var attribute = declaration.Attrs.First(a => a.Spelling.StartsWith("Win32Metadata.", StringComparison.Ordinal));
                uint expected = (uint)Encoding.UTF8.GetByteCount(Header.AsSpan(0, Header.IndexOf(item.Type, StringComparison.Ordinal)));
                Assert.Equal(expected, prefixes.GetDeclarationStart(declaration, attribute, item.Virtual));
                Assert.Equal(expected, prefixes.GetDeclarationStart(declaration, attribute, item.Virtual));
            }
        }

        [Fact]
        public void RepeatedTranslationUnitsAndExceptions_DoNotRetainOldFileTokens()
        {
            using var fixture = new Fixture();
            using var index = CXIndex.Create(false, false);
            for (int iteration = 0; iteration < 8; iteration++)
            {
                string header = new string('\n', iteration * 3) + Header;
                using var unit = fixture.Parse(index, header);
                var declaration = Declarations(unit).Single(d => d.Name == "Valid");
                var annotation = declaration.Attrs.First();
                var prefixes = new DeclarationPrefixTokens(unit);
                try
                {
                    using (prefixes)
                    {
                        uint expected = (uint)Encoding.UTF8.GetByteCount(header.AsSpan(0, header.IndexOf("int Valid", StringComparison.Ordinal)));
                        Assert.Equal(expected, prefixes.GetDeclarationStart(declaration, annotation));
                        throw new InvalidOperationException("Exercise exceptional scope exit.");
                    }
                }
                catch (InvalidOperationException error) when (error.Message == "Exercise exceptional scope exit.") { }
                Assert.Throws<ObjectDisposedException>(() => prefixes.GetDeclarationStart(declaration, annotation));
                prefixes.Dispose();
                Assert.NotEmpty(unit.TranslationUnitDecl.CursorChildren);
            }
        }

        [Fact]
        public void AnotherTranslationUnitsDeclaration_IsRejectedBeforeNativeAccess()
        {
            using var first = new Fixture();
            using var second = new Fixture();
            using var index = CXIndex.Create(false, false);
            using var firstUnit = first.Parse(index, Header);
            using var secondUnit = second.Parse(index, Header);
            using var prefixes = new DeclarationPrefixTokens(firstUnit);
            var declaration = Declarations(secondUnit).Single(d => d.Name == "Valid");
            Assert.Throws<ArgumentException>(() => prefixes.GetDeclarationStart(declaration, declaration.Attrs.First()));
        }

        private static NamedDecl[] Declarations(TranslationUnit unit)
        {
            var declarations = new List<NamedDecl>();
            RemapDiscovery.WalkTranslationUnit(unit.TranslationUnitDecl, declaration =>
            {
                if (declaration is NamedDecl named) declarations.Add(named);
                if (declaration is FunctionDecl function) declarations.AddRange(function.Parameters);
            });
            return declarations.Distinct().ToArray();
        }

        private sealed class Fixture : IDisposable
        {
            private readonly string directory = Path.Combine(Path.GetTempPath(), "declaration-prefix-" + Guid.NewGuid().ToString("N"));

            public Fixture() => Directory.CreateDirectory(this.directory);

            public TranslationUnit Parse(CXIndex index, string header, string target = "x86_64-pc-windows-msvc")
            {
                string source = Path.Combine(this.directory, "main.cpp");
                File.WriteAllText(Path.Combine(this.directory, "input.h"), header, new UTF8Encoding(false));
                File.WriteAllText(source, "#include \"input.h\"\n#include \"input.h\"\n");
                var result = CXTranslationUnit.TryParse(index, source,
                    new[] { "-x", "c++", "-std=c++17", "-target", target },
                    ReadOnlySpan<CXUnsavedFile>.Empty,
                    CXTranslationUnit_IncludeAttributedTypes | CXTranslationUnit_VisitImplicitAttributes,
                    out var handle);
                Assert.Equal(CXErrorCode.CXError_Success, result);
                return TranslationUnit.GetOrCreate(handle);
            }

            public void Dispose() => Directory.Delete(this.directory, true);
        }
    }
}
