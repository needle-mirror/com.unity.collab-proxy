using Codice.CM.Client.Differences;
using Codice.CM.Client.Differences.Merge;

namespace Unity.PlasticSCM.Editor.Settings
{
    internal class DiffAndMergeSettingsData
    {
        internal ComparisonMethodTypes ComparisonMethod { get { return mComparisonMethod; } }
        internal string DefaultEncoding { get { return mDefaultEncoding; } }
        internal string ResultEncoding { get { return mResultEncoding; } }
        internal MergeResolutionType ConflictResolution { get { return mConflictResolution; } }
        internal bool CloseMergeView { get { return mCloseMergeView; } }
        internal bool MergeWithPendingChanges { get { return mMergeWithPendingChanges; } }

        internal DiffAndMergeSettingsData(
            ComparisonMethodTypes comparisonMethod,
            string defaultEncoding,
            string resultEncoding,
            MergeResolutionType conflictResolution,
            bool closeMergeView,
            bool mergeWithPendingChanges)
        {
            mComparisonMethod = comparisonMethod;
            mDefaultEncoding = defaultEncoding;
            mResultEncoding = resultEncoding;
            mConflictResolution = conflictResolution;
            mCloseMergeView = closeMergeView;
            mMergeWithPendingChanges = mergeWithPendingChanges;
        }

        readonly ComparisonMethodTypes mComparisonMethod;
        readonly string mDefaultEncoding;
        readonly string mResultEncoding;
        readonly MergeResolutionType mConflictResolution;
        readonly bool mCloseMergeView;
        readonly bool mMergeWithPendingChanges;
    }
}
