using UnityEngine.UIElements;

using Unity.PlasticSCM.Editor.UI.Progress;

namespace Unity.PlasticSCM.Editor.UI.UIElements
{
    internal class ViewProgressOverlay
    {
        internal VisualElement Element { get { return mElement; } }

        internal ViewProgressOverlay()
        {
            mProgressBar = new ProgressBar();
            mProgressBar.style.width = PROGRESS_BAR_WIDTH;

            mElement = ControlBuilder.Overlay.CreateAbsoluteCenteredOverlay(mProgressBar);
        }

        internal void Update(bool bIsOperationRunning, ProgressControlsForViews.Data progressData)
        {
            mElement.SetVisible(bIsOperationRunning);

            if (!bIsOperationRunning)
                return;

            mProgressBar.title = progressData.ProgressMessage;
            mProgressBar.value = progressData.ProgressPercent * 100f;
        }

        readonly VisualElement mElement;
        readonly ProgressBar mProgressBar;

        const int PROGRESS_BAR_WIDTH = 300;
    }
}
