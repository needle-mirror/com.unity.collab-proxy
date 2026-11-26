using UnityEngine;
using UnityEngine.UIElements;

namespace Unity.PlasticSCM.Editor.UI.UIElements
{
    internal static class SplitViewRelativeSizes
    {
        internal static float[] Load(string settingName, float[] defaultRelativeSizes)
        {
            float[] result = SplitterSettings.Load(settingName, defaultRelativeSizes);

            if (!IsValidRelativeSize(result[0]) || !IsValidRelativeSize(result[1]))
                return defaultRelativeSizes;

            return result;
        }

        internal static void Apply(
            TwoPaneSplitView splitView,
            float[] relativeSizes,
            int paneIndex,
            float paneMinSize)
        {
            float splitViewSize = GetSize(splitView, splitView.layout);

            if (splitViewSize <= 0)
                return;

            float paneSize = GetPaneSize(
                splitViewSize,
                relativeSizes,
                paneIndex,
                paneMinSize,
                GetMinSize(splitView, splitView[1 - paneIndex]));

            if (splitView.fixedPaneInitialDimension == paneSize)
                splitView.fixedPaneInitialDimension = paneSize + 1;

            splitView.fixedPaneInitialDimension = paneSize;
        }

        internal static float[] FromSplitterDrag(
            TwoPaneSplitView splitView,
            IEventHandler dragTarget,
            int paneIndex,
            float[] currentRelativeSizes)
        {
            VisualElement target = dragTarget as VisualElement;

            if (target == null ||
                IsOrContains(splitView[0], target) ||
                IsOrContains(splitView[1], target))
                return currentRelativeSizes;

            float splitViewSize = GetSize(splitView, splitView.layout);

            if (splitViewSize <= 0)
                return currentRelativeSizes;

            return FromPaneSize(
                GetResolvedSize(splitView, splitView[paneIndex]), splitViewSize, paneIndex);
        }

        static float GetPaneSize(
            float splitViewSize,
            float[] relativeSizes,
            int paneIndex,
            float paneMinSize,
            float otherPaneMinSize)
        {
            float size = splitViewSize * relativeSizes[paneIndex] /
                (relativeSizes[0] + relativeSizes[1]);

            return Mathf.Clamp(
                size,
                paneMinSize,
                Mathf.Max(paneMinSize, splitViewSize - Mathf.Max(paneMinSize, otherPaneMinSize)));
        }

        static float GetSize(TwoPaneSplitView splitView, Rect rect)
        {
            return splitView.orientation == TwoPaneSplitViewOrientation.Vertical ?
                rect.height : rect.width;
        }

        static float GetResolvedSize(TwoPaneSplitView splitView, VisualElement pane)
        {
            return splitView.orientation == TwoPaneSplitViewOrientation.Vertical ?
                pane.resolvedStyle.height : pane.resolvedStyle.width;
        }

        static float GetMinSize(TwoPaneSplitView splitView, VisualElement pane)
        {
            return splitView.orientation == TwoPaneSplitViewOrientation.Vertical ?
                pane.resolvedStyle.minHeight.value : pane.resolvedStyle.minWidth.value;
        }

        static float[] FromPaneSize(float paneSize, float splitViewSize, int paneIndex)
        {
            float paneRelativeSize = paneSize / splitViewSize;

            float[] result = new float[2];
            result[paneIndex] = paneRelativeSize;
            result[1 - paneIndex] = 1 - paneRelativeSize;
            return result;
        }

        static bool IsValidRelativeSize(float relativeSize)
        {
            return relativeSize > 0 && !float.IsInfinity(relativeSize);
        }

        static bool IsOrContains(VisualElement element, VisualElement target)
        {
            return element == target || element.Contains(target);
        }
    }
}
