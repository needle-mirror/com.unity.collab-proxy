using System.Collections.Generic;
using System.IO;

using Unity.PlasticSCM.Editor.Diff.Asset.Common.Meta;
using Unity.PlasticSCM.Editor.Diff.Asset.Common.Property;
using Unity.PlasticSCM.Editor.Diff.Asset.Diff.Property;

namespace Unity.PlasticSCM.Editor.Diff.Asset.Diff.ScriptableSingletonFile
{
    internal static class ScriptableSingletonDiffs
    {
        internal static List<ObjectDiff> BuildDiffData(
            string srcFile, string dstFile, string className)
        {
            PropertyDiffNode diffTree = PropertyDiffs.BuildDiffTree(
                ReadTree(srcFile), ReadTree(dstFile));

            if (diffTree == null || diffTree.Children.Count == 0)
                return new List<ObjectDiff>();

            // A ScriptableSingleton only saves its own instance, so the file has a single document
            PropertyDiffNode rootObject = diffTree.Children[0];

            return new List<ObjectDiff>
            {
                new ObjectDiff
                {
                    MetaFileName = Path.GetFileName(srcFile),
                    MetaSectionName = className,
                    DiffType = rootObject.DiffType,
                    PropertyDiffTree = PropertyDiffNode.CreateRoot(
                        new List<PropertyDiffNode>(rootObject.Children))
                }
            };
        }

        static PropertyTreeNode ReadTree(string file)
        {
            return IgnoredProperties.FilterSections(
                MetaPropertyTreeBuilder.Build(File.ReadAllBytes(file)));
        }
    }
}
