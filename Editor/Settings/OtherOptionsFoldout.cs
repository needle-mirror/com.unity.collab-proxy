using System;

using UnityEditor;
using UnityEngine;

using PlasticGui;
using Unity.PlasticSCM.Editor.UI;

namespace Unity.PlasticSCM.Editor.Settings
{
    class OtherOptionsFoldout
    {
        internal void OnActivate()
        {
            mNewCodeReviewBehavior = OtherSettings.Load();
        }

        internal void OnGUI()
        {
            DrawSplitter.ForWidth(UnityConstants.SETTINGS_GUI_WIDTH);

            DrawSettingsSection(DoNewCodeReviewBehaviorSettings);
        }

        void DoNewCodeReviewBehaviorSettings()
        {
            EditorGUI.BeginChangeCheck();

            GUILayout.Label(
                PlasticLocalization.Name.NewCodeReviewDefaultBehavior.GetString(),
                UnityStyles.ProjectSettings.SectionTitle);

            EditorGUILayout.Space(2);

            mNewCodeReviewBehavior = DrawSettingsRadioButton.For(
                Styles.NewCodeReviewCreateAndOpenInDesktop,
                NewCodeReviewBehavior.CreateAndOpenInDesktop,
                mNewCodeReviewBehavior);
            mNewCodeReviewBehavior = DrawSettingsRadioButton.For(
                Styles.NewCodeReviewRequestReviewInUnityCloud,
                NewCodeReviewBehavior.RequestFromUnityCloud,
                mNewCodeReviewBehavior);
            mNewCodeReviewBehavior = DrawSettingsRadioButton.For(
                Styles.NewCodeReviewAskAlways,
                NewCodeReviewBehavior.Ask,
                mNewCodeReviewBehavior);

            if (EditorGUI.EndChangeCheck())
                OtherSettings.Save(mNewCodeReviewBehavior);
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
            internal static GUIContent NewCodeReviewAskAlways =
                new GUIContent(
                    PlasticLocalization.Name.NewCodeReviewAskAlways.GetString(),
                    PlasticLocalization.Name.NewCodeReviewAskAlwaysExplanation.GetString());

            internal static GUIContent NewCodeReviewCreateAndOpenInDesktop =
                new GUIContent(
                    PlasticLocalization.Name.OpenInDesktopApp.GetString(),
                    PlasticLocalization.Name.CreateAndOpenCodeReviewInDesktopExplanation.GetString());

            internal static GUIContent NewCodeReviewRequestReviewInUnityCloud =
                new GUIContent(
                    PlasticLocalization.Name.OpenInUnityCloud.GetString(),
                    PlasticLocalization.Name.RequestCodeReviewFromUnityCloudExplanation.GetString());
        }

        NewCodeReviewBehavior mNewCodeReviewBehavior;
    }
}
