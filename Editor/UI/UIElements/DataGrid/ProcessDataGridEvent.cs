using System;

using UnityEngine;
using UnityEngine.UIElements;

namespace Unity.PlasticSCM.Editor.UI.UIElements.DataGrid
{
    internal static class ProcessDataGridEvent
    {
        internal interface IPlasticContextMenu
        {
            void Populate(DropdownMenu menu);
        }

        internal static void ContextRequested(
            VisualElement dataGrid,
            ContextClickEvent evt)
        {
            if (PlasticTableHeader.IsClickedOnHeader(evt))
                return;

            dataGrid.panel?.contextualMenuManager?.DisplayMenu(evt, dataGrid);

            evt.StopPropagation();
        }

        internal static void PopulateContextMenu(
            IPlasticContextMenu menu,
            ContextualMenuPopulateEvent evt)
        {
            if (PlasticTableHeader.IsClickedOnHeader(evt))
                return;

            menu.Populate(evt.menu);
        }

        internal static void KeyDown(
            Func<Event, bool> processKeyAction,
            KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.None)
                return;

            if (!processKeyAction(evt.ToIMGUIEvent()))
                return;

            evt.StopPropagation();
        }
    }
}
