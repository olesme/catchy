using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Catchy.SourceGenerator
{
    // A quantified entry (ThatEachOf<T>, ThatAnyOf<T>, ThatNoneOf<T>) takes T from the items, while the single-value
    // entry for a type may start the chain with a different value type: That(string? v) gives ValueAssertions<string?>,
    // That(DateTime v) gives ValueAssertions<DateTime?>. The assertions for that type are declared on the entry's value
    // type, so over a string[] they warn about nullability and over a DateTime[] they don't apply at all.
    //
    // For every such single-value entry declared in this compilation, this emits typed overloads of each quantified
    // entry (and of its arity overloads) that start the chain with the entry's value type. They forward to the generic
    // entry, so the chain text, the source location, hooks and soft mode are those of the generic entry.
    public sealed partial class CatchyIncrementalGenerator
    {
        private const string AsserterFqn = "Catchy.Asserter";
        private const string QuantifiedAssertionsMetadataName = "Catchy.QuantifiedAssertions`1";
        private const string ValueAssertionsMetadataName = "Catchy.ValueAssertions`1";

        private static readonly SymbolDisplayFormat QuantifiedTypeFormat = SymbolDisplayFormat.FullyQualifiedFormat
            .AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

        // A generic quantified entry: QuantifiedAssertions<T> Name<T>(this Asserter a, IEnumerable<T> values, optional...).
        private sealed record QuantifiedTemplate(
            string ContainingType,
            string Name,
            string SelfType,
            string SelfName,
            string ValuesName,
            string TypeParameter,
            ImmutableArray<ExtraParam> Trailing,
            int ArityFrom,
            int ArityTo);

        // Items of ItemType start the chain as ValueType; Wrap when the value type is Nullable<ItemType>.
        private sealed record QuantifiedItemType(string Namespace, string ClassName, string ItemType, string ValueType, bool Wrap);

        private sealed record QuantifiedEntriesModel(
            ImmutableArray<QuantifiedTemplate> Templates,
            ImmutableArray<QuantifiedItemType> ItemTypes);

        private static QuantifiedEntriesModel DiscoverQuantifiedEntries(Compilation compilation)
        {
            var none = new QuantifiedEntriesModel(ImmutableArray<QuantifiedTemplate>.Empty, ImmutableArray<QuantifiedItemType>.Empty);
            var asserter = compilation.GetTypeByMetadataName(AsserterFqn);
            var quantified = compilation.GetTypeByMetadataName(QuantifiedAssertionsMetadataName);
            var valueAssertions = compilation.GetTypeByMetadataName(ValueAssertionsMetadataName);
            var enumerable = compilation.GetSpecialType(SpecialType.System_Collections_Generic_IEnumerable_T);
            if (asserter is null || quantified is null || valueAssertions is null)
                return none;

            var templates = DiscoverQuantifiedTemplates(compilation, asserter, quantified, enumerable);
            if (templates.Length == 0)
                return none;

            var itemTypes = DiscoverQuantifiedItemTypes(compilation, asserter, valueAssertions, enumerable, templates);
            return new QuantifiedEntriesModel(templates, itemTypes);
        }

        private static ImmutableArray<QuantifiedTemplate> DiscoverQuantifiedTemplates(
            Compilation compilation, INamedTypeSymbol asserter, INamedTypeSymbol quantified, INamedTypeSymbol enumerable)
        {
            var builder = ImmutableArray.CreateBuilder<QuantifiedTemplate>();
            var assemblies = new List<IAssemblySymbol> { compilation.Assembly };
            if (!SymbolEqualityComparer.Default.Equals(asserter.ContainingAssembly, compilation.Assembly))
                assemblies.Add(asserter.ContainingAssembly);

            foreach (var assembly in assemblies)
            foreach (var type in EnumerateAllTypesForExternalRules(assembly.GlobalNamespace))
            {
                if (!type.IsStatic || type.DeclaredAccessibility != Accessibility.Public)
                    continue;

                foreach (var method in type.GetMembers().OfType<IMethodSymbol>())
                {
                    if (!method.IsExtensionMethod || method.DeclaredAccessibility != Accessibility.Public
                        || method.TypeParameters.Length != 1 || method.Parameters.Length < 2
                        || !IsAsserter(method.Parameters[0].Type, asserter))
                        continue;

                    var t = method.TypeParameters[0];
                    if (method.ReturnType is not INamedTypeSymbol returned
                        || !SymbolEqualityComparer.Default.Equals(returned.OriginalDefinition, quantified)
                        || !SymbolEqualityComparer.Default.Equals(returned.TypeArguments[0], t))
                        continue;

                    var values = method.Parameters[1];
                    if (values.Type is not INamedTypeSymbol valuesType
                        || !SymbolEqualityComparer.Default.Equals(valuesType.OriginalDefinition, enumerable)
                        || !SymbolEqualityComparer.Default.Equals(valuesType.TypeArguments[0], t)
                        || method.Parameters.Skip(2).Any(p => !p.IsOptional))
                        continue;

                    var trailing = method.Parameters.Skip(2)
                        .Select(p => new ExtraParam(
                            p.Type.ToDisplayString(QuantifiedTypeFormat),
                            p.Name,
                            p.HasExplicitDefaultValue ? FormatDefault(p.ExplicitDefaultValue) : "default",
                            GetCallerExpressionTarget(p),
                            GetCallerInfo(p)))
                        .ToImmutableArray();

                    var (from, to) = ReadArityRange(method, values.Name);
                    builder.Add(new QuantifiedTemplate(
                        type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                        method.Name,
                        method.Parameters[0].Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                        method.Parameters[0].Name,
                        values.Name,
                        t.Name,
                        trailing,
                        from, to));
                }
            }

            return builder.ToImmutable();
        }

        // The arity overloads the template declares with [GenerateArityOverloads] for its values parameter; 0..-1 when none.
        private static (int From, int To) ReadArityRange(IMethodSymbol method, string valuesName)
        {
            foreach (var attr in method.GetAttributes())
            {
                if (attr.AttributeClass?.ToDisplayString() != GenerateArityOverloadsFqn)
                    continue;

                string target = "values";
                int from = 2, to = 5;
                if (attr.ConstructorArguments.Length > 0 && attr.ConstructorArguments[0].Value is string t) target = t;
                if (attr.ConstructorArguments.Length > 1 && attr.ConstructorArguments[1].Value is int f) from = f;
                if (attr.ConstructorArguments.Length > 2 && attr.ConstructorArguments[2].Value is int u) to = u;
                if (target == valuesName)
                    return (from, to);
            }
            return (0, -1);
        }

        private static ImmutableArray<QuantifiedItemType> DiscoverQuantifiedItemTypes(
            Compilation compilation, INamedTypeSymbol asserter, INamedTypeSymbol valueAssertions,
            INamedTypeSymbol enumerable, ImmutableArray<QuantifiedTemplate> templates)
        {
            var found = new List<(ITypeSymbol Item, ITypeSymbol Value, bool Wrap, INamedTypeSymbol Owner)>();

            foreach (var type in EnumerateAllTypesForExternalRules(compilation.Assembly.GlobalNamespace))
            {
                if (!type.IsStatic || type.DeclaredAccessibility != Accessibility.Public || type.ContainingType is not null)
                    continue;

                foreach (var method in type.GetMembers().OfType<IMethodSymbol>())
                {
                    // A single-value entry: ValueAssertions<V> X(this Asserter a, P value, optional...).
                    if (!method.IsExtensionMethod || method.DeclaredAccessibility != Accessibility.Public
                        || method.IsGenericMethod || method.Parameters.Length < 2
                        || !IsAsserter(method.Parameters[0].Type, asserter)
                        || method.Parameters.Skip(2).Any(p => !p.IsOptional)
                        || method.ReturnType is not INamedTypeSymbol returned
                        || !SymbolEqualityComparer.Default.Equals(returned.OriginalDefinition, valueAssertions))
                        continue;

                    var value = returned.TypeArguments[0];
                    var parameter = method.Parameters[1].Type;
                    if (!TryMapItem(parameter, value, out var item, out var wrap))
                        continue;

                    found.Add((item, value, wrap, type));

                    // Entries generated from this one by [GenerateTypedOverloads] (That(DateTime) -> That(DateTimeOffset))
                    // follow the same mapping for each target type.
                    foreach (var target in ReadTypedOverloadTargets(method, item))
                    {
                        var targetValue = wrap
                            ? compilation.GetSpecialType(SpecialType.System_Nullable_T).Construct(target)
                            : target.WithNullableAnnotation(NullableAnnotation.Annotated);
                        found.Add((target, targetValue, wrap, type));
                    }
                }
            }

            var referencedTyped = ReferencedTypedOverloads(compilation, asserter, enumerable, templates);

            var builder = ImmutableArray.CreateBuilder<QuantifiedItemType>();
            foreach (var group in found.GroupBy(f => f.Item, SymbolEqualityComparer.Default))
            {
                // Two entries that start the same item type differently: no single answer, so no overloads.
                var first = group.First();
                if (group.Any(g => !SymbolEqualityComparer.Default.Equals(g.Value, first.Value)))
                    continue;

                // A typed overload for this item type that already exists wins; generating another one would make every
                // call ambiguous. It can be hand-written next to the entry, or come with a referenced assembly: an entry
                // of the user's for string? (ThatJson(string? json)) must not add a second ThatEachOf over string? items
                // next to the one Catchy ships.
                if (templates.Any(t => HasTypedOverload(compilation, first.Owner, t.Name, first.Item, enumerable)
                                    || referencedTyped.Contains((t.Name, first.Item))))
                    continue;

                builder.Add(new QuantifiedItemType(
                    first.Owner.ContainingNamespace.IsGlobalNamespace ? "" : first.Owner.ContainingNamespace.ToDisplayString(),
                    first.Owner.Name + "QuantifiedEntries",
                    first.Item.ToDisplayString(QuantifiedTypeFormat),
                    first.Value.ToDisplayString(QuantifiedTypeFormat),
                    first.Wrap));
            }

            return builder.ToImmutable();
        }

        // Item type for a single-value entry whose value type differs from what T is inferred as:
        //   That(string? v) -> ValueAssertions<string?>: items string?, so string[] and string?[] both bind;
        //   That(DateTime v) -> ValueAssertions<DateTime?>: items DateTime, wrapped into DateTime?.
        // Entries whose value type is the item type (That(int) -> ValueAssertions<int>) need nothing.
        private static bool TryMapItem(ITypeSymbol parameter, ITypeSymbol value, out ITypeSymbol item, out bool wrap)
        {
            item = parameter;
            wrap = false;
            if (parameter is ITypeParameterSymbol || value is ITypeParameterSymbol)
                return false;

            if (value.IsReferenceType)
            {
                if (value.NullableAnnotation != NullableAnnotation.Annotated
                    || !SymbolEqualityComparer.Default.Equals(parameter, value))
                    return false;
                item = value;
                return true;
            }

            if (value is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable
                && SymbolEqualityComparer.Default.Equals(parameter, nullable.TypeArguments[0]))
            {
                wrap = true;
                return true;
            }

            return false;
        }

        private static IEnumerable<ITypeSymbol> ReadTypedOverloadTargets(IMethodSymbol method, ITypeSymbol item)
        {
            foreach (var attr in method.GetAttributes())
            {
                if (attr.AttributeClass?.ToDisplayString() != GenerateTypedOverloadsAttributeFqn)
                    continue;

                var template = attr.NamedArguments.FirstOrDefault(n => n.Key == "TemplateType").Value.Value as ITypeSymbol;
                if (template is not null && !SymbolEqualityComparer.Default.Equals(template, item))
                    continue;

                foreach (var arg in attr.ConstructorArguments)
                {
                    var values = arg.Kind == TypedConstantKind.Array ? arg.Values : ImmutableArray.Create(arg);
                    foreach (var v in values)
                        if (v.Value is ITypeSymbol target)
                            yield return target;
                }
            }
        }

        private static bool HasTypedOverload(Compilation compilation, INamedTypeSymbol owner, string name,
            ITypeSymbol item, INamedTypeSymbol enumerable)
            => owner.GetMembers(name).OfType<IMethodSymbol>().Any(m =>
                !m.IsGenericMethod && m.Parameters.Length >= 2
                && m.Parameters[1].Type is INamedTypeSymbol p
                && SymbolEqualityComparer.Default.Equals(p.OriginalDefinition, enumerable)
                && SymbolEqualityComparer.Default.Equals(p.TypeArguments[0], item));

        // Typed quantified overloads (non-generic, Asserter receiver, IEnumerable<item> values) in the assemblies this
        // compilation references that are Catchy or built on it. Item types are compared ignoring nullability.
        private static HashSet<(string Name, ITypeSymbol Item)> ReferencedTypedOverloads(Compilation compilation,
            INamedTypeSymbol asserter, INamedTypeSymbol enumerable, ImmutableArray<QuantifiedTemplate> templates)
        {
            var names = new HashSet<string>(templates.Select(t => t.Name));
            var result = new HashSet<(string, ITypeSymbol)>(new NameAndTypeComparer());
            var catchy = asserter.ContainingAssembly;

            foreach (var assembly in compilation.SourceModule.ReferencedAssemblySymbols)
            {
                var builtOnCatchy = SymbolEqualityComparer.Default.Equals(assembly, catchy)
                    || assembly.Modules.Any(m => m.ReferencedAssemblySymbols.Any(r => SymbolEqualityComparer.Default.Equals(r, catchy)));
                if (!builtOnCatchy)
                    continue;

                foreach (var type in EnumerateAllTypesForExternalRules(assembly.GlobalNamespace))
                {
                    if (!type.IsStatic || type.DeclaredAccessibility != Accessibility.Public || !type.MightContainExtensionMethods)
                        continue;

                    foreach (var method in type.GetMembers().OfType<IMethodSymbol>())
                    {
                        if (!names.Contains(method.Name) || method.IsGenericMethod || !method.IsExtensionMethod
                            || method.DeclaredAccessibility != Accessibility.Public || method.Parameters.Length < 2
                            || !IsAsserter(method.Parameters[0].Type, asserter)
                            || method.Parameters[1].Type is not INamedTypeSymbol values
                            || !SymbolEqualityComparer.Default.Equals(values.OriginalDefinition, enumerable))
                            continue;

                        result.Add((method.Name, values.TypeArguments[0]));
                    }
                }
            }

            return result;
        }

        private sealed class NameAndTypeComparer : IEqualityComparer<(string Name, ITypeSymbol Item)>
        {
            public bool Equals((string Name, ITypeSymbol Item) x, (string Name, ITypeSymbol Item) y)
                => x.Name == y.Name && SymbolEqualityComparer.Default.Equals(x.Item, y.Item);

            public int GetHashCode((string Name, ITypeSymbol Item) obj)
                => obj.Name.GetHashCode() ^ SymbolEqualityComparer.Default.GetHashCode(obj.Item);
        }

        private static bool IsAsserter(ITypeSymbol type, INamedTypeSymbol asserter)
        {
            for (var t = type as INamedTypeSymbol; t is not null; t = t.BaseType)
                if (SymbolEqualityComparer.Default.Equals(t, asserter))
                    return true;
            return false;
        }

        private static void EmitQuantifiedEntries(SourceProductionContext spc, QuantifiedEntriesModel model)
        {
            if (model.Templates.Length == 0 || model.ItemTypes.Length == 0)
                return;

            var sb = new StringBuilder();
            sb.Append("""
                // <auto-generated/>
                #nullable enable
                using System;
                using System.Collections.Generic;
                using System.Diagnostics;
                using System.Runtime.CompilerServices;
                using Catchy.Sdk;


                """);

            foreach (var group in model.ItemTypes.GroupBy(i => (i.Namespace, i.ClassName)))
            {
                var hasNamespace = group.Key.Namespace.Length > 0;
                if (hasNamespace)
                {
                    sb.AppendLine($"namespace {group.Key.Namespace}");
                    sb.AppendLine("{");
                }
                sb.AppendLine($"    /// <summary>Quantified entries over item types whose single-value entry starts the chain with another value type.</summary>");
                sb.AppendLine($"    public static class {group.Key.ClassName}");
                sb.AppendLine("    {");
                foreach (var itemType in group)
                foreach (var template in model.Templates)
                {
                    EmitQuantifiedCollectionOverload(sb, template, itemType);
                    if (template.ArityTo >= template.ArityFrom)
                        EmitSingleArityMethod(sb, ArityModelFor(template, itemType, group.Key.Namespace, group.Key.ClassName));
                }
                sb.AppendLine("    }");
                if (hasNamespace)
                    sb.AppendLine("}");
                sb.AppendLine();
            }

            spc.AddSource("QuantifiedEntries.g.cs", SourceText.From(sb.ToString(), Encoding.UTF8));
        }

        private static void EmitQuantifiedCollectionOverload(StringBuilder sb, QuantifiedTemplate template, QuantifiedItemType itemType)
        {
            var parameters = string.Concat(template.Trailing.Select(p =>
            {
                var attribute = p.CaeTarget is not null
                    ? $"[CallerArgumentExpression(nameof({p.CaeTarget}))] "
                    : p.CallerInfo is not null ? $"[{p.CallerInfo}] " : "";
                return $", {attribute}{p.Type} {p.Name} = {p.Default}";
            }));
            var forwarded = string.Concat(template.Trailing.Select(p => $", {p.Name}: {p.Name}"));
            var values = itemType.Wrap
                ? $"global::System.Linq.Enumerable.Select({template.ValuesName}, static v => ({itemType.ValueType})v)"
                : template.ValuesName;

            AppendGeneratedSummary(sb, 2,
                $"{template.Name} for {itemType.ItemType} items, asserted as {itemType.ValueType} like the single-value entry.");
            sb.AppendLine("        [DebuggerHidden, StackTraceHidden, AssertionMethod]");
            sb.AppendLine($"        public static global::Catchy.QuantifiedAssertions<{itemType.ValueType}> {template.Name}(this {template.SelfType} {template.SelfName}, global::System.Collections.Generic.IEnumerable<{itemType.ItemType}> {template.ValuesName}{parameters})");
            sb.AppendLine($"            => {template.ContainingType}.{template.Name}<{itemType.ValueType}>({template.SelfName}, {values}{forwarded});");
            sb.AppendLine();
        }

        // The arity overloads forward to the typed collection overload above, by the same emitter as the generic ones.
        private static ArityMethodModel ArityModelFor(QuantifiedTemplate template, QuantifiedItemType itemType, string ns, string className)
            => new(
                ns,
                className,
                template.Name,
                $"global::Catchy.QuantifiedAssertions<{itemType.ValueType}>",
                template.SelfType,
                template.SelfName,
                itemType.ItemType,
                template.ValuesName,
                template.Trailing.FirstOrDefault(p => p.CaeTarget == template.ValuesName)?.Name,
                template.Trailing,
                ImmutableArray<string>.Empty,
                ImmutableArray<string>.Empty,
                template.ArityFrom,
                template.ArityTo,
                ShapeElementType: template.TypeParameter);
    }
}
