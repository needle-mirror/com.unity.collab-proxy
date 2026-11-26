using System.Collections.Generic;
using System.IO;

using Unity.PlasticSCM.Editor.Diff.Asset.Common.Meta;
using Unity.PlasticSCM.Editor.Diff.Asset.Common.Property;

namespace Unity.PlasticSCM.Editor.Diff.Asset.Content.ScriptableSingletonFile
{
    internal static class ScriptableSingletonContents
    {
        internal static List<ObjectContent> BuildContentData(string file, string className)
        {
            PropertyTreeNode tree = IgnoredProperties.FilterSections(
                MetaPropertyTreeBuilder.Build(File.ReadAllBytes(file)));

            if (tree.Children.Count == 0)
                return new List<ObjectContent>();

            // A ScriptableSingleton only saves its own instance, so the file has a single document
            PropertyTreeNode rootObject = tree.Children[0];

            return new List<ObjectContent>
            {
                new ObjectContent
                {
                    MetaFileName = Path.GetFileName(file),
                    MetaSectionName = className,
                    PropertyTree = PropertyTreeNode.CreateRoot(
                        new List<PropertyTreeNode>(rootObject.Children))
                }
            };
        }
    }
}
