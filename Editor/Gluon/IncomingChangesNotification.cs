using UnityEngine.UIElements;

using Codice.CM.Common;
using PlasticGui.Gluon;
using PlasticGui.Gluon.WorkspaceWindow;
using Unity.PlasticSCM.Editor.Topbar;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;

namespace Unity.PlasticSCM.Editor.Gluon
{
    internal class IncomingChangesNotification : NotificationsArea.IIncomingChangesNotification
    {
        internal Image Icon { get { return mIcon; } }
        internal Label InfoLabel { get { return mInfoLabel; } }
        internal Button ActionButton { get { return mActionButton; } }

        internal IncomingChangesNotification(
            WorkspaceInfo wkInfo,
            IGluonViewSwitcher gluonViewSwitcher)
        {
            mWkInfo = wkInfo;
            mGluonViewSwitcher = gluonViewSwitcher;

            BuildComponents();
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
            ShowIncomingChanges.FromNotificationBar(mWkInfo, mGluonViewSwitcher);
        }

        bool mbHasNotification;
        VisualElement mRoot;
        Image mIcon;
        Label mInfoLabel;
        Button mActionButton;

        readonly IGluonViewSwitcher mGluonViewSwitcher;
        readonly WorkspaceInfo mWkInfo;
    }
}
