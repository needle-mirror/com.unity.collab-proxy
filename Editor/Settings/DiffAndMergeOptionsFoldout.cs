using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using UnityEditor;
using UnityEngine;

using Codice.Client.Common;
using Codice.CM.Client.Differences;
using Codice.CM.Client.Differences.Merge;
using MergetoolGui;
using PlasticGui;
using Unity.PlasticSCM.Editor.UI;

namespace Unity.PlasticSCM.Editor.Settings
{
    class DiffAndMergeOptionsFoldout
    {
        internal void OnActivate()
        {
            mSettings = DiffAndMergeSettings.Load(mEncodingValues);
        }

        internal void OnGUI()
        {
            DrawSplitter.ForWidth(UnityConstants.SETTINGS_GUI_WIDTH);

            DrawSettingsSection(DoDiffAndMergePreferences);
        }

        void DoDiffAndMergePreferences()
        {
            EditorGUI.BeginChangeCheck();

            GUILayout.Label(
                PlasticLocalization.Name.ComparisonMethodAndEncodingTitle.GetString(),
                UnityStyles.ProjectSettings.SectionTitle);

            ComparisonMethodTypes comparisonMethod = (ComparisonMethodTypes)EditorGUILayout.Popup(
                PlasticLocalization.Name.ComparisonMethod.GetString(),
                (int)mSettings.ComparisonMethod,
                mComparisonMethods);

            string defaultEncoding = DoEncodingPopup(
                MergetoolLocalization.Name.DefaultEncoding.GetString(),
                mSettings.DefaultEncoding);

            string resultEncoding = DoEncodingPopup(
                MergetoolLocalization.Name.ResultEncoding.GetString(),
                mSettings.ResultEncoding);

            MergeResolutionType conflictResolution = DoMergeConflictResolutionSettings(
                mSettings.ConflictResolution);

            EditorGUILayout.Space(10);
            GUILayout.Label(
                PlasticLocalization.Name.MergeViewBehaviorTitle.GetString(),
                UnityStyles.ProjectSettings.SectionTitle);

            bool closeMergeView = EditorGUILayout.Toggle(
                Styles.CloseMergeView, mSettings.CloseMergeView);
            bool mergeWithPendingChanges = EditorGUILayout.Toggle(
                Styles.MergeWithChanges, mSettings.MergeWithPendingChanges);

            if (!EditorGUI.EndChangeCheck())
                return;

            mSettings = new DiffAndMergeSettingsData(
                comparisonMethod,
                defaultEncoding,
                resultEncoding,
                conflictResolution,
                closeMergeView,
                mergeWithPendingChanges);
            DiffAndMergeSettings.Save(mSettings);
        }

        static string DoEncodingPopup(string label, string encoding)
        {
            int selectedIndex = EditorGUILayout.Popup(
                label,
                Array.IndexOf(mEncodingValues, encoding),
                mEncodingValuesToDisplay);

            return mEncodingValues[selectedIndex];
        }

        static MergeResolutionType DoMergeConflictResolutionSettings(
            MergeResolutionType conflictResolution)
        {
            EditorGUILayout.Space(10);
            GUILayout.Label(
                PlasticLocalization.Name.ConflictResolutionTitle.GetString(),
                UnityStyles.ProjectSettings.SectionTitle);

            conflictResolution = DrawSettingsRadioButton.For(
                Styles.ManualConflictResolution, MergeResolutionType.OnlyOne, conflictResolution);
            conflictResolution = DrawSettingsRadioButton.For(
                Styles.AutomaticConflictResolution, MergeResolutionType.Forced, conflictResolution);

            return conflictResolution;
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
            internal static GUIContent ManualConflictResolution =
                new GUIContent(
                    PlasticLocalization.Name.ManualConflictResolution.GetString(),
                    PlasticLocalization.Name.ManualConflictResolutionTooltip.GetString());

            internal static GUIContent AutomaticConflictResolution =
                new GUIContent(
                    PlasticLocalization.Name.AutomaticConflictResolution.GetString(),
                    PlasticLocalization.Name.AutomaticConflictResolutionTooltip.GetString());

            internal static GUIContent CloseMergeView =
                new GUIContent(
                    PlasticLocalization.Name.CloseMergeAndOpenPendingChanges.GetString());

            internal static GUIContent MergeWithChanges =
                new GUIContent(
                    PlasticLocalization.Name.MergeWithPendingChanges.GetString(),
                    PlasticLocalization.Name.MergeWithPendingChangesExplanation.GetString());
        }

        static string[] GetEncodingValuesToDisplay()
        {
            List<string> encodingValues = new List<string>();

            encodingValues.AddRange(EncodingManager.GetPredefinedEncodings());

            IEnumerable<Encoding> systemEncodings = EncodingManager.GetSystemEncodings()
                .Select(ei => ei.GetEncoding())
                .OrderBy(e => e.EncodingName);

            foreach (Encoding encoding in systemEncodings)
            {
                encodingValues.Add(
                    UnityMenuItem.EscapedText(
                        string.Format("{0} {1} ({2})",
                            encoding.EncodingName, encoding.WebName, encoding.CodePage.ToString())));
            }

            return encodingValues.ToArray();
        }

        static string[] mComparisonMethods = {
                MergetoolLocalization.GetString(MergetoolLocalization.Name.IgnoreEol),
                MergetoolLocalization.GetString(MergetoolLocalization.Name.IgnoreWhitespace),
                MergetoolLocalization.GetString(MergetoolLocalization.Name.IgnoreEolWhitespace),
                MergetoolLocalization.GetString(MergetoolLocalization.Name.RecognizeAll) };

        static string[] mEncodingValues = EncodingManager.GetEncodingValues();
        static string[] mEncodingValuesToDisplay = GetEncodingValuesToDisplay();

        DiffAndMergeSettingsData mSettings;
    }
}
