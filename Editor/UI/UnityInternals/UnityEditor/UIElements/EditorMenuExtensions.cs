using UnityEngine;
using UnityEngine.UIElements;

namespace Unity.PlasticSCM.Editor.UnityInternals.UnityEditor.UIElements
{
    internal static class EditorMenuExtensions
    {
        internal static void DoDisplayEditorMenu(
            this DropdownMenu menu, Rect rect, VisualElement target)
        {
            DoDisplayEditorMenuInternal(menu, rect, target);
        }

        internal delegate void DoDisplayEditorMenuDelegate(
            DropdownMenu menu, Rect rect, VisualElement target);

        internal static DoDisplayEditorMenuDelegate DoDisplayEditorMenuInternal { get; set; }
    }
}
