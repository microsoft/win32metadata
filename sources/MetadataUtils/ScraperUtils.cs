//#define MakeSingleThreaded

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace MetadataUtils
{
    public static class ScraperUtils
    {
        public const string HeaderConstantOriginMarker = "// Win32Metadata.HeaderConstantOrigins=v1";
        private static readonly JsonSerializerOptions OriginJsonOptions = new() { WriteIndented = true };

        public sealed class HeaderConstantOrigin
        {
            public string Name { get; set; }
            public string Namespace { get; set; }
            public string Header { get; set; }
            public string HeaderHash { get; set; }
            public string Type { get; set; }
            public string Value { get; set; }
        }

        private sealed class HeaderConstantOriginFile
        {
            public int Version { get; set; }
            public string BindingHash { get; set; }
            public string EnumHash { get; set; }
            public HeaderConstantOrigin[] Origins { get; set; }
        }

        private static string OriginHash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));

        public static void WriteHeaderConstantOrigins(string bindings, string enums, IEnumerable<HeaderConstantOrigin> origins)
        {
            File.WriteAllText(bindings.Replace(".headerConstants.cs", ".headerConstantOrigins.json", StringComparison.Ordinal),
                JsonSerializer.Serialize(new HeaderConstantOriginFile
                {
                    Version = 1, BindingHash = OriginHash(bindings), EnumHash = OriginHash(enums),
                    Origins = origins.Select(origin => new HeaderConstantOrigin
                    {
                        Name = origin.Name, Namespace = origin.Namespace, Type = origin.Type, Value = origin.Value,
                        Header = Path.GetRelativePath(Path.GetDirectoryName(bindings), origin.Header),
                        HeaderHash = origin.HeaderHash,
                    }).ToArray(),
                }, OriginJsonOptions));
        }

        internal static HeaderConstantOrigin[] GetHeaderConstantOrigins(string directory)
        {
            var result = new List<HeaderConstantOrigin>();
            var headerHashes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string origins in Directory.GetFiles(directory, "*.headerConstantOrigins.json", SearchOption.AllDirectories))
                if (!File.Exists(origins.Replace(".headerConstantOrigins.json", ".headerConstants.cs", StringComparison.Ordinal)))
                    throw new InvalidOperationException($"Orphan native constant origins '{origins}'; regenerate the header companions.");
            foreach (string bindings in Directory.GetFiles(directory, "*.headerConstants.cs", SearchOption.AllDirectories))
            {
                string origins = bindings.Replace(".headerConstants.cs", ".headerConstantOrigins.json", StringComparison.Ordinal);
                bool marked = File.ReadAllText(bindings).Contains(HeaderConstantOriginMarker, StringComparison.Ordinal);
                if (!marked && !File.Exists(origins)) continue;
                string enums = bindings.Replace(".headerConstants.cs", ".headerEnums.cs", StringComparison.Ordinal);
                if (!marked || !File.Exists(origins) || !File.Exists(enums))
                    throw new InvalidOperationException($"Missing or stale native constant origins for '{bindings}'; regenerate the header companions.");
                var facts = JsonSerializer.Deserialize<HeaderConstantOriginFile>(File.ReadAllText(origins), OriginJsonOptions);
                if (facts == null || facts.Version != 1 || facts.Origins == null ||
                    facts.BindingHash != OriginHash(bindings) || facts.EnumHash != OriginHash(enums))
                    throw new InvalidOperationException($"Stale native constant origins for '{bindings}'; regenerate the header companions.");
                var tree = CSharpSyntaxTree.ParseText(File.ReadAllText(bindings), path: bindings);
                var fields = ApiConstants(tree).ToDictionary(ConstantIdentity, StringComparer.Ordinal);
                foreach (var fact in facts.Origins)
                {
                    if (fact == null || string.IsNullOrEmpty(fact.Header) ||
                        string.IsNullOrEmpty(fact.Name) || string.IsNullOrEmpty(fact.Namespace) ||
                        !fields.TryGetValue(fact.Namespace + "." + fact.Name, out var field) ||
                        field.Declaration.Type.ToString() != fact.Type ||
                        field.Declaration.Variables.Single().Initializer?.Value.ToString() != fact.Value)
                        throw new InvalidOperationException($"Unproven native constant origin in '{origins}'.");
                    fact.Header = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(bindings), fact.Header));
                    if (!headerHashes.TryGetValue(fact.Header, out string hash))
                        headerHashes.Add(fact.Header, hash = OriginHash(fact.Header));
                    if (hash != fact.HeaderHash)
                        throw new InvalidOperationException($"Stale native defining header '{fact.Header}'; regenerate the header companions.");
                    result.Add(fact);
                }
            }
            return result.ToArray();
        }

        [Flags]
        public enum NameOptions
        {
            None = 0,
            Structs = 1,
            Enums = 2,
            Delegates = 4,
            Methods = 8,
            All = Structs | Enums | Delegates | Methods
        }

        public static Dictionary<string, string> GetNameToNamespaceMap(string sourceDirectory)
        {
            return GetNameToNamespaceMap(sourceDirectory, NameOptions.All);
        }

        public static Dictionary<string, string> GetNameToNamespaceMap(IEnumerable<string> sourceFiles)
        {
            return GetNameToNamespaceMap(sourceFiles, NameOptions.All);
        }

        public static Dictionary<string, string> GetNameToNamespaceMap(IEnumerable<string> sourceFiles, NameOptions nameOptions)
        {
            var maps = new List<Dictionary<string, string>>();
            System.Threading.Tasks.ParallelOptions opt = new System.Threading.Tasks.ParallelOptions() { MaxDegreeOfParallelism = Environment.ProcessorCount * 2 };

#if MakeSingleThreaded
            opt.MaxDegreeOfParallelism = 1;
#endif

            System.Threading.Tasks.Parallel.ForEach(sourceFiles, opt, (sourceFile) =>
            {
                string fileToRead = Path.GetFullPath(sourceFile);
                SyntaxTree tree = CSharpSyntaxTree.ParseText(File.ReadAllText(fileToRead), null, fileToRead);
                Dictionary<string, string> map = NameToNamespaceFinder.GetNamesToNamespaces(tree, nameOptions);

                lock (maps)
                {
                    maps.Add(map);
                }
            });

            Dictionary<string, string> ret = new Dictionary<string, string>();

            foreach (Dictionary<string, string> map in maps)
            {
                foreach (KeyValuePair<string, string> pair in map)
                {
                    if (ret.TryGetValue(pair.Key, out var currentValue))
                    {
                        if (!currentValue.Contains(pair.Value))
                        {
                            currentValue += $";{pair.Value}";
                        }
                    }
                    else
                    {
                        currentValue = pair.Value;
                    }

                    ret[pair.Key] = currentValue;
                }
            }

            return ret;
        }

        public static Dictionary<string, string> GetNameToNamespaceMap(string sourceDirectory, NameOptions nameOptions)
        {
            IEnumerable<string> sourceFiles = Directory.GetFiles(sourceDirectory, "*.cs", SearchOption.AllDirectories).Where(f => IsValidCsSourceFile(f));
            return GetNameToNamespaceMap(sourceFiles, nameOptions);
        }

        public static Dictionary<string, string> GetConstants(string scraperOutputDir)
        {
            return GetConstants(scraperOutputDir, out _, out _, out _);
        }

        internal static Dictionary<string, string> GetConstants(string scraperOutputDir, out HashSet<string> deferredHeaderGlobals,
            out HashSet<string> compilerOnlyConstants, out Dictionary<string, string> compilerConstantTypes)
        {
            Dictionary<string, string> namesAndTypes = new();
            Dictionary<string, string> publicConstantTypes = new(StringComparer.Ordinal);
            Dictionary<string, string> compilerBackingTypes = new(StringComparer.Ordinal);
            HashSet<string> headerGlobals = new(StringComparer.Ordinal);
            HashSet<string> ordinaryConstants = new(StringComparer.Ordinal);
            HashSet<string> compilerConstants = new(StringComparer.Ordinal);

            System.Threading.Tasks.ParallelOptions opt = new System.Threading.Tasks.ParallelOptions() { MaxDegreeOfParallelism = Environment.ProcessorCount * 2 };

            IEnumerable<string> allFiles = Directory.GetFiles(scraperOutputDir, "*.cs", SearchOption.AllDirectories);

#if MakeSingleThreaded
            opt.MaxDegreeOfParallelism = 1;
#endif

            System.Threading.Tasks.Parallel.ForEach(allFiles.Where(f => IsValidCsSourceFile(f)), opt, (sourceFile) =>
            {
                string fileToRead = Path.GetFullPath(sourceFile);
                SyntaxTree tree = CSharpSyntaxTree.ParseText(File.ReadAllText(fileToRead), null, fileToRead);
                Dictionary<string, string> currentNamesAndTypes = ConstantsFinder.GetConstantsNamesAndTypes(tree);

                lock (namesAndTypes)
                {
                    if (sourceFile.EndsWith(".headerConstants.cs", StringComparison.Ordinal))
                    {
                        foreach (var field in ApiConstants(tree))
                            compilerBackingTypes[ConstantIdentity(field)] = field.Declaration.Type.ToString();
                    }

                    foreach (var item in currentNamesAndTypes)
                    {
                        namesAndTypes[item.Key] = item.Value;
                        if (sourceFile.EndsWith(".headerConstants.cs", StringComparison.Ordinal))
                            compilerConstants.Add(item.Key);
                        else
                        {
                            publicConstantTypes[item.Key] = item.Value;
                            if (sourceFile.EndsWith(".headerGlobals.cs", StringComparison.Ordinal))
                                headerGlobals.Add(item.Key);
                            else
                                ordinaryConstants.Add(item.Key);
                        }
                    }
                }
            });

            headerGlobals.ExceptWith(ordinaryConstants);
            compilerConstants.ExceptWith(publicConstantTypes.Keys);
            foreach (var item in publicConstantTypes)
                namesAndTypes[item.Key] = item.Value;
            deferredHeaderGlobals = headerGlobals;
            compilerOnlyConstants = compilerConstants;
            compilerConstantTypes = compilerBackingTypes;
            return namesAndTypes;
        }

        internal static void InitializeHeaderGlobalBindings(string directory)
        {
            foreach (string file in Directory.GetFiles(directory, "*.headerBindings.cs", SearchOption.AllDirectories))
                File.Copy(file, file.Replace(".headerBindings.cs", ".headerGlobals.cs", StringComparison.Ordinal), true);
        }

        private static void ProcessConstantScopes(string directory, string headerSuffix, string ordinarySuffix,
            Action<SyntaxTree[], SyntaxTree[], Action<SyntaxTree, SyntaxNode>> process)
        {
            SyntaxTree[] ReadTrees(string suffix) => Directory.GetFiles(directory, "*" + suffix, SearchOption.AllDirectories)
                .Select(file => CSharpSyntaxTree.ParseText(File.ReadAllText(file), path: file)).ToArray();

            var headers = ReadTrees(headerSuffix);
            if (headers.Length == 0)
                return;
            var ordinary = ReadTrees(ordinarySuffix);

            // Root and common inputs participate in every architecture, but siblings never bind together.
            string ArchitectureOf(SyntaxTree tree)
            {
                string parent = Path.GetDirectoryName(Path.GetRelativePath(directory, tree.FilePath));
                return parent is "x86" or "x64" or "arm64" ? parent : null;
            }

            var architectures = headers.Concat(ordinary).Select(ArchitectureOf).Where(arch => arch != null).Distinct();
            var outputs = new Dictionary<SyntaxTree, SyntaxNode>();
            foreach (string arch in architectures.DefaultIfEmpty())
            {
                bool Included(SyntaxTree tree) => ArchitectureOf(tree) is not string owner || owner == arch;
                process(headers.Where(Included).ToArray(), ordinary.Where(Included).ToArray(), (tree, root) =>
                {
                    if (outputs.TryGetValue(tree, out var prior) && prior != root && !prior.IsEquivalentTo(root))
                        throw new InvalidOperationException($"Conflicting architecture-specific constant projections for '{tree.FilePath}'.");
                    outputs[tree] = root;
                });
            }

            // Validate all architectures before consuming any shared declarations.
            foreach (var (tree, root) in outputs)
            {
                string path = tree.FilePath.Replace(".headerBindings.cs", ".headerGlobals.cs", StringComparison.Ordinal);
                if (path != tree.FilePath || root != tree.GetRoot())
                    File.WriteAllText(path, root.ToFullString());
            }
        }

        internal static void ProjectHeaderGlobalBindings(string directory)
        {
            ProcessConstantScopes(directory, ".headerBindings.cs", ".constants.cs", ProjectHeaderGlobalBindings);
        }

        private static void ProjectHeaderGlobalBindings(SyntaxTree[] bindings, SyntaxTree[] ordinaryTrees,
            Action<SyntaxTree, SyntaxNode> output)
        {
            var nativeFields = bindings.SelectMany(ApiConstants).ToDictionary(ConstantIdentity, StringComparer.Ordinal);
            var ordinaryFields = ordinaryTrees.SelectMany(ApiConstants).ToDictionary(ConstantIdentity, StringComparer.Ordinal);

            TypeSyntax AliasType(FieldDeclarationSyntax field, HashSet<string> visiting)
            {
                if (field.Declaration.Variables.Single().Initializer?.Value is not IdentifierNameSyntax alias)
                    return null;
                string identity = ConstantIdentity(field);
                if (!visiting.Add(identity))
                    throw new InvalidOperationException($"Cyclic associated constant alias '{identity}'.");
                string target = identity.Substring(0, identity.LastIndexOf('.') + 1) + alias.Identifier.ValueText;
                if (nativeFields.TryGetValue(target, out var native))
                    return ordinaryFields.TryGetValue(target, out var ordinary) ?
                        AliasType(ordinary, visiting) ?? ordinary.Declaration.Type : native.Declaration.Type;
                return ordinaryFields.TryGetValue(target, out var next) ? AliasType(next, visiting) : null;
            }

            // Resolve forward aliases from final public types without moving declarations.
            foreach (var tree in ordinaryTrees)
            {
                var fields = ApiConstants(tree).ToArray();
                var replacements = fields.Select(field => (Field: field, Type: AliasType(field, new(StringComparer.Ordinal))))
                    .Where(item => item.Type != null).ToDictionary(item => item.Field, item => item.Type);
                var root = tree.GetRoot().ReplaceNodes(replacements.Keys, (original, rewritten) =>
                    rewritten.WithDeclaration(rewritten.Declaration.WithType(
                        replacements[original].WithoutTrivia().WithTriviaFrom(rewritten.Declaration.Type))));
                output(tree, root);
            }

            foreach (var tree in bindings)
            {
                var overlaps = ApiConstants(tree).Where(field => ordinaryFields.ContainsKey(ConstantIdentity(field))).ToArray();
                var root = tree.GetRoot().ReplaceNodes(overlaps, (original, rewritten) =>
                {
                    var ordinary = ordinaryFields[ConstantIdentity(original)];
                    var type = AliasType(ordinary, new(StringComparer.Ordinal)) ?? ordinary.Declaration.Type;
                    var variable = rewritten.Declaration.Variables.Single();
                    var nativeValue = variable.Initializer.Value;
                    // The checked conversion preserves the native value or makes the public guard refuse.
                    var projectedValue = SyntaxFactory.CheckedExpression(SyntaxKind.CheckedExpression,
                        SyntaxFactory.CastExpression(type.WithoutTrivia(),
                            SyntaxFactory.ParenthesizedExpression(nativeValue.WithoutTrivia())));
                    return rewritten.WithDeclaration(rewritten.Declaration
                        .WithType(type.WithoutTrivia().WithTriviaFrom(rewritten.Declaration.Type))
                        .WithVariables(SyntaxFactory.SingletonSeparatedList(variable.WithInitializer(
                            variable.Initializer.WithValue(projectedValue.WithTriviaFrom(nativeValue))))));
                });
                output(tree, root);
            }
        }

        internal static void PreserveOrdinaryConstantOwnership(string scraperOutputDir)
        {
            ProcessConstantScopes(scraperOutputDir, ".headerGlobals.cs", ".constants.cs",
                (headers, ordinary, _) => PreserveOrdinaryConstantOwnership(headers, ordinary, null));
        }

        public static void PreserveOrdinaryConstantCompilationOwnership(string compilationDirectory)
        {
            ProcessConstantScopes(compilationDirectory, ".headerGlobals.modified.cs", ".constants.modified.cs",
                PreserveOrdinaryConstantOwnership);
        }

        private static void PreserveOrdinaryConstantOwnership(SyntaxTree[] headers, SyntaxTree[] ordinaryTrees,
            Action<SyntaxTree, SyntaxNode> output)
        {
            var ordinaryFields = ordinaryTrees.SelectMany(ApiConstants)
                .ToDictionary(ConstantIdentity, StringComparer.Ordinal);
            var plans = headers.Select(tree =>
            {
                var matched = ApiConstants(tree).Where(field => ordinaryFields.ContainsKey(ConstantIdentity(field))).ToArray();
                var remaining = tree.GetRoot().RemoveNodes(matched, SyntaxRemoveOptions.KeepExteriorTrivia);
                output?.Invoke(tree, remaining);
                return (Original: tree, Remaining: tree.WithRootAndOptions(remaining, tree.Options), Matched: matched);
            }).ToArray();
            if (!plans.Any(plan => plan.Matched.Length != 0))
                return;

            var references = new[] { MetadataReference.CreateFromFile(typeof(object).Assembly.Location) };
            var options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true);
            var ordinaryCompilation = CSharpCompilation.Create("OrdinaryConstantOwnership",
                ordinaryTrees.Concat(plans.Select(plan => plan.Remaining)), references, options);
            var headerCompilation = CSharpCompilation.Create("HeaderConstantFallbacks",
                plans.Select(plan => plan.Original), references, options);
            foreach (var plan in plans)
            {
                foreach (var fallback in plan.Matched)
                {
                    string identity = ConstantIdentity(fallback);
                    var ordinary = ordinaryFields[identity];
                    var ordinarySymbol = ordinaryCompilation.GetSemanticModel(ordinary.SyntaxTree)
                        .GetDeclaredSymbol(ordinary.Declaration.Variables.Single()) as IFieldSymbol;
                    var fallbackSymbol = headerCompilation.GetSemanticModel(fallback.SyntaxTree)
                        .GetDeclaredSymbol(fallback.Declaration.Variables.Single()) as IFieldSymbol;
                    bool annotationsPreserved = ordinarySymbol != null && fallbackSymbol != null &&
                        fallbackSymbol.GetAttributes().All(attribute =>
                            attribute.AttributeClass != null && attribute.AttributeClass.TypeKind != TypeKind.Error &&
                            attribute.AttributeConstructor != null &&
                            attribute.ConstructorArguments.All(VerifiedAttributeArgument) &&
                            attribute.NamedArguments.All(argument => VerifiedAttributeArgument(argument.Value)) &&
                            ordinarySymbol.GetAttributes().Any(existing =>
                                SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, existing.AttributeClass) &&
                                SymbolEqualityComparer.Default.Equals(attribute.AttributeConstructor, existing.AttributeConstructor) &&
                                attribute.ConstructorArguments.SequenceEqual(existing.ConstructorArguments) &&
                                attribute.NamedArguments.SequenceEqual(existing.NamedArguments)));
                    if (ordinarySymbol == null || fallbackSymbol == null ||
                        !ordinarySymbol.HasConstantValue || !fallbackSymbol.HasConstantValue ||
                        ordinarySymbol.Type.SpecialType == SpecialType.None ||
                        ordinarySymbol.Type.SpecialType != fallbackSymbol.Type.SpecialType ||
                        !Equals(ordinarySymbol.ConstantValue, fallbackSymbol.ConstantValue) || !annotationsPreserved)
                    {
                        throw new InvalidOperationException($"Header global {identity} conflicts with ordinary constant type, value or annotations, or cannot be verified in '{plan.Original.FilePath}'.");
                    }
                }
            }
        }

        private static IEnumerable<FieldDeclarationSyntax> ApiConstants(SyntaxTree tree)
        {
            return tree.GetRoot().DescendantNodes().OfType<FieldDeclarationSyntax>()
                .Where(field => field.Parent is ClassDeclarationSyntax owner && owner.Identifier.ValueText == "Apis" &&
                    field.Modifiers.Any(SyntaxKind.ConstKeyword));
        }

        private static bool VerifiedAttributeArgument(TypedConstant value)
        {
            return value.Kind != TypedConstantKind.Error &&
                (value.Type == null || value.Type.TypeKind != TypeKind.Error) &&
                (value.Kind != TypedConstantKind.Type || value.Value is ITypeSymbol type && type.TypeKind != TypeKind.Error) &&
                (value.Kind != TypedConstantKind.Array || value.IsNull || value.Values.All(VerifiedAttributeArgument));
        }

        private static string ConstantIdentity(FieldDeclarationSyntax field)
        {
            return string.Join(".", field.Ancestors().OfType<BaseNamespaceDeclarationSyntax>().Reverse()
                .Select(owner => owner.Name.ToString()).Append(field.Declaration.Variables.Single().Identifier.ValueText));
        }

        private static bool IsValidCsSourceFile(string fileName)
        {
            if (fileName.EndsWith(".modified.cs") || fileName.EndsWith(".enums.cs") || fileName.EndsWith(".constants.cs") ||
                fileName.EndsWith(".headerBindings.cs", StringComparison.Ordinal))
            {
                return false;
            }

            return true;
        }

        private class ConstantsFinder
        {
            public static Dictionary<string, string> GetConstantsNamesAndTypes(SyntaxTree tree)
            {
                Dictionary<string, string> constantsNamesAndTypes = new();

                new TreeWalker(tree, constantsNamesAndTypes);

                return constantsNamesAndTypes;
            }

            private class TreeWalker : CSharpSyntaxWalker
            {
                Dictionary<string, string> constantsNamesAndTypes;

                public TreeWalker(SyntaxTree tree, Dictionary<string, string> constantsNamesAndTypes)
                {
                    this.constantsNamesAndTypes = constantsNamesAndTypes;
                    this.Visit(tree.GetRoot());
                }

                public override void VisitClassDeclaration(ClassDeclarationSyntax node)
                {
                    if (node.Identifier.Text == "Apis")
                    {
                        foreach (FieldDeclarationSyntax field in node.Members.Where(m => m is FieldDeclarationSyntax))
                        {
                            string mods = field.Modifiers.ToString();
                            
                            if (mods.Contains("const") || mods.Contains("static readonly"))
                            {
                                this.AddNameToMap(field);
                            }
                        }
                    }

                    // Don't process the node as we don't need anything else
                }

                private void AddNameToMap(FieldDeclarationSyntax node)
                {
                    string name = SyntaxUtils.GetFullName(node, false);

                    if (!string.IsNullOrEmpty(name))
                    {
                        if (!this.constantsNamesAndTypes.ContainsKey(name))
                        {
                            var typeName = node.Declaration.Type.ToString();
                            this.constantsNamesAndTypes.Add(name, typeName);
                        }
                    }
                }
            }
        }

        private class NameToNamespaceFinder
        {
            public static Dictionary<string, string> GetNamesToNamespaces(SyntaxTree tree, NameOptions nameOptions)
            {
                Dictionary<string, string> namesToNamespaces = new Dictionary<string, string>();

                new TreeWalker(tree, namesToNamespaces, nameOptions);

                return namesToNamespaces;
            }

            private class TreeWalker : CSharpSyntaxWalker
            {
                private Dictionary<string, string> namesToNamespaces;
                private NameOptions nameOptions;

                public TreeWalker(SyntaxTree tree, Dictionary<string, string> namesToNamespaces, NameOptions nameOptions)
                {
                    this.nameOptions = nameOptions;
                    this.namesToNamespaces = namesToNamespaces;
                    this.Visit(tree.GetRoot());
                }

                public override void VisitEnumDeclaration(EnumDeclarationSyntax node)
                {
                    if (this.nameOptions.HasFlag(NameOptions.Enums))
                    {
                        this.AddNameToMap(node);
                    }

                    // Don't process the node as we don't need anything else
                }

                public override void VisitClassDeclaration(ClassDeclarationSyntax node)
                {
                    if (this.nameOptions.HasFlag(NameOptions.Methods))
                    {
                        if (node.Identifier.Text == "Apis")
                        {
                            foreach (MethodDeclarationSyntax method in node.Members.Where(m => m is MethodDeclarationSyntax))
                            {
                                this.AddNameToMap(method);
                            }
                        }
                    }

                    // Don't process the node as we don't need anything else
                }

                public override void VisitDelegateDeclaration(DelegateDeclarationSyntax node)
                {
                    if (this.nameOptions.HasFlag(NameOptions.Delegates))
                    {
                        this.AddNameToMap(node);
                    }

                    // Don't process the node as we don't need anything else
                }

                public override void VisitStructDeclaration(StructDeclarationSyntax node)
                {
                    if (this.nameOptions.HasFlag(NameOptions.Structs))
                    {
                        if (!SyntaxUtils.IsEmptyStruct(node))
                        {
                            this.AddNameToMap(node);
                        }
                    }

                    // Don't process the node as we don't want nested structs
                }

                private void AddNameToMap(SyntaxNode node)
                {
                    string name = SyntaxUtils.GetFullName(node, false);
                    string ns = SyntaxUtils.GetEnclosingNamespace(node);

                    if (!string.IsNullOrEmpty(name) && !string.IsNullOrEmpty(ns))
                    {
                        if (!this.namesToNamespaces.ContainsKey(name))
                        {
                            this.namesToNamespaces.Add(name, ns);
                        }
                    }
                }
            }
        }
    }
}

