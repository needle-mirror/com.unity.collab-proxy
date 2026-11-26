using UnityEngine;
using UnityEngine.UIElements;

using PlasticGui;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;

namespace Unity.PlasticSCM.Editor.StatusBar
{
    internal class WindowStatusBar : VisualElement
    {
        internal NotificationBar NotificationBar { get { return mNotificationBar; } }
        internal VisualElement ContentBar { get { return mContentBar; } }
        internal Button ToggleNotificationButton { get { return mToggleNotificationButton; } }
        internal Image NotificationIcon { get { return mNotificationIcon; } }
        internal VisualElement Notification { get { return mNotification; } }

        internal WindowStatusBar()
        {
            CreateGUI();

            RegisterContentBarEvents();
        }

        internal void OnEnable()
        {
            RegisterContentBarEvents();
        }

        internal void OnDisable()
        {
            UnRegisterContentBarEvents();

            mbIsPointerOverContentBar = false;
        }

        internal void NotifyMessage(string text, Texture2D image)
        {
            NotifyContent(new Label(text), image);
        }

        internal void NotifyContent(VisualElement content, Texture2D image)
        {
            ClearNotification();

            mNotification = content;
            mNotificationContainer.Add(content);

            mNotificationIcon.image = image;
            mNotificationIcon.SetVisible(true);

            StartClearCountdown();
        }

        void RegisterContentBarEvents()
        {
            mContentBar.RegisterCallback<PointerEnterEvent>(ContentBar_PointerEnter);
            mContentBar.RegisterCallback<PointerLeaveEvent>(ContentBar_PointerLeave);
        }

        void UnRegisterContentBarEvents()
        {
            mContentBar.UnregisterCallback<PointerEnterEvent>(ContentBar_PointerEnter);
            mContentBar.UnregisterCallback<PointerLeaveEvent>(ContentBar_PointerLeave);
        }

        void ContentBar_PointerEnter(PointerEnterEvent e)
        {
            mbIsPointerOverContentBar = true;
        }

        void ContentBar_PointerLeave(PointerLeaveEvent e)
        {
            mbIsPointerOverContentBar = false;
        }

        void ToggleNotificationButton_Clicked()
        {
            mNotificationBar.SetVisibility(!mNotificationBar.IsVisible);
        }

        void NotificationBar_NotificationChanged()
        {
            mToggleNotificationButton.SetVisible(mNotificationBar.HasNotification);

            mToggleNotificationButton.text = mNotificationBar.IsVisible ?
                PlasticLocalization.Name.HideNotification.GetString() :
                PlasticLocalization.Name.ShowNotification.GetString();
        }

        void StartClearCountdown()
        {
            mClearRemainingMs = CLEAR_INTERVAL_MS;

            mClearCountdown = schedule
                .Execute(ClearCountdown_Tick)
                .Every(CLEAR_COUNTDOWN_TICK_MS);
        }

        void StopClearCountdown()
        {
            if (mClearCountdown == null)
                return;

            mClearCountdown.Pause();
            mClearCountdown = null;
        }

        void ClearCountdown_Tick(TimerState timerState)
        {
            if (mbIsPointerOverContentBar)
                return;

            mClearRemainingMs -= timerState.deltaTime;

            if (mClearRemainingMs > 0)
                return;

            ClearNotification();
        }

        void ClearNotification()
        {
            StopClearCountdown();

            mNotificationContainer.Clear();
            mNotification = null;

            mNotificationIcon.image = null;
            mNotificationIcon.SetVisible(false);
        }

        void CreateGUI()
        {
            style.flexShrink = 0;

            mNotificationBar = new NotificationBar(
                NotificationBar_NotificationChanged);

            mToggleNotificationButton = ControlBuilder.Button.CreateButton(
                string.Empty,
                ToggleNotificationButton_Clicked);
            mToggleNotificationButton.focusable = false;
            mToggleNotificationButton.style.marginTop = 0;
            mToggleNotificationButton.style.paddingLeft = TOGGLE_BUTTON_HORIZONTAL_PADDING;
            mToggleNotificationButton.style.paddingRight = TOGGLE_BUTTON_HORIZONTAL_PADDING;

            mNotificationIcon = new Image();
            mNotificationIcon.style.width = UnityConstants.STATUS_BAR_ICON_SIZE;
            mNotificationIcon.style.height = UnityConstants.STATUS_BAR_ICON_SIZE;
            mNotificationIcon.style.flexShrink = 0;
            mNotificationIcon.style.marginRight = ICON_RIGHT_MARGIN;
            mNotificationIcon.style.marginBottom = ICON_BOTTOM_MARGIN;
            mNotificationIcon.SetVisible(false);

            mNotificationContainer = EntriesPacker.CreateHPanel();
            mNotificationContainer.style.alignItems = Align.Center;

            mContentBar = EntriesPacker.CreateHPanel(
                mToggleNotificationButton,
                mNotificationIcon,
                mNotificationContainer);
            mContentBar.style.flexShrink = 0;
            mContentBar.style.height = UnityConstants.STATUS_BAR_HEIGHT;
            mContentBar.style.alignItems = Align.Center;
            mContentBar.style.overflow = Overflow.Hidden;
            mContentBar.style.backgroundColor = UnityStyles.Colors.BackgroundBar;

            Add(mNotificationBar);
            Add(mContentBar);

            NotificationBar_NotificationChanged();
        }

        bool mbIsPointerOverContentBar;
        long mClearRemainingMs;
        IVisualElementScheduledItem mClearCountdown;

        VisualElement mNotification;
        NotificationBar mNotificationBar;
        VisualElement mContentBar;
        Button mToggleNotificationButton;
        Image mNotificationIcon;
        VisualElement mNotificationContainer;

        const long CLEAR_INTERVAL_MS =
            (long)(UnityConstants.NOTIFICATION_CLEAR_INTERVAL * 1000);
        const long CLEAR_COUNTDOWN_TICK_MS = 100;
        const int ICON_RIGHT_MARGIN = 4;
        const int ICON_BOTTOM_MARGIN = 2;
        const int TOGGLE_BUTTON_HORIZONTAL_PADDING = 5;
    }
}
