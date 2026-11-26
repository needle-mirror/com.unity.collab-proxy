using System;

using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

using Codice.Client.Common.WebApi.Responses;
using PlasticGui.WorkspaceWindow.NotificationBar;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;

namespace Unity.PlasticSCM.Editor.StatusBar
{
    internal class NotificationBar : VisualElement, INotificationBar
    {
        internal interface INotificationActionLauncher
        {
            void Launch(
                CloudServerInfo cloudServerInfo,
                string actionUrl,
                bool isContactSupportAction);
        }

        internal bool HasNotification
        {
            get { return mSubscriptionPanel.HasNotification || mContactPanel.HasNotification; }
        }

        internal bool IsVisible { get { return mbIsVisible; } }
        internal ActionPanel SubscriptionPanel { get { return mSubscriptionPanel; } }
        internal ActionPanel ContactPanel { get { return mContactPanel; } }
        internal Button CloseButton { get { return mCloseButton; } }

        internal NotificationBar(Action notificationChanged)
        {
            mNotificationChanged = notificationChanged;
            mbIsVisible = LoadVisibility();

            CreateGUI();

            UpdateVisibility();
        }

        internal static bool LoadVisibility()
        {
            return EditorPrefs.GetBool(
                UnityConstants.SHOW_NOTIFICATION_KEY_NAME,
                true);
        }

        internal static void SaveVisibility(bool isVisible)
        {
            EditorPrefs.SetBool(
                UnityConstants.SHOW_NOTIFICATION_KEY_NAME,
                isVisible);
        }

        internal void SetVisibility(bool isVisible)
        {
            mbIsVisible = isVisible;

            SaveVisibility(isVisible);

            NotifyNotificationChanged();
        }

        internal void SetNotificationActionLauncherForTesting(
            INotificationActionLauncher notificationActionLauncher)
        {
            mNotificationActionLauncher = notificationActionLauncher;
        }

        void INotificationBar.SetActions(
            CloudServerInfo cloudServerInfo,
            CloudOrganizationHelpActionsResponse.Action subscriptionAction,
            CloudOrganizationHelpActionsResponse.Action contactAction)
        {
            mSubscriptionPanel.SetAction(cloudServerInfo, subscriptionAction, false);
            mContactPanel.SetAction(cloudServerInfo, contactAction, true);

            NotifyNotificationChanged();
        }

        void INotificationBar.CleanActions()
        {
            mSubscriptionPanel.SetAction(null, null, false);
            mContactPanel.SetAction(null, null, false);

            NotifyNotificationChanged();
        }

        void NotifyNotificationChanged()
        {
            UpdateVisibility();

            mNotificationChanged();
        }

        void UpdateVisibility()
        {
            this.SetVisible(HasNotification && mbIsVisible);
        }

        void LaunchAction(
            CloudServerInfo cloudServerInfo,
            string actionUrl,
            bool isContactSupportAction)
        {
            mNotificationActionLauncher.Launch(
                cloudServerInfo,
                actionUrl,
                isContactSupportAction);
        }

        void CloseButton_Clicked()
        {
            SetVisibility(false);
        }

        void CreateGUI()
        {
            style.flexShrink = 0;
            style.height = NOTIFICATION_BAR_HEIGHT;
            style.backgroundColor = UnityStyles.Colors.BackgroundBar;

            mSubscriptionPanel = new ActionPanel(LaunchAction);
            mContactPanel = new ActionPanel(LaunchAction);
            mCloseButton = CreateCloseButton(CloseButton_Clicked);

            VisualElement spacer = new VisualElement();
            spacer.style.flexGrow = 1;

            VisualElement panel = EntriesPacker.CreateHPanel(
                mSubscriptionPanel,
                spacer,
                mContactPanel,
                mCloseButton);
            panel.style.height = NOTIFICATION_PANEL_HEIGHT;
            panel.style.marginTop = NOTIFICATION_PANEL_TOP_MARGIN;
            panel.style.marginLeft = NOTIFICATION_PANEL_HORIZONTAL_MARGIN;
            panel.style.marginRight = NOTIFICATION_PANEL_HORIZONTAL_MARGIN;
            panel.style.paddingLeft = NOTIFICATION_PANEL_LEFT_PADDING;
            panel.style.paddingBottom = NOTIFICATION_PANEL_BOTTOM_PADDING;
            panel.style.alignItems = Align.Center;
            panel.style.backgroundColor = UnityStyles.Colors.NotificationPanelBackground;
            panel.style.borderTopLeftRadius = NOTIFICATION_PANEL_BORDER_RADIUS;
            panel.style.borderTopRightRadius = NOTIFICATION_PANEL_BORDER_RADIUS;
            panel.style.borderBottomLeftRadius = NOTIFICATION_PANEL_BORDER_RADIUS;
            panel.style.borderBottomRightRadius = NOTIFICATION_PANEL_BORDER_RADIUS;

            Add(panel);
        }

        static Button CreateCloseButton(Action closeAction)
        {
            Button result = ControlBuilder.Button.CreateImageButton(
                Images.GetCloseIcon(),
                string.Empty,
                closeAction);
            result.style.width = CLOSE_BUTTON_SIZE;
            result.style.height = CLOSE_BUTTON_SIZE;
            result.style.marginTop = CLOSE_BUTTON_TOP_MARGIN;
            result.style.marginLeft = CLOSE_BUTTON_LEFT_MARGIN;
            result.style.backgroundColor = Color.clear;
            result.style.borderTopWidth = 0;
            result.style.borderBottomWidth = 0;
            result.style.borderLeftWidth = 0;
            result.style.borderRightWidth = 0;
            result.style.paddingLeft = 0;
            result.style.paddingRight = 0;
            result.style.paddingTop = 0;
            result.style.paddingBottom = 0;
            return result;
        }

        internal class ActionPanel : VisualElement
        {
            internal bool HasNotification { get { return mHasNotification; } }
            internal Label MessageLabel { get { return mMessageLabel; } }
            internal Button Link { get { return mLink; } }

            internal ActionPanel(
                Action<CloudServerInfo, string, bool> launchAction)
            {
                mLaunchAction = launchAction;

                CreateGUI();

                this.SetVisible(false);
            }

            internal void SetAction(
                CloudServerInfo cloudServerInfo,
                CloudOrganizationHelpActionsResponse.Action action,
                bool isContactSupportAction)
            {
                if (action == null)
                {
                    mHasNotification = false;
                    this.SetVisible(false);
                    return;
                }

                mCloudServerInfo = cloudServerInfo;
                mActionButton = action.Button;
                mbIsContactSupportAction = isContactSupportAction;

                mHasNotification = true;
                this.SetVisible(true);
                mMessageLabel.text = action.Message;
                SetButton(action.Button);
            }

            void SetButton(
                CloudOrganizationHelpActionsResponse.ActionButton actionButton)
            {
                if (actionButton == null)
                {
                    mLink.text = string.Empty;
                    mLink.SetVisible(false);
                    return;
                }

                mLink.text = actionButton.Caption;
                mLink.SetVisible(true);
            }

            void Link_Clicked()
            {
                mLaunchAction(
                    mCloudServerInfo,
                    mActionButton.Url,
                    mbIsContactSupportAction);
            }

            void CreateGUI()
            {
                style.flexDirection = FlexDirection.Row;
                style.alignItems = Align.Center;

                mMessageLabel = new Label();

                mLink = ControlBuilder.Button.CreateLinkLabel(
                    string.Empty,
                    Link_Clicked);
                mLink.style.marginLeft = LINK_LEFT_MARGIN;
                mLink.SetVisible(false);

                Add(mMessageLabel);
                Add(mLink);
            }

            bool mHasNotification;
            Label mMessageLabel;
            Button mLink;

            bool mbIsContactSupportAction;
            CloudOrganizationHelpActionsResponse.ActionButton mActionButton;
            CloudServerInfo mCloudServerInfo;

            readonly Action<CloudServerInfo, string, bool> mLaunchAction;
        }

        bool mbIsVisible;
        ActionPanel mSubscriptionPanel;
        ActionPanel mContactPanel;
        Button mCloseButton;
        INotificationActionLauncher mNotificationActionLauncher =
            new NotificationActionLauncher();

        readonly Action mNotificationChanged;

        const int NOTIFICATION_BAR_HEIGHT = 26;
        const int NOTIFICATION_PANEL_HEIGHT = 22;
        const int NOTIFICATION_PANEL_TOP_MARGIN = 1;
        const int NOTIFICATION_PANEL_HORIZONTAL_MARGIN = 4;
        const int NOTIFICATION_PANEL_LEFT_PADDING = 3;
        const int NOTIFICATION_PANEL_BOTTOM_PADDING = 2;
        const int NOTIFICATION_PANEL_BORDER_RADIUS = 2;
        const int CLOSE_BUTTON_SIZE = 16;
        const int CLOSE_BUTTON_TOP_MARGIN = 4;
        const int CLOSE_BUTTON_LEFT_MARGIN = 5;
        const int LINK_LEFT_MARGIN = 5;
    }
}
