using UnityEngine.UIElements;

using Codice.CM.Common;
using Unity.PlasticSCM.Editor.Configuration.CloudEdition.Welcome;
using Unity.PlasticSCM.Editor.Tool;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;

namespace Unity.PlasticSCM.Editor.Topbar
{
    internal class Topbar : VisualElement
    {
        internal Breadcrumb Breadcrumb { get { return mBreadcrumb; } }
        internal TopbarButtons Buttons { get { return mButtons; } }

        internal Topbar(
            WorkspaceInfo wkInfo,
            RepositorySpec repSpec,
            bool isGluonMode,
            LaunchTool.IShowDownloadPlasticExeWindow showDownloadPlasticExeWindow,
            LaunchTool.IProcessExecutor processExecutor,
            IInviteMembersOperations inviteMembersOperations,
            IExternalUrlOpener externalUrlOpener)
        {
            CreateGUI(
                wkInfo,
                repSpec,
                isGluonMode,
                showDownloadPlasticExeWindow,
                processExecutor,
                inviteMembersOperations,
                externalUrlOpener);
        }

        internal void OnEnable()
        {
            mBreadcrumb.OnEnable();
            mButtons.OnEnable();
        }

        internal void OnDisable()
        {
            mBreadcrumb.OnDisable();
            mButtons.OnDisable();
        }

        internal void SetNotificationsArea(VisualElement notificationsArea)
        {
            mNotificationsAreaContainer.ReplaceView(notificationsArea);
            mNotificationsAreaContainer.SetVisible(true);
        }

        internal void UpdateWorkingObject(
            string workingObjectType,
            string workingObjectName,
            string workingObjectFullSpec)
        {
            mBreadcrumb.SetWorkingObject(
                workingObjectType, workingObjectName, workingObjectFullSpec);
        }

        internal void UpdateComment(string workingObjectComment)
        {
            mBreadcrumb.SetComment(workingObjectComment);
        }

        internal void UpdateOrganization(
            bool isCloudOrganization,
            bool isUnityOrganization,
            bool isUGOSubscription)
        {
            mButtons.UpdateOrganization(
                isCloudOrganization, isUnityOrganization, isUGOSubscription);
        }

        internal void UpdatePackageVersion(PackageInfo.VersionData versionData)
        {
            mButtons.UpdatePackageVersion(versionData);
        }

        void CreateGUI(
            WorkspaceInfo wkInfo,
            RepositorySpec repSpec,
            bool isGluonMode,
            LaunchTool.IShowDownloadPlasticExeWindow showDownloadPlasticExeWindow,
            LaunchTool.IProcessExecutor processExecutor,
            IInviteMembersOperations inviteMembersOperations,
            IExternalUrlOpener externalUrlOpener)
        {
            style.flexShrink = 0;

            VisualElement separator = new VisualElement();
            separator.style.height = SEPARATOR_HEIGHT;
            separator.style.flexShrink = 0;
            separator.style.backgroundColor = UnityStyles.Colors.BarBorder;

            mBreadcrumb = new Breadcrumb();

            mNotificationsAreaContainer = new VisualElement();
            mNotificationsAreaContainer.style.flexShrink = 0;
            mNotificationsAreaContainer.style.marginLeft = NOTIFICATIONS_AREA_LEFT_MARGIN;
            mNotificationsAreaContainer.SetVisible(false);

            VisualElement spacer = new VisualElement();
            spacer.style.flexGrow = 1;

            mButtons = new TopbarButtons(
                wkInfo,
                repSpec,
                isGluonMode,
                showDownloadPlasticExeWindow,
                processExecutor,
                inviteMembersOperations,
                externalUrlOpener);

            UnityEditor.UIElements.Toolbar toolbar = ControlBuilder.Toolbar.Create();
            toolbar.Add(mBreadcrumb);
            toolbar.Add(mNotificationsAreaContainer);
            toolbar.Add(spacer);
            toolbar.Add(mButtons);

            Add(separator);
            Add(toolbar);
        }

        Breadcrumb mBreadcrumb;
        VisualElement mNotificationsAreaContainer;
        TopbarButtons mButtons;

        const int SEPARATOR_HEIGHT = 1;
        const int NOTIFICATIONS_AREA_LEFT_MARGIN = 10;
    }
}
