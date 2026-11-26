namespace Unity.PlasticSCM.Editor.Settings
{
    internal class PendingChangesSettingsData
    {
        internal bool AutomaticAdd { get { return mAutomaticAdd; } }
        internal bool AutoRefresh { get { return mAutoRefresh; } }
        internal bool ShowCheckouts { get { return mShowCheckouts; } }
        internal bool ShowChangedFiles { get { return mShowChangedFiles; } }
        internal bool CheckFileContent { get { return mCheckFileContent; } }
        internal bool UseChangeLists { get { return mUseChangeLists; } }
        internal bool ShowPrivateFiles { get { return mShowPrivateFiles; } }
        internal bool ShowIgnoredFiles { get { return mShowIgnoredFiles; } }
        internal bool ShowHiddenFiles { get { return mShowHiddenFiles; } }
        internal bool ShowDeletedFiles { get { return mShowDeletedFiles; } }
        internal bool ShowMovedFiles { get { return mShowMovedFiles; } }
        internal bool MatchBinarySameExtension { get { return mMatchBinarySameExtension; } }
        internal bool MatchTextSameExtension { get { return mMatchTextSameExtension; } }
        internal int SimilarityPercent { get { return mSimilarityPercent; } }

        internal PendingChangesSettingsData(
            bool automaticAdd,
            bool autoRefresh,
            bool showCheckouts,
            bool showChangedFiles,
            bool checkFileContent,
            bool useChangeLists,
            bool showPrivateFiles,
            bool showIgnoredFiles,
            bool showHiddenFiles,
            bool showDeletedFiles,
            bool showMovedFiles,
            bool matchBinarySameExtension,
            bool matchTextSameExtension,
            int similarityPercent)
        {
            mAutomaticAdd = automaticAdd;
            mAutoRefresh = autoRefresh;
            mShowCheckouts = showCheckouts;
            mShowChangedFiles = showChangedFiles;
            mCheckFileContent = checkFileContent;
            mUseChangeLists = useChangeLists;
            mShowPrivateFiles = showPrivateFiles;
            mShowIgnoredFiles = showIgnoredFiles;
            mShowHiddenFiles = showHiddenFiles;
            mShowDeletedFiles = showDeletedFiles;
            mShowMovedFiles = showMovedFiles;
            mMatchBinarySameExtension = matchBinarySameExtension;
            mMatchTextSameExtension = matchTextSameExtension;
            mSimilarityPercent = similarityPercent;
        }

        readonly bool mAutomaticAdd;
        readonly bool mAutoRefresh;
        readonly bool mShowCheckouts;
        readonly bool mShowChangedFiles;
        readonly bool mCheckFileContent;
        readonly bool mUseChangeLists;
        readonly bool mShowPrivateFiles;
        readonly bool mShowIgnoredFiles;
        readonly bool mShowHiddenFiles;
        readonly bool mShowDeletedFiles;
        readonly bool mShowMovedFiles;
        readonly bool mMatchBinarySameExtension;
        readonly bool mMatchTextSameExtension;
        readonly int mSimilarityPercent;
    }
}
