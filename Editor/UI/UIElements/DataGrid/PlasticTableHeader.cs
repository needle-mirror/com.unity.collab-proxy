using UnityEngine.UIElements;

namespace Unity.PlasticSCM.Editor.UI.UIElements.DataGrid
{
    internal static class PlasticTableHeader
    {
        internal static void LoadStyle(VisualElement dataGrid)
        {
#if !UNITY_7000_0_OR_NEWER
            dataGrid.LoadStyle(nameof(PlasticTableHeader));
#endif
        }

        internal static bool IsClickedOnHeader(EventBase evt)
        {
            VisualElement element = evt.target as VisualElement;

            while (element != null)
            {
                if (element.ClassListContains(
                        MultiColumnController.headerContainerUssClassName))
                    return true;

                element = element.parent;
            }

            return false;
        }
    }
}
