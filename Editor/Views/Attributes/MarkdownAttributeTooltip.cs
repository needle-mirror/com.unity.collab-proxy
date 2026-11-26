using UnityEditor;
using UnityEngine;

using Unity.PlasticSCM.Editor.UI.Markdown;
using Unity.PlasticSCM.Editor.UI.Markdown.Parser;

namespace Unity.PlasticSCM.Editor.Views.Attributes
{
    internal class MarkdownAttributeTooltip
    {
        internal MarkdownAttributeTooltip(string value)
        {
            mValue = value;
        }

        internal void UpdateValue(string value)
        {
            mValue = value;

            if (mWindow == null)
                return;

            mWindow.ShowBlocks(ParseMarkdown.Blocks(value));
        }

        internal void OnChipGUI(Rect chipRect)
        {
            Event e = Event.current;

            if (e.type != EventType.Repaint && e.type != EventType.MouseMove)
                return;

            bool bIsPointerInChip = chipRect.Contains(e.mousePosition);

            if (bIsPointerInChip == mbIsPointerInChip)
                return;

            mbIsPointerInChip = bIsPointerInChip;

            if (!bIsPointerInChip)
                return;

            mHostWindow = EditorWindow.mouseOverWindow;
            mChipScreenRect = GUIUtility.GUIToScreenRect(chipRect);
            mShowTime = EditorApplication.timeSinceStartup + SHOW_DELAY_SECONDS;

            StartUpdates();
        }

        internal void Dispose()
        {
            mbIsPointerInChip = false;

            StopUpdates();
            CloseWindow();
        }

        void OnEditorUpdate()
        {
            double now = EditorApplication.timeSinceStartup;

            if (mHostWindow == null || EditorWindow.mouseOverWindow != mHostWindow)
                mbIsPointerInChip = false;

            bool bIsPointerInside = IsPointerInChipOrWindow();

            if (mWindow == null)
            {
                if (!bIsPointerInside)
                {
                    StopUpdates();
                    return;
                }

                if (now < mShowTime)
                    return;

                mWindow = MarkdownAttributeTooltipWindow.Open(
                    mHostWindow.rootVisualElement, mChipScreenRect, mValue);
                mLastTimeInside = now;
                return;
            }

            if (bIsPointerInside)
            {
                mLastTimeInside = now;
                return;
            }

            if (now < mLastTimeInside + CLOSE_DELAY_SECONDS)
                return;

            StopUpdates();
            CloseWindow();
        }

        bool IsPointerInChipOrWindow()
        {
            if (mbIsPointerInChip)
                return true;

            return mWindow != null && EditorWindow.mouseOverWindow == mWindow;
        }

        void StartUpdates()
        {
            StopUpdates();

            EditorApplication.update += OnEditorUpdate;
        }

        void StopUpdates()
        {
            EditorApplication.update -= OnEditorUpdate;
        }

        void CloseWindow()
        {
            if (mWindow == null)
                return;

            mWindow.CloseWindow();
            mWindow = null;
        }

        string mValue;
        bool mbIsPointerInChip;
        double mShowTime;
        double mLastTimeInside;
        Rect mChipScreenRect;
        EditorWindow mHostWindow;
        MarkdownAttributeTooltipWindow mWindow;

        const double SHOW_DELAY_SECONDS = 0.4;
        const double CLOSE_DELAY_SECONDS = 0.15;
    }
}
