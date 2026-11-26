using System.Collections.Generic;
using Unity.PlasticSCM.Editor.Diff.Asset.Common.Property;
using Unity.PlasticSCM.Editor.Diff.Asset.Diff.Property;
using UnityEditor;

using Unity.PlasticSCM.Editor.Diff.Asset.Common;

namespace Unity.PlasticSCM.Editor.Diff.Asset.Diff.UnityObject
{
    internal static class IdentityPairedDiffs
    {
        internal static void Build(
            Dictionary<long, UnityEngine.Object> srcById,
            Dictionary<long, UnityEngine.Object> dstById,
            FileIdInfo srcFileIdInfo,
            FileIdInfo dstFileIdInfo,
            Dictionary<UnityEngine.Object, DataLossKind> srcDataLoss,
            Dictionary<UnityEngine.Object, DataLossKind> dstDataLoss,
            List<ObjectDiffPair> pairs)
        {
            Dictionary<long, long> srcBlockHashes = srcFileIdInfo.HashByFileId;
            Dictionary<long, long> dstBlockHashes = dstFileIdInfo.HashByFileId;

            HashSet<long> ownersOfUnloadedChanges = FindOwnersOfUnloadedChanges(
                srcFileIdInfo, dstFileIdInfo, srcById, dstById);

            ClearMissingScriptsThatHideNoChanges(
                srcById, dstById, ownersOfUnloadedChanges, srcDataLoss, dstDataLoss);

            HashSet<long> matchedDstIds = new HashSet<long>();

            foreach (KeyValuePair<long, UnityEngine.Object> kvp in srcById)
            {
                if (!dstById.TryGetValue(kvp.Key, out UnityEngine.Object dstObj))
                {
                    AddRemovedDiff(kvp.Value, srcDataLoss, pairs);
                    continue;
                }

                matchedDstIds.Add(kvp.Key);

                if (IsBlockUnchanged(kvp.Key, srcBlockHashes, dstBlockHashes)
                    && !ownersOfUnloadedChanges.Contains(kvp.Key))
                    continue;

                AddModifiedDiff(
                    kvp.Value, dstObj, srcDataLoss, dstDataLoss, pairs);
            }

            foreach (KeyValuePair<long, UnityEngine.Object> kvp in dstById)
            {
                if (!matchedDstIds.Contains(kvp.Key))
                    AddAddedDiff(kvp.Value, dstDataLoss, pairs);
            }
        }

        internal static Dictionary<long, UnityEngine.Object> BuildFileIdMap(
            UnityEngine.Object[] objects)
        {
            // SerializedFileObjects returns objects in an order that does not
            // match the YAML block order, so we cannot zip by index. Read each
            // object's actual local file ID from its serialized state instead.
            Dictionary<long, UnityEngine.Object> map =
                new Dictionary<long, UnityEngine.Object>(objects.Length);

            foreach (UnityEngine.Object obj in objects)
            {
                if (obj == null)
                    continue;

                long fileId = obj.GetLocalFileId();
                if (fileId == 0)
                    continue;

                map[fileId] = obj;
            }

            return map;
        }

        internal static int CountNonNull(UnityEngine.Object[] objects)
        {
            int n = 0;
            foreach (UnityEngine.Object o in objects)
                if (o != null) n++;
            return n;
        }

        // Foundational diff builders. Used by both this pass and NameMatchedDiffs.
        internal static void AddModifiedDiff(
            UnityEngine.Object srcObj,
            UnityEngine.Object dstObj,
            Dictionary<UnityEngine.Object, DataLossKind> srcDataLoss,
            Dictionary<UnityEngine.Object, DataLossKind> dstDataLoss,
            List<ObjectDiffPair> pairs)
        {
            ObjectDiffPair pair = new ObjectDiffPair
            {
                SrcObject = srcObj,
                DstObject = dstObj,
                Diff =
                {
                    DataLoss = DataLossDetection.PickMoreSpecific(
                        DataLossDetection.LookupOrNone(srcDataLoss, srcObj),
                        DataLossDetection.LookupOrNone(dstDataLoss, dstObj))
                }
            };
            ObjectDiff diff = pair.Diff;

            using (SerializedObject srcSO = new SerializedObject(srcObj))
            using (SerializedObject dstSO = new SerializedObject(dstObj))
            {
                PropertyTreeNode srcTree = PropertyTreeBuilder.Build(srcSO);
                PropertyTreeNode dstTree = PropertyTreeBuilder.Build(dstSO);

                diff.PropertyDiffTree = PropertyDiffs.BuildDiffTree(srcTree, dstTree);

                if (diff.PropertyDiffTree == null)
                {
                    // No visible property diff. Keep the entry only when a
                    // per-object DataLossDetection rule already flagged the
                    // object — the loader dropped serialized data and the
                    // empty tree is a symptom of that loss (e.g. AOC with
                    // null controller wipes m_Clips, FallbackEditorWindow
                    // strips everything but base EditorWindow fields).
                    // Otherwise the YAML difference was in fields the
                    // property tree filters out (m_Component reorder,
                    // etc.) and there is nothing for the user to see.
                    if (diff.DataLoss == DataLossKind.None)
                        return;
                }

                diff.DiffType = DiffType.Modified;

                pairs.Add(pair);
            }
        }

        internal static void AddAddedDiff(
            UnityEngine.Object dstObj,
            Dictionary<UnityEngine.Object, DataLossKind> dstDataLoss,
            List<ObjectDiffPair> pairs)
        {
            ObjectDiffPair pair = new ObjectDiffPair
            {
                DstObject = dstObj,
                Diff =
                {
                    DiffType = DiffType.Added,
                    DataLoss = DataLossDetection.LookupOrNone(dstDataLoss, dstObj)
                }
            };
            ObjectDiff diff = pair.Diff;

            using (SerializedObject dstSO = new SerializedObject(dstObj))
            {
                PropertyTreeNode dstTree = PropertyTreeBuilder.Build(dstSO);
                diff.PropertyDiffTree = PropertyDiffs.BuildDiffTree(null, dstTree);
            }

            pairs.Add(pair);
        }

        internal static void AddRemovedDiff(
            UnityEngine.Object srcObj,
            Dictionary<UnityEngine.Object, DataLossKind> srcDataLoss,
            List<ObjectDiffPair> pairs)
        {
            ObjectDiffPair pair = new ObjectDiffPair
            {
                SrcObject = srcObj,
                Diff =
                {
                    DiffType = DiffType.Removed,
                    DataLoss = DataLossDetection.LookupOrNone(srcDataLoss, srcObj)
                }
            };
            ObjectDiff diff = pair.Diff;

            using (SerializedObject srcSO = new SerializedObject(srcObj))
            {
                PropertyTreeNode srcTree = PropertyTreeBuilder.Build(srcSO);
                diff.PropertyDiffTree = PropertyDiffs.BuildDiffTree(srcTree, null);
            }

            pairs.Add(pair);
        }

        static bool IsBlockUnchanged(
            long fileId,
            Dictionary<long, long> srcBlockHashes,
            Dictionary<long, long> dstBlockHashes)
        {
            return srcBlockHashes.TryGetValue(fileId, out long srcHash)
                && dstBlockHashes.TryGetValue(fileId, out long dstHash)
                && srcHash == dstHash;
        }

        // A changed object the loader did not return (a preview scene skips components whose
        // script cannot be resolved) has no diff of its own: its GameObject is compared instead,
        // so the data loss DataLossDetection flagged on it reaches the diff.
        static HashSet<long> FindOwnersOfUnloadedChanges(
            FileIdInfo srcFileIdInfo,
            FileIdInfo dstFileIdInfo,
            Dictionary<long, UnityEngine.Object> srcById,
            Dictionary<long, UnityEngine.Object> dstById)
        {
            HashSet<long> result = new HashSet<long>();

            AddOwnersOfUnloadedChanges(srcFileIdInfo, dstFileIdInfo, srcById, result);
            AddOwnersOfUnloadedChanges(dstFileIdInfo, srcFileIdInfo, dstById, result);

            return result;
        }

        static void AddOwnersOfUnloadedChanges(
            FileIdInfo fileIdInfo,
            FileIdInfo otherFileIdInfo,
            Dictionary<long, UnityEngine.Object> loadedById,
            HashSet<long> result)
        {
            foreach (KeyValuePair<long, long> block in fileIdInfo.HashByFileId)
            {
                if (loadedById.ContainsKey(block.Key))
                    continue;

                if (otherFileIdInfo.HashByFileId.TryGetValue(block.Key, out long otherHash)
                    && otherHash == block.Value)
                    continue;

                if (fileIdInfo.OwnerGameObjectByFileId.TryGetValue(block.Key, out long owner))
                    result.Add(owner);
            }
        }

        // A GameObject on both sides whose missing-script components did not change hides
        // nothing, even when the GameObject itself changed. Added and removed GameObjects keep
        // the flag: their missing-script components are added or removed with them.
        static void ClearMissingScriptsThatHideNoChanges(
            Dictionary<long, UnityEngine.Object> srcById,
            Dictionary<long, UnityEngine.Object> dstById,
            HashSet<long> ownersOfUnloadedChanges,
            Dictionary<UnityEngine.Object, DataLossKind> srcDataLoss,
            Dictionary<UnityEngine.Object, DataLossKind> dstDataLoss)
        {
            foreach (KeyValuePair<long, UnityEngine.Object> kvp in srcById)
            {
                if (ownersOfUnloadedChanges.Contains(kvp.Key))
                    continue;

                if (!dstById.TryGetValue(kvp.Key, out UnityEngine.Object dstObj))
                    continue;

                RemoveMissingScriptComponents(srcDataLoss, kvp.Value);
                RemoveMissingScriptComponents(dstDataLoss, dstObj);
            }
        }

        static void RemoveMissingScriptComponents(
            Dictionary<UnityEngine.Object, DataLossKind> dataLoss,
            UnityEngine.Object obj)
        {
            if (DataLossDetection.LookupOrNone(dataLoss, obj)
                    != DataLossKind.MissingScriptComponents)
                return;

            dataLoss.Remove(obj);
        }
    }
}
