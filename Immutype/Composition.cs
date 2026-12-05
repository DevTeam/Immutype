// ReSharper disable UnusedMember.Local
// ReSharper disable PartialTypeWithSinglePart

namespace Immutype;

using Core;
using Pure.DI;
using static Pure.DI.Tag;

internal partial class Composition
{
    private static void Setup() => DI.Setup()
        .Root<(
            ISourceBuilder SourceBuilder,
            IComponentsBuilder ComponentsBuilder,
            ITypeSyntaxFilter SyntaxFilter,
            ITypeSpecFactory TypeSpecFactory,
            ISyntaxInfo SyntaxInfo)>(nameof(Root))
        .PerBlock<SourceBuilder, SyntaxInfo, NameService, ExtensionsFactory, MethodsFactory, MethodWriter, DataContainerFactory, CommentsGenerator,
            Information, Comments, TypeSyntaxFilter, ComponentsBuilder, TypeSpecFactory>()
        .PerBlock<MethodWithFactory, MethodAddRemoveFactory, MethodDictionaryFactory>(Unique);
}
