using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

using Unity.PlasticSCM.Editor.UI.UIElements;

namespace Unity.PlasticSCM.Editor.Toolbar.PopupWindow
{
    internal class PopupProgressBar : VisualElement
    {
        internal VisualElement Bar { get { return mBar; } }

        internal PopupProgressBar()
        {
            mBar = new VisualElement();

            BuildComponents();
        }

        internal void ShowAfterDelay()
        {
            Hide();

            if (mShowItem == null)
            {
                mShowItem = schedule.Execute(Show).StartingIn(SHOW_DELAY_MS);
                return;
            }

            mShowItem.ExecuteLater(SHOW_DELAY_MS);
        }

        internal void Hide()
        {
            if (mShowItem != null)
                mShowItem.Pause();

            if (mAnimationItem != null)
                mAnimationItem.Pause();

            this.SetVisible(false);
        }

        void Show()
        {
            mElapsedMs = 0;
            UpdateBarWidth();

            this.SetVisible(true);

            if (mAnimationItem == null)
            {
                mAnimationItem = schedule.Execute(Animate).Every(ANIMATION_INTERVAL_MS);
                return;
            }

            mAnimationItem.Resume();
        }

        void Animate(TimerState timerState)
        {
            mElapsedMs += timerState.deltaTime;
            UpdateBarWidth();
        }

        void UpdateBarWidth()
        {
            float progress = Mathf.Repeat(mElapsedMs, CYCLE_MS) / CYCLE_MS;
            mBar.style.width = Length.Percent(progress * 100);
        }

        void BuildComponents()
        {
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = 0;
            style.right = 0;
            style.top = 0;
            style.height = HEIGHT;

            mBar.pickingMode = PickingMode.Ignore;
            mBar.style.height = Length.Percent(100);
            mBar.style.backgroundImage = GetBarTexture();

            Add(mBar);

            this.SetVisible(false);
        }

        static Texture2D GetBarTexture()
        {
            EditorSkin skin = EditorGUIUtility.isProSkin ?
                EditorSkin.Scene :
                EditorSkin.Inspector;

            GUIStyle barStyle = EditorGUIUtility
                .GetBuiltinSkin(skin)
                .FindStyle(PROGRESS_BAR_STYLE);

            return barStyle == null ? null : barStyle.normal.background;
        }

        long mElapsedMs;
        IVisualElementScheduledItem mShowItem;
        IVisualElementScheduledItem mAnimationItem;

        readonly VisualElement mBar;

        const int HEIGHT = 3;
        const long SHOW_DELAY_MS = 1500;
        const long ANIMATION_INTERVAL_MS = 16;
        const float CYCLE_MS = 1500;
        const string PROGRESS_BAR_STYLE = "ProgressBarBar";
    }
}
