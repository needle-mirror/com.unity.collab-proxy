using System;

using UnityEditor;
using UnityEngine;

using Codice.Client.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow.PendingChanges;
using Unity.PlasticSCM.Editor.UI;

namespace Unity.PlasticSCM.Editor.Settings
{
    class ShelveAndSwitchOptionsFoldout
    {
        internal ShelveAndSwitchSettingsData SettingsForTesting { get { return mSettings; } }

        internal void OnActivate()
        {
            mSettings = ShelveAndSwitchSettings.Load();
        }

        internal void OnGUI()
        {
            if (Event.current.type == EventType.Layout)
                OnActivate();

            DrawSplitter.ForWidth(UnityConstants.SETTINGS_GUI_WIDTH);

            DrawSettingsSection(DoDiffAndMergePreferences);
        }

        void DoDiffAndMergePreferences()
        {
            EditorGUI.BeginChangeCheck();

            UndoShelveBehavior undoBehavior = DoUndoAfterShelveBehaviorSettings(
                mSettings.UndoBehavior);

            UserAction switchAction = DoSwitchActionSettings(
                mSettings.SwitchAction);

            if (!EditorGUI.EndChangeCheck())
                return;

            mSettings = new ShelveAndSwitchSettingsData(undoBehavior, switchAction);
            ShelveAndSwitchSettings.Save(mSettings);
        }

        static UndoShelveBehavior DoUndoAfterShelveBehaviorSettings(
            UndoShelveBehavior undoBehavior)
        {
            GUILayout.Label(
                PlasticLocalization.Name.UndoChangesAfterShelveDefaultBehavior.GetString(),
                UnityStyles.ProjectSettings.SectionTitle);
            EditorGUILayout.Space(2);

            undoBehavior = DrawSettingsRadioButton.For(
                Styles.UndoChangesAfterShelve, UndoShelveBehavior.UndoChanges, undoBehavior);
            undoBehavior = DrawSettingsRadioButton.For(
                Styles.KeepChangesAfterShelve, UndoShelveBehavior.KeepChanges, undoBehavior);
            undoBehavior = DrawSettingsRadioButton.For(
                Styles.AskAlwaysAfterShelve, UndoShelveBehavior.Ask, undoBehavior);

            return undoBehavior;
        }

        static UserAction DoSwitchActionSettings(UserAction switchAction)
        {
            EditorGUILayout.Space(10);
            GUILayout.Label(
                PlasticLocalization.Name.SwitchActionOptionsTitle.GetString(),
                UnityStyles.ProjectSettings.SectionTitle);
            EditorGUILayout.Space(2);

            switchAction = DrawSettingsRadioButton.For(
                Styles.SwitchActionShelve, UserAction.Shelve, switchAction);
            switchAction = DrawSettingsRadioButton.For(
                Styles.SwitchActionAllow, UserAction.None, switchAction);
            switchAction = DrawSettingsRadioButton.For(
                Styles.SwitchActionWarn, UserAction.Warn, switchAction);
            switchAction = DrawSettingsRadioButton.For(
                Styles.SwitchActionFail, UserAction.Fail, switchAction);

            return switchAction;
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

        class Styles
        {
            internal static GUIContent UndoChangesAfterShelve =
                new GUIContent(
                    PlasticLocalization.Name.UndoChangesAfterShelve.GetString(),
                    PlasticLocalization.Name.UndoChangesAfterShelveExplanation.GetString());

            internal static GUIContent KeepChangesAfterShelve =
                new GUIContent(
                    PlasticLocalization.Name.KeepChangesAfterShelve.GetString(),
                    PlasticLocalization.Name.KeepChangesAfterShelveExplanation.GetString());

            internal static GUIContent AskAlwaysAfterShelve =
                new GUIContent(
                    PlasticLocalization.Name.AskAlwaysAfterShelve.GetString(),
                    PlasticLocalization.Name.AskAlwaysAfterShelveExplanation.GetString());

            internal static GUIContent SwitchActionShelve =
                new GUIContent(
                    PlasticLocalization.Name.SwitchActionShelveOption.GetString(),
                    PlasticLocalization.Name.SwitchActionShelveExplanation.GetString());

            internal static GUIContent SwitchActionAllow =
                new GUIContent(
                    PlasticLocalization.Name.SwitchActionAllowOption.GetString(),
                    PlasticLocalization.Name.SwitchActionAllowExplanation.GetString());

            internal static GUIContent SwitchActionWarn =
                new GUIContent(
                    PlasticLocalization.Name.SwitchActionWarnOption.GetString(),
                    PlasticLocalization.Name.SwitchActionWarnExplanation.GetString());

            internal static GUIContent SwitchActionFail =
                new GUIContent(
                    PlasticLocalization.Name.SwitchActionFailOption.GetString(),
                    PlasticLocalization.Name.SwitchActionFailExplanation.GetString());
        }

        ShelveAndSwitchSettingsData mSettings;
    }
}
