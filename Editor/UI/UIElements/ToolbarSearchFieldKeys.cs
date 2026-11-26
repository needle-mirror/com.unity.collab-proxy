using System;

using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Unity.PlasticSCM.Editor.UI.UIElements
{
    internal static class ToolbarSearchFieldKeys
    {
        internal static void OnSearchFieldKeyDown(
            KeyDownEvent evt,
            ToolbarSearchField searchField,
            Action downOrUpArrowKeyPressedAction)
        {
            if (KeyboardEvents.IsEscapePressed(evt) && !string.IsNullOrEmpty(searchField.value))
            {
                evt.StopPropagation();

                searchField.value = string.Empty;
                return;
            }

            if (evt.keyCode != KeyCode.UpArrow && evt.keyCode != KeyCode.DownArrow)
                return;

            evt.StopPropagation();

            downOrUpArrowKeyPressedAction();
        }

        internal static void OnContentKeyDown(KeyDownEvent evt, ToolbarSearchField searchField)
        {
            if (!KeyboardEvents.IsFindShortcutPressed(evt))
                return;

            evt.StopPropagation();

            searchField.Q<TextField>().Focus();
        }
    }
}
