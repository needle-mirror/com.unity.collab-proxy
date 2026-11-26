using System;

using UnityEditor;
using UnityEngine;

using Codice.Client.Common.FsNodeReaders;
using Codice.Client.Common.Threading;
using Codice.CM.Common;
using Codice.Utils;
using PlasticGui;
using Unity.PlasticSCM.Editor.UI;

namespace Unity.PlasticSCM.Editor.Settings
{
    class PendingChangesOptionsFoldout
    {
        internal void OnActivate(WorkspaceInfo wkInfo)
        {
            CheckFsWatcher(wkInfo);

            mSavedSettings = PendingChangesSettings.Load();
            mSettings = mSavedSettings;
        }

        internal void OnGUI()
        {
            DrawSplitter.ForWidth(UnityConstants.SETTINGS_GUI_WIDTH);

            DrawSettingsSection(
                DoPendingChangesSettings);
        }

        void DoPendingChangesSettings()
        {
            EditorGUI.BeginChangeCheck();

            bool automaticAdd = EditorGUILayout.Toggle(
                Styles.AutomaticAdd, mSettings.AutomaticAdd);
            bool autoRefresh = EditorGUILayout.Toggle(
                Styles.AutoRefresh, mSettings.AutoRefresh);

            EditorGUILayout.Space(10);
            GUILayout.Label(
                PlasticLocalization.Name.PendingChangesWhatToFindTab.GetString(),
                UnityStyles.ProjectSettings.SectionTitle);

            bool showCheckouts = EditorGUILayout.Toggle(
                Styles.ShowCheckouts, mSettings.ShowCheckouts);
            bool showChangedFiles = EditorGUILayout.Toggle(
                Styles.ShowChangedFiles, mSettings.ShowChangedFiles);

            bool checkFileContent = mSettings.CheckFileContent;
            DrawTabbedContent(() =>
            {
                checkFileContent = EditorGUILayout.Toggle(
                    Styles.CheckFileContent, checkFileContent);
            });

            DoFsWatcherMessage(mFSWatcherEnabled);

            EditorGUILayout.Space(10);
            GUILayout.Label(
                PlasticLocalization.GetString(
                        PlasticLocalization.Name.PendingChangesWhatToShowTab),
                UnityStyles.ProjectSettings.SectionTitle);

            bool useChangeLists = EditorGUILayout.Toggle(
                Styles.UseChangeLists, mSettings.UseChangeLists);
            bool showPrivateFiles = EditorGUILayout.Toggle(
                Styles.ShowPrivateFields, mSettings.ShowPrivateFiles);
            bool showIgnoredFiles = EditorGUILayout.Toggle(
                Styles.ShowIgnoredFields, mSettings.ShowIgnoredFiles);
            bool showHiddenFiles = EditorGUILayout.Toggle(
                Styles.ShowHiddenFields, mSettings.ShowHiddenFiles);
            bool showDeletedFiles = EditorGUILayout.Toggle(
                Styles.ShowDeletedFilesDirs, mSettings.ShowDeletedFiles);

            EditorGUILayout.Space(10);
            GUILayout.Label(
                PlasticLocalization.GetString(
                        PlasticLocalization.Name.PendingChangesMoveDetectionTab),
                UnityStyles.ProjectSettings.SectionTitle);

            bool showMovedFiles = EditorGUILayout.Toggle(
                Styles.ShowMovedFiles, mSettings.ShowMovedFiles);

            bool matchBinarySameExtension = mSettings.MatchBinarySameExtension;
            bool matchTextSameExtension = mSettings.MatchTextSameExtension;
            int similarityPercent = mSettings.SimilarityPercent;
            DrawTabbedContent(() =>
            {
                matchBinarySameExtension = EditorGUILayout.Toggle(
                    Styles.MatchBinarySameExtension, matchBinarySameExtension);
                matchTextSameExtension = EditorGUILayout.Toggle(
                    Styles.MatchTextSameExtension, matchTextSameExtension);
                similarityPercent = EditorGUILayout.IntSlider(
                    Styles.SimilarityPercent, similarityPercent, 0, 100);
            });

            if (EditorGUI.EndChangeCheck())
            {
                mSettings = new PendingChangesSettingsData(
                    automaticAdd,
                    autoRefresh,
                    showCheckouts,
                    showChangedFiles,
                    checkFileContent,
                    useChangeLists,
                    showPrivateFiles,
                    showIgnoredFiles,
                    showHiddenFiles,
                    showDeletedFiles,
                    showMovedFiles,
                    matchBinarySameExtension,
                    matchTextSameExtension,
                    similarityPercent);
                mHasPendingSave = true;
            }

            if (!mHasPendingSave || GUIUtility.hotControl != 0)
                return;

            mHasPendingSave = false;

            PendingChangesSettings.Save(mSettings, mSavedSettings, GetPendingChangesView());
            mSavedSettings = mSettings;
        }

        void CheckFsWatcher(WorkspaceInfo wkInfo)
        {
            bool isFileSystemWatcherEnabled = false;

            IThreadWaiter waiter = ThreadWaiter.GetWaiter(10);
                waiter.Execute(
                    /*threadOperationDelegate*/
                    delegate
                    {
                        isFileSystemWatcherEnabled =
                            IsFileSystemWatcherEnabled(wkInfo);
                    },
                    /*afterOperationDelegate*/
                    delegate
                    {
                        if (waiter.Exception != null)
                            return;

                        mFSWatcherEnabled = isFileSystemWatcherEnabled;
                    });
        }

        static void DoFsWatcherMessage(bool isEnabled)
        {
            bool isWindowsOrMac = PlatformIdentifier.IsWindows() || PlatformIdentifier.IsMac();

            GUIContent message = new GUIContent(
                PendingChangesSettings.GetFsWatcherMessage(isEnabled, isWindowsOrMac),
                isEnabled ?
                    Images.GetInfoIcon() :
                    Images.GetWarnIcon());

            GUILayout.Label(message, UnityStyles.ProjectSettings.Title, GUILayout.Height(26));
            GUILayout.Space(-4);

            string formattedExplanation =
                PendingChangesSettings.GetFsWatcherExplanation(isEnabled, isWindowsOrMac);

            ExternalLink externalLink = new ExternalLink
            {
                Label = PlasticLocalization.Name.UnityVersionControlSupport.GetString(),
                Url = SUPPORT_URL
            };

            // Since links are rendered as buttons we skip possible state changes
            // produced by clicking the link
            bool guiChanged = GUI.changed;

            DrawTextBlockWithLink.ForExternalLink(
                externalLink, formattedExplanation, UnityStyles.ProjectSettings.Paragraph);

            GUI.changed = guiChanged;
        }

        static void DrawSettingsSection(Action drawSettings)
        {
            float originalLabelWidth = EditorGUIUtility.labelWidth;

            try
            {
                EditorGUIUtility.labelWidth = UnityConstants.SETTINGS_GUI_WIDTH;

                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Space(10);

                    using (new EditorGUILayout.VerticalScope())
                    {
                        GUILayout.Space(10);

                        drawSettings();

                        GUILayout.Space(10);
                    }

                    GUILayout.Space(10);
                }
            }
            finally
            {
                EditorGUIUtility.labelWidth = originalLabelWidth;
            }
        }

        static void DrawTabbedContent(Action drawContent)
        {
            float originalLabelWidth = EditorGUIUtility.labelWidth;

            try
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.Space(15);
                    EditorGUIUtility.labelWidth -= 15;
                    using (new EditorGUILayout.VerticalScope())
                    {
                        GUILayout.Space(0);
                        drawContent();
                    }

                    GUILayout.FlexibleSpace();
                }
            }
            finally
            {
                EditorGUIUtility.labelWidth = originalLabelWidth;
            }
        }

        static PendingChangesSettings.IAutoRefreshView GetPendingChangesView()
        {
            UVCSWindow window = GetWindowIfOpened.UVCS();

            if (window == null)
                return null;

            return window.GetPendingChangesView();
        }

        static bool IsFileSystemWatcherEnabled(
            WorkspaceInfo wkInfo)
        {
            return WorkspaceWatcherFsNodeReadersCache.Get().
                IsWatcherEnabled(wkInfo);
        }

        class Styles
        {
            internal static GUIContent AutomaticAdd =
                new GUIContent(PlasticLocalization.GetString(
                        PlasticLocalization.Name.ProjectSettingsAutomaticAdd),
                    PlasticLocalization.GetString(
                        PlasticLocalization.Name.ProjectSettingsAutomaticAddExplanation));
            internal static GUIContent ShowCheckouts =
                new GUIContent(PlasticLocalization.GetString(
                        PlasticLocalization.Name.PendingChangesShowCheckouts),
                    PlasticLocalization.GetString(
                        PlasticLocalization.Name.PendingChangesShowCheckoutsExplanation));
            internal static GUIContent AutoRefresh =
                new GUIContent(PlasticLocalization.GetString(
                        PlasticLocalization.Name.PendingChangesAutoRefresh),
                    PlasticLocalization.GetString(
                        PlasticLocalization.Name.PendingChangesAutoRefreshExplanation));
            internal static GUIContent ShowChangedFiles =
                new GUIContent(PlasticLocalization.GetString(
                        PlasticLocalization.Name.PendingChangesFindChanged),
                    PlasticLocalization.GetString(
                        PlasticLocalization.Name.PendingChangesFindChangedExplanation));
            internal static GUIContent CheckFileContent =
                new GUIContent(PlasticLocalization.GetString(
                        PlasticLocalization.Name.PendingChangesCheckFileContent),
                    PlasticLocalization.GetString(
                        PlasticLocalization.Name.PendingChangesCheckFileContentExplanation));
            internal static GUIContent UseChangeLists =
                new GUIContent(PlasticLocalization.GetString(
                        PlasticLocalization.Name.PendingChangesGroupInChangeLists),
                    PlasticLocalization.GetString(
                        PlasticLocalization.Name.PendingChangesGroupInChangeListsExplanation));
            internal static GUIContent ShowPrivateFields =
                new GUIContent(PlasticLocalization.GetString(
                        PlasticLocalization.Name.PendingChangesShowPrivateFiles),
                    PlasticLocalization.GetString(
                        PlasticLocalization.Name.PendingChangesShowPrivateFilesExplanation));
            internal static GUIContent ShowIgnoredFields =
                new GUIContent(PlasticLocalization.GetString(
                        PlasticLocalization.Name.PendingChangesShowIgnoredFiles),
                    PlasticLocalization.GetString(
                        PlasticLocalization.Name.PendingChangesShowIgnoredFilesExplanation));
            internal static GUIContent ShowHiddenFields =
                new GUIContent(PlasticLocalization.GetString(
                        PlasticLocalization.Name.PendingChangesShowHiddenFiles),
                    PlasticLocalization.GetString(
                        PlasticLocalization.Name.PendingChangesShowHiddenFilesExplanation));
            internal static GUIContent ShowDeletedFilesDirs =
                new GUIContent(PlasticLocalization.GetString(
                        PlasticLocalization.Name.PendingChangesShowDeletedFiles),
                    PlasticLocalization.GetString(
                        PlasticLocalization.Name.PendingChangesShowDeletedFilesExplanation));
            internal static GUIContent ShowMovedFiles =
                new GUIContent(PlasticLocalization.GetString(
                        PlasticLocalization.Name.PendingChangesFindMovedFiles),
                    PlasticLocalization.GetString(
                        PlasticLocalization.Name.PendingChangesFindMovedFilesExplanation));
            internal static GUIContent MatchBinarySameExtension =
                new GUIContent(PlasticLocalization.GetString(
                        PlasticLocalization.Name.PendingChangesMatchBinarySameExtension),
                    PlasticLocalization.GetString(
                        PlasticLocalization.Name.PendingChangesMatchBinarySameExtensionExplanation));
            internal static GUIContent MatchTextSameExtension =
                new GUIContent(PlasticLocalization.GetString(
                        PlasticLocalization.Name.PendingChangesMatchTextSameExtension),
                    PlasticLocalization.GetString(
                        PlasticLocalization.Name.PendingChangesMatchTextSameExtensionExplanation));
            internal static GUIContent SimilarityPercent =
                new GUIContent(PlasticLocalization.GetString(
                        PlasticLocalization.Name.PendingChangesSimilarityPercentage),
                    PlasticLocalization.GetString(
                        PlasticLocalization.Name.PendingChangesSimilarityPercentageExplanation));
        }

        PendingChangesSettingsData mSettings;
        PendingChangesSettingsData mSavedSettings;

        bool mFSWatcherEnabled;

        // We need this one to be a member field so it survives while the sliders are being dragged
        bool mHasPendingSave;

        const string SUPPORT_URL = "https://support.unity.com/hc/en-us/requests/new?ticket_form_id=360001051792";
    }
}
