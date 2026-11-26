using System;

using Codice.Client.Commands;
using PlasticGui;
using PlasticGui.WorkspaceWindow.PendingChanges;
using Unity.PlasticSCM.Editor.AssetUtils.Processor;

namespace Unity.PlasticSCM.Editor.Settings
{
    internal static class PendingChangesSettings
    {
        internal static PendingChangesSettingsData Load()
        {
            PendingChangesOptions options = new PendingChangesOptions();
            options.LoadPendingChangesOptions();

            WorkspaceStatusOptions statusOptions = options.WorkspaceStatusOptions;

            return new PendingChangesSettingsData(
                UVCSAssetPostprocessor.IsAutomaticAddEnabled,
                options.AutoRefresh,
                IsEnabled(WorkspaceStatusOptions.FindCheckouts, statusOptions),
                IsEnabled(WorkspaceStatusOptions.FindChanged, statusOptions),
                options.CheckFileContentForChanged,
                options.UseChangeLists,
                IsEnabled(WorkspaceStatusOptions.FindPrivates, statusOptions),
                IsEnabled(WorkspaceStatusOptions.ShowIgnored, statusOptions),
                IsEnabled(WorkspaceStatusOptions.ShowHiddenChanges, statusOptions),
                IsEnabled(WorkspaceStatusOptions.FindLocallyDeleted, statusOptions),
                IsEnabled(WorkspaceStatusOptions.CalculateLocalMoves, statusOptions),
                options.MovedMatchingOptions.bBinMatchingOnlySameExtension,
                options.MovedMatchingOptions.bTxtMatchingOnlySameExtension,
                ToSimilarityPercent(options.MovedMatchingOptions.AllowedChangesPerUnit));
        }

        internal static void Save(
            PendingChangesSettingsData settings,
            PendingChangesSettingsData savedSettings,
            IAutoRefreshView pendingChangesView)
        {
            UVCSAssetPostprocessor.SetAutomaticAddPreference(settings.AutomaticAdd);

            PendingChangesOptions options = ToPendingChangesOptions(settings);

            if (ToPendingChangesOptions(savedSettings).AreSameOptions(options))
                return;

            options.SavePreferences();

            if (pendingChangesView == null)
                return;

            pendingChangesView.ForceRefresh();
        }

        internal static string GetFsWatcherMessage(bool isEnabled, bool isWindowsOrMac)
        {
            if (isWindowsOrMac)
            {
                return isEnabled ?
                    PlasticLocalization.Name.PendingChangesFilesystemWatcherEnabled.GetString() :
                    PlasticLocalization.Name.PendingChangesFilesystemWatcherDisabled.GetString();
            }

            return isEnabled ?
                PlasticLocalization.Name.PendingChangesINotifyEnabled.GetString() :
                PlasticLocalization.Name.PendingChangesINotifyDisabled.GetString();
        }

        internal static string GetFsWatcherExplanation(bool isEnabled, bool isWindowsOrMac)
        {
            if (isWindowsOrMac)
            {
                return isEnabled ?
                    PlasticLocalization.Name.
                        PendingChangesFilesystemWatcherEnabledExplanationUnityVCS.GetString() :
                    PlasticLocalization.Name.
                        PendingChangesFilesystemWatcherDisabledExplanationUnityVCS.GetString()
                        .Replace(HELP_URL_PLACEHOLDER, string.Empty);
            }

            return isEnabled ?
                PlasticLocalization.Name.PendingChangesINotifyEnabledExplanation.GetString() :
                PlasticLocalization.Name.PendingChangesINotifyDisabledExplanation.GetString();
        }

        static PendingChangesOptions ToPendingChangesOptions(PendingChangesSettingsData settings)
        {
            WorkspaceStatusOptions statusOptions = WorkspaceStatusOptions.None;

            if (settings.ShowCheckouts)
            {
                statusOptions |= WorkspaceStatusOptions.FindCheckouts;
                statusOptions |= WorkspaceStatusOptions.FindReplaced;
                statusOptions |= WorkspaceStatusOptions.FindCopied;
            }

            if (settings.ShowChangedFiles)
                statusOptions |= WorkspaceStatusOptions.FindChanged;
            if (settings.ShowPrivateFiles)
                statusOptions |= WorkspaceStatusOptions.FindPrivates;
            if (settings.ShowIgnoredFiles)
                statusOptions |= WorkspaceStatusOptions.ShowIgnored;
            if (settings.ShowHiddenFiles)
                statusOptions |= WorkspaceStatusOptions.ShowHiddenChanges;
            if (settings.ShowDeletedFiles)
                statusOptions |= WorkspaceStatusOptions.FindLocallyDeleted;
            if (settings.ShowMovedFiles)
                statusOptions |= WorkspaceStatusOptions.CalculateLocalMoves;

            MovedMatchingOptions matchingOptions = new MovedMatchingOptions();
            matchingOptions.AllowedChangesPerUnit =
                ToAllowedChangesPerUnit(settings.SimilarityPercent);
            matchingOptions.bBinMatchingOnlySameExtension = settings.MatchBinarySameExtension;
            matchingOptions.bTxtMatchingOnlySameExtension = settings.MatchTextSameExtension;

            return new PendingChangesOptions(
                statusOptions,
                matchingOptions,
                settings.UseChangeLists,
                groupInCategories: true,
                viewAsATree: false,
                bAutoRefresh: settings.AutoRefresh,
                bAlwaysSelectPrivateFiles: false,
                bCheckFileContentForChanged: settings.CheckFileContent);
        }

        static int ToSimilarityPercent(double allowedChangesPerUnit)
        {
            if (double.IsNaN(allowedChangesPerUnit))
                return DEFAULT_SIMILARITY_PERCENT;

            double similarityPercent = Math.Round((1 - allowedChangesPerUnit) * 100);

            return (int)Math.Max(0, Math.Min(100, similarityPercent));
        }

        static double ToAllowedChangesPerUnit(int similarityPercent)
        {
            return (100 - similarityPercent) / 100d;
        }

        static bool IsEnabled(WorkspaceStatusOptions option, WorkspaceStatusOptions options)
        {
            return (options & option) == option;
        }

        internal interface IAutoRefreshView
        {
            void ForceRefresh();
        }

        const string HELP_URL_PLACEHOLDER = "[[HELP_URL|{0}]]";
        const int DEFAULT_SIMILARITY_PERCENT = 90;
    }
}
