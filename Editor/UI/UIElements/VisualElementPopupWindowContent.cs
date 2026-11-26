using System;

using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Unity.PlasticSCM.Editor.UI.UIElements
{
    internal class VisualElementPopupWindowContent : PopupWindowContent
    {
        internal VisualElementPopupWindowContent(
            VisualElement content,
            Func<Vector2> fetchWindowSize,
            Action openedAction)
        {
            mContent = content;
            mFetchWindowSize = fetchWindowSize;
            mOpenedAction = openedAction;
        }

        internal void Repaint()
        {
            if (editorWindow == null)
                return;

            editorWindow.Repaint();
        }

        public override Vector2 GetWindowSize()
        {
            return mFetchWindowSize();
        }

        public override void OnOpen()
        {
            editorWindow.rootVisualElement.Add(mContent);
            mOpenedAction();
        }

        public override void OnClose()
        {
            mContent.RemoveFromHierarchy();
        }

        public override void OnGUI(Rect rect)
        {
            if (Event.current.type != EventType.KeyDown)
                return;

            if (Event.current.keyCode != KeyCode.Escape)
                return;

            editorWindow.Close();
            Event.current.Use();
        }

        readonly VisualElement mContent;
        readonly Func<Vector2> mFetchWindowSize;
        readonly Action mOpenedAction;
    }
}
