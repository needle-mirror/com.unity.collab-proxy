using System;
using System.Collections.Generic;
using System.Linq;

using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

using Codice.Client.Common;
using Codice.Client.Common.Threading;
using Codice.Client.Common.WebApi;
using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow.Home.Repositories;
using PlasticGui.WorkspaceWindow.Servers;
using Unity.PlasticSCM.Editor.Tool;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;

using DropDownTextField = Unity.PlasticSCM.Editor.UI.UIElements.DropDownTextField;
using PlasticDialog = Unity.PlasticSCM.Editor.UI.UIElements.PlasticDialog;

namespace Unity.PlasticSCM.Editor.Views.CreateWorkspace.Dialogs
{
    internal class CreateRepositoryDialog :
        PlasticDialog,
        KnownServersListOperations.IKnownServersList
    {
        internal TextField RepositoryNameField { get { return mRepositoryNameField; } }
        internal DropDownTextField ServerField { get { return mServerField; } }
        internal VisualElement ProjectArea { get { return mProjectArea; } }
        internal DropDownTextField ProjectField { get { return mProjectField; } }
        internal Label CreateProjectLink { get { return mCreateProjectLink; } }
        internal Button OkButton { get { return mOkButton; } }
        internal Button CancelButton { get { return mCancelButton; } }
        internal ProgressControlsForDialogs ProgressControls { get { return mProgressControls; } }

        internal static RepositoryCreationData CreateRepository(
            EditorWindow parentWindow,
            IPlasticWebRestApi plasticWebRestApi,
            IPlasticAPI plasticApi,
            string proposedRepositoryName,
            string proposedServer,
            string lastUsedRepServer,
            string clientConfServer)
        {
            string server = CreateRepositoryDialogUserAssistant.GetProposedServer(
                proposedServer, lastUsedRepServer, clientConfServer);

            CreateRepositoryDialog dialog = Create(
                plasticWebRestApi,
                plasticApi,
                proposedRepositoryName,
                server,
                IsExeAvailable.ForLocalServer());

            ResponseType dialogResult = dialog.ShowModal(parentWindow);
            bool dialogResultOk = dialogResult == ResponseType.Ok;

            RepositoryCreationData result = dialogResultOk ?
                dialog.BuildCreationData() :
                new RepositoryCreationData();
            result.Result = dialogResultOk;

            return result;
        }

        internal static CreateRepositoryDialog Create(
            IPlasticWebRestApi plasticWebRestApi,
            IPlasticAPI plasticApi,
            string proposedRepositoryName,
            string proposedServer,
            bool bIsLocalServerAvailable)
        {
            CreateRepositoryDialog dialog = CreateInstance<CreateRepositoryDialog>();
            dialog.mPlasticWebRestApi = plasticWebRestApi;
            dialog.mPlasticApi = plasticApi;
            dialog.mProposedRepositoryName = proposedRepositoryName;
            dialog.mProposedServer = proposedServer;
            dialog.mbIsLocalServerAvailable = bIsLocalServerAvailable;
            return dialog;
        }

        protected override float DefaultWidth
        {
            get { return DIALOG_WIDTH; }
        }

        protected override string GetTitle()
        {
            return PlasticLocalization.Name.CreateRepositoryTitle.GetString();
        }

        protected override void BuildComponents()
        {
            SetExplanation(
                PlasticLocalization.Name.NewRepositoryExplanation.GetString() + "\n\n" +
                PlasticLocalization.Name.CreateRepositoryDialogDetailedExplanation.GetString());

            string proposedRepositoryName;
            SplitProposedRepositoryName(
                mProposedRepositoryName,
                mProposedServer,
                out mProposedProject,
                out proposedRepositoryName);

            AddComponents(
                CreateRepositoryNameArea(proposedRepositoryName),
                CreateServerArea(),
                CreateProjectArea());

            mOkButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.OkButton.GetString(), OkButton_Clicked);
            mCancelButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.CancelButton.GetString(), CancelButtonAction);

            AddButtons(mOkButton, mCancelButton);

            mProgressControls = new ProgressControlsForDialogs(
                new VisualElement[] { mOkButton },
                ProgressControlsForDialogs.StatusDisplay.HelpBox);

            mProgressControls.style.minHeight = ProgressControlsForDialogs.HELP_BOX_MIN_HEIGHT;

            AddFillPanelInButtonsArea(mProgressControls);

            mOperationProgressControls = new OperationProgressControls(
                mProgressControls, UpdateControls);

            RegisterKeyDownCallback(OnKeyDown);

            mRepositoryNameField.schedule.Execute(() =>
            {
                mRepositoryNameField.Focus();
                mRepositoryNameField.SelectAll();
            });

            UpdateControls();

            KnownServersListOperations.GetCombinedServers(
                true,
                GetExtraServers(mProposedServer),
                mOperationProgressControls,
                this,
                mPlasticWebRestApi,
                CmConnection.Get().GetProfileManager());
        }

        void KnownServersListOperations.IKnownServersList.FillValues(List<string> knownServers)
        {
            if (knownServers.Contains(LocalOnlyServer.Alias) && !mbIsLocalServerAvailable)
                knownServers.Remove(LocalOnlyServer.Alias);

            mKnownServers = knownServers.Select(ResolveServer.ToDisplayString).ToList();
            mKnownServers.Sort();

            mServerField.FillItems(mKnownServers);

            OnServerSelected(mServerField.TextField.value);
        }

        void OnFocus()
        {
            if (mProgressControls == null)
                return;

            OnServerSelected(mServerField.TextField.value);
        }

        void OnDisable()
        {
            if (mServerField == null)
                return;

            mServerField.TextField.UnregisterValueChangedCallback(ServerField_ValueChanged);
            mProjectField.TextField.UnregisterValueChangedCallback(ProjectField_ValueChanged);
            mCreateProjectLink.UnregisterCallback<ClickEvent>(CreateProjectLink_Clicked);

            mServerField.OnDisable();
            mProjectField.OnDisable();
        }

        void OnKeyDown(KeyDownEvent e)
        {
            if (!KeyboardEvents.IsEnterPressed(e))
                return;

            string server = mServerField.TextField.value;

            if (!IsKnownOrganization(server) ||
                !string.IsNullOrEmpty(mProjectField.TextField.value))
                return;

            rootVisualElement.schedule.Execute(() => OnServerSelected(server));
        }

        void OkButton_Clicked()
        {
            RepositoryCreationValidation.AsyncValidation(
                BuildCreationData(), this, mOperationProgressControls);
        }

        void ServerField_ValueChanged(ChangeEvent<string> e)
        {
            UpdateControls();
        }

        void ProjectField_ValueChanged(ChangeEvent<string> e)
        {
            UpdateControls();
        }

        void ProjectField_ItemSelected(string project)
        {
            UpdateControls();
        }

        void CreateProjectLink_Clicked(ClickEvent e)
        {
            string resolvedServer = OrganizationsInformation.TryResolveServerFromInput(
                mServerField.TextField.value);

            if (string.IsNullOrEmpty(resolvedServer))
                return;

            string organizationName = ServerOrganizationParser.GetOrganizationFromServer(
                resolvedServer);

            Application.OpenURL(
                UnityUrl.UnityDashboard.UnityOrganizations.GetProjectsUrl(organizationName));
        }

        void OnServerSelected(string server)
        {
            ((IProgressControls)mProgressControls).HideProgress();
            mProgressControls.ClearStatus();

            mLoadingProjectsServer = null;

            if (string.IsNullOrEmpty(server))
            {
                mServerField.TextField.SetValueWithoutNotify(string.Empty);
                ClearProjects();
                UpdateControls();
                return;
            }

            if (IsKnownOrganization(server))
                LoadServerProjects(server);
            else
                ClearProjects();

            UpdateControls();
        }

        void LoadServerProjects(string server)
        {
            mLoadingProjectsServer = server;
            mCurrentServerProjects = null;

            ((IProgressControls)mProgressControls).ShowProgress(
                PlasticLocalization.Name.RetrievingServerProjects.GetString());

            List<string> serverProjects = null;

            IThreadWaiter waiter = ThreadWaiter.GetWaiter();
            waiter.Execute(
                /*threadOperationDelegate*/ delegate
                {
                    string serverName = ResolveServer.FromUserInput(
                        server, CmConnection.Get().UnityOrgResolver);

                    serverProjects = GetProjectNames.FromOrganization(mPlasticApi, serverName);
                },
                /*afterOperationDelegate*/ delegate
                {
                    if (mLoadingProjectsServer != server)
                        return;

                    mLoadingProjectsServer = null;

                    ((IProgressControls)mProgressControls).HideProgress();

                    if (waiter.Exception != null)
                    {
                        ExceptionsHandler.LogException(
                            typeof(CreateRepositoryDialog).Name, waiter.Exception);

                        mProposedProject = null;
                        ClearProjects();
                        ((IProgressControls)mProgressControls).ShowError(
                            PlasticLocalization.Name.ErrorRetrievingServerProjects.GetString());
                        UpdateControls();
                        return;
                    }

                    if (serverProjects == null || serverProjects.Count == 0)
                    {
                        mProposedProject = null;
                        ClearProjects();
                        ((IProgressControls)mProgressControls).ShowError(
                            PlasticLocalization.Name.NoServerProjectsFound.GetString());
                        UpdateControls();
                        return;
                    }

                    mCurrentServerProjects = serverProjects;
                    mProjectField.FillItems(serverProjects);
                    mProjectField.TextField.SetValueWithoutNotify(
                        GetProjectToSelect(serverProjects));
                    mProposedProject = null;

                    UpdateControls();
                });
        }

        string GetProjectToSelect(List<string> serverProjects)
        {
            if (!string.IsNullOrEmpty(mProposedProject))
                return mProposedProject;

            string currentProject = mProjectField.TextField.value;

            if (!string.IsNullOrEmpty(currentProject) && serverProjects.Contains(currentProject))
                return currentProject;

            return serverProjects.First();
        }

        void ClearProjects()
        {
            mCurrentServerProjects = null;
            mProjectField.FillItems(new List<string>());
            mProjectField.TextField.SetValueWithoutNotify(string.Empty);
        }

        void UpdateControls()
        {
            string server = mServerField.TextField.value;
            bool bIsKnownOrganization = IsKnownOrganization(server);

            if (!bIsKnownOrganization && mCurrentServerProjects != null)
                ClearProjects();

            mProjectArea.style.display = bIsKnownOrganization ?
                DisplayStyle.Flex : DisplayStyle.None;

            mProjectField.SetEnabled(
                mLoadingProjectsServer == null && mCurrentServerProjects != null);

            mOkButton.SetEnabled(
                !mProgressControls.ProgressData.IsWaitingAsyncResult &&
                !(OrganizationsInformation.IsUnityOrganization(server) &&
                  string.IsNullOrEmpty(mProjectField.TextField.value)));
        }

        bool IsKnownOrganization(string server)
        {
            return OrganizationsInformation.IsUnityOrganization(server) &&
                   mKnownServers.Contains(server);
        }

        RepositoryCreationData BuildCreationData()
        {
            string server = mServerField.TextField.value;
            string project = mProjectField.TextField.value;
            string repositoryName = mRepositoryNameField.value;

            string resolvedServer = OrganizationsInformation.TryResolveServerFromInput(server);

            return new RepositoryCreationData(
                string.IsNullOrEmpty(project) ?
                    repositoryName :
                    CloudProjectRepository.BuildFullyQualifiedName(project, repositoryName),
                resolvedServer ?? server);
        }

        VisualElement CreateRepositoryNameArea(string proposedRepositoryName)
        {
            mRepositoryNameField = ControlBuilder.TextField.CreateTextField();
            mRepositoryNameField.value = proposedRepositoryName;

            return EntriesPacker.CreateEntriesHPanel(
                new Label(PlasticLocalization.Name.RepositoryNameShortLabel.GetString()),
                LABEL_WIDTH,
                mRepositoryNameField);
        }

        VisualElement CreateServerArea()
        {
            mServerField = ControlBuilder.TextField.CreateDropDownTextField(OnServerSelected);
            mServerField.TextField.SetValueWithoutNotify(
                ResolveServer.ToDisplayString(mProposedServer) ?? string.Empty);
            mServerField.TextField.RegisterValueChangedCallback(ServerField_ValueChanged);

            VisualElement result = EntriesPacker.CreateEntriesHPanel(
                new Label(PlasticLocalization.Name.RepositoryServerOrOrganizationLabel.GetString()),
                LABEL_WIDTH,
                mServerField);
            result.style.marginBottom = 0;
            return result;
        }

        VisualElement CreateProjectArea()
        {
            mProjectField = ControlBuilder.TextField.CreateDropDownTextField(
                ProjectField_ItemSelected);
            mProjectField.TextField.RegisterValueChangedCallback(ProjectField_ValueChanged);

            mCreateProjectLink = new Label(
                PlasticLocalization.Name.CreateOrganizationProjectLabel.GetString());
            mCreateProjectLink.style.color = UnityStyles.Colors.Link;
            mCreateProjectLink.style.alignSelf = Align.FlexEnd;
            mCreateProjectLink.SetMouseCursor(MouseCursor.Link);
            mCreateProjectLink.RegisterCallback<ClickEvent>(CreateProjectLink_Clicked);

            mProjectArea = new VisualElement();
            mProjectArea.style.marginTop = ControlBuilder.Margin.DEFAULT;
            mProjectArea.Add(EntriesPacker.CreateEntriesHPanel(
                new Label(PlasticLocalization.Name.OrganizationProjectLabel.GetString()),
                LABEL_WIDTH,
                mProjectField));
            mProjectArea.Add(mCreateProjectLink);

            return mProjectArea;
        }

        static void SplitProposedRepositoryName(
            string proposedName,
            string proposedServer,
            out string project,
            out string repositoryName)
        {
            project = null;
            repositoryName = proposedName ?? string.Empty;

            if (string.IsNullOrEmpty(proposedName) ||
                !OrganizationsInformation.IsUnityOrganization(proposedServer))
                return;

            string[] repositoryNameParts = proposedName.Split(
                CloudProjectRepository.Separator);

            if (repositoryNameParts.Length <= 1)
                return;

            project = repositoryNameParts[0].Trim();
            repositoryName = repositoryNameParts[repositoryNameParts.Length - 1].Trim();
        }

        static List<string> GetExtraServers(string proposedServer)
        {
            List<string> result = new List<string>();
            if (!string.IsNullOrEmpty(proposedServer))
                result.Add(proposedServer);

            return result;
        }

        TextField mRepositoryNameField;
        DropDownTextField mServerField;
        VisualElement mProjectArea;
        DropDownTextField mProjectField;
        Label mCreateProjectLink;
        Button mOkButton;
        Button mCancelButton;
        ProgressControlsForDialogs mProgressControls;
        IProgressControls mOperationProgressControls;

        List<string> mKnownServers = new List<string>();
        List<string> mCurrentServerProjects;
        string mProposedProject;
        string mLoadingProjectsServer;

        IPlasticWebRestApi mPlasticWebRestApi;
        IPlasticAPI mPlasticApi;
        string mProposedRepositoryName;
        string mProposedServer;
        bool mbIsLocalServerAvailable;

        const float DIALOG_WIDTH = 600f;
        const float LABEL_WIDTH = 140f;

        class OperationProgressControls : IProgressControls
        {
            internal OperationProgressControls(
                IProgressControls progressControls,
                Action afterHideProgressAction)
            {
                mProgressControls = progressControls;
                mAfterHideProgressAction = afterHideProgressAction;
            }

            void IProgressControls.ShowProgress(string message)
            {
                mProgressControls.ShowProgress(message);
            }

            void IProgressControls.HideProgress()
            {
                mProgressControls.HideProgress();
                mAfterHideProgressAction();
            }

            void IProgressControls.ShowNotification(string message)
            {
                mProgressControls.ShowNotification(message);
            }

            void IProgressControls.ShowError(string message)
            {
                mProgressControls.ShowError(message);
            }

            void IProgressControls.ShowWarning(string message)
            {
                mProgressControls.ShowWarning(message);
            }

            void IProgressControls.ShowSuccess(string message)
            {
                mProgressControls.ShowSuccess(message);
            }

            readonly IProgressControls mProgressControls;
            readonly Action mAfterHideProgressAction;
        }
    }
}
