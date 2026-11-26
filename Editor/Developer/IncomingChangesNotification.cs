using System;

using UnityEngine.UIElements;

using Unity.PlasticSCM.Editor.Topbar;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;

namespace Unity.PlasticSCM.Editor.Developer
{
    internal class IncomingChangesNotification :
        NotificationsArea.IIncomingChangesNotification
    {
        internal Image Icon { get { return mIcon; } }
        internal Label InfoLabel { get { return mInfoLabel; } }
        internal Button ActionButton { get { return mActionButton; } }

        internal IncomingChangesNotification(Action showIncomingChanges)
        {
            mShowIncomingChanges = showIncomingChanges;

            BuildComponents();
        }

        internal void SetWorkspaceWindow(WorkspaceWindow workspaceWindow)
        {
            mWorkspaceWindow = workspaceWindow;
        }

        VisualElement NotificationsArea.IIncomingChangesNotification.Root
        {
            get { return mRoot; }
        }

        bool NotificationsArea.IIncomingChangesNotification.HasNotification
        {
            get { return mbHasNotification; }
        }

        void NotificationsArea.IIncomingChangesNotification.Show(
            string infoText,
            string actionText,
            string tooltipText,
            bool hasUpdateAction,
            UVCSNotificationStatus.IncomingChangesStatus status)
        {
            mIcon.image = status == UVCSNotificationStatus.IncomingChangesStatus.Conflicts ?
                Images.GetConflictedIcon() :
                Images.GetOutOfSyncIcon();

            mInfoLabel.text = infoText;
            mActionButton.text = actionText;
            mActionButton.tooltip = tooltipText;

            mbHasUpdateAction = hasUpdateAction;
            mbHasNotification = true;

            mRoot.SetVisible(true);
        }

        void NotificationsArea.IIncomingChangesNotification.Hide()
        {
            mbHasNotification = false;

            mRoot.SetVisible(false);
        }

        void BuildComponents()
        {
            mRoot = NotificationsArea.CreateIncomingPanel(
                ActionButton_OnClick, out mIcon, out mInfoLabel, out mActionButton);
        }

        void ActionButton_OnClick()
        {
            if (mbHasUpdateAction)
            {
                mWorkspaceWindow.UpdateWorkspace();
                return;
            }

            mShowIncomingChanges();
        }

        bool mbHasNotification;
        bool mbHasUpdateAction;
        VisualElement mRoot;
        Image mIcon;
        Label mInfoLabel;
        Button mActionButton;
        WorkspaceWindow mWorkspaceWindow;

        readonly Action mShowIncomingChanges;
    }
}
