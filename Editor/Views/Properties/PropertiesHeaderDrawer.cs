using UnityEditor;
using UnityEngine;

using Unity.PlasticSCM.Editor.UI;

namespace Unity.PlasticSCM.Editor.Views.Properties
{
    internal static class PropertiesHeaderDrawer
    {
        internal static void DrawTitleWithRepositoryName(
            string title,
            string repositoryName,
            float availableWidth)
        {
            GUIStyle titleStyle = UnityStyles.PropertiesPanel.Title;
            GUIStyle repoStyle = UnityStyles.PropertiesPanel.Description;

            Vector2 titleSize = titleStyle.CalcSize(new GUIContent(title));
            float titleWidth = Mathf.Min(titleSize.x, availableWidth);

            if (string.IsNullOrEmpty(repositoryName))
            {
                DrawSelectableLabel(title, titleStyle, availableWidth);
                return;
            }

            Vector2 repoSize = repoStyle.CalcSize(
                new GUIContent(repositoryName));

            float lineHeight = Mathf.Max(titleSize.y, repoSize.y);

            Rect lineRect = GUILayoutUtility.GetRect(
                availableWidth, lineHeight, titleStyle);

            Rect titleArea = new Rect(
                lineRect.x, lineRect.y,
                titleWidth, lineHeight);

            float verticalOffset = lineHeight - repoSize.y;

            Rect repoArea = new Rect(
                lineRect.x + titleWidth + 4,
                lineRect.y + verticalOffset,
                repoSize.x,
                repoSize.y);

            EditorGUI.SelectableLabel(titleArea, title, titleStyle);
            EditorGUI.SelectableLabel(repoArea, repositoryName, repoStyle);
        }

        internal static void DrawImage(Texture image)
        {
            if (image == null)
                return;

            Rect imageRect = GUILayoutUtility.GetRect(
                IMAGE_SIZE, IMAGE_SIZE,
                GUILayout.ExpandWidth(false), GUILayout.ExpandHeight(false));

            imageRect.y += 3;

            GUI.DrawTexture(imageRect, image, ScaleMode.ScaleToFit);
        }

        internal static void DrawSelectableLabel(string text, GUIStyle style, float availableWidth)
        {
            Vector2 objectNameContentSize = style.CalcSize(new GUIContent(text));
            float objectNameClampedWidth = Mathf.Min(objectNameContentSize.x, availableWidth);
            Rect objectNameRect = GUILayoutUtility.GetRect(
                objectNameClampedWidth,
                objectNameContentSize.y,
                style);
            EditorGUI.SelectableLabel(objectNameRect, text, style);
        }

        const int IMAGE_SIZE = 32;
    }
}
