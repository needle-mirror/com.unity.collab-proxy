using System;
using System.Collections;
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
using PlasticGui.WorkspaceWindow.Home.Workspaces;
using Unity.PlasticSCM.Editor.AssetUtils.Processor;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;
using Unity.PlasticSCM.Editor.Views.CreateWorkspace.Dialogs;

namespace Unity.PlasticSCM.Editor.Views.CreateWorkspace
{
    internal class CreateWorkspaceView :
        IPlasticDialogCloser,
        IWorkspacesRefreshableView
    {
        internal interface ICreateWorkspaceListener
        {
            void OnWorkspaceCreated(WorkspaceInfo wkInfo, bool isGluonMode);
        }

        internal interface IRepositoryDialogs
        {
            string BrowseRepository(string defaultServer);

            RepositoryCreationData CreateRepository(
                string proposedRepositoryName,
                string proposedServer,
                string defaultServer);
        }

        internal VisualElement Root { get { return mRoot; } }
        internal TextField RepositoryField { get { return mRepositoryField; } }
        internal Button BrowseRepositoryButton { get { return mBrowseRepositoryButton; } }
        internal Button NewRepositoryButton { get { return mNewRepositoryButton; } }
        internal VisualElement RepositoryWarning { get { return mRepositoryWarning; } }
        internal TextField WorkspaceNameField { get { return mWorkspaceNameField; } }
        internal VisualElement WorkspaceNameWarning { get { return mWorkspaceNameWarning; } }
        internal RadioButton DeveloperRadioButton { get { return mDeveloperRadioButton; } }
        internal RadioButton GluonRadioButton { get { return mGluonRadioButton; } }
        internal Button LearnMoreLink { get { return mLearnMoreLink; } }
        internal Button CreateWorkspaceButton { get { return mCreateWorkspaceButton; } }
        internal InlineProgressControls ProgressControls { get { return mProgressControls; } }

        internal CreateWorkspaceView(
            UVCSWindow parentWindow,
            ICreateWorkspaceListener listener,
            IPlasticWebRestApi plasticWebRestApi,
            IPlasticAPI plasticApi,
            string workspacePath)
        {
            mParentWindow = parentWindow;
            mCreateWorkspaceListener = listener;
            mWorkspacePath = workspacePath;
            mRepositoryDialogs = new LaunchRepositoryDialogs(
                parentWindow, plasticWebRestApi, plasticApi);

            BuildComponents(Application.productName);

            mWorkspaceOperations = new WorkspaceOperations(this, mProgressControls, null);

            Initialize(plasticWebRestApi, plasticApi);
        }

        internal void SetRepositoryDialogsForTesting(IRepositoryDialogs repositoryDialogs)
        {
            mRepositoryDialogs = repositoryDialogs;
        }

        internal void OnEnable()
        {
            mRepositoryField.RegisterValueChangedCallback(RepositoryField_ValueChanged);
            mWorkspaceNameField.RegisterValueChangedCallback(WorkspaceNameField_ValueChanged);
        }

        internal void OnDisable()
        {
            mRepositoryField.UnregisterValueChangedCallback(RepositoryField_ValueChanged);
            mWorkspaceNameField.UnregisterValueChangedCallback(WorkspaceNameField_ValueChanged);
        }

        void Initialize(
            IPlasticWebRestApi plasticWebRestApi,
            IPlasticAPI plasticApi)
        {
            ((IProgressControls) mProgressControls).ShowProgress(string.Empty);

            WorkspaceInfo[] allWorkspaces = null;
            IList allRepositories = null;
            string repositoryProject = null;

            string localProjectFolder = !string.IsNullOrEmpty(CloudProjectSettings.projectName)
                ? CloudProjectSettings.projectName
                : Application.productName;

            IThreadWaiter waiter = ThreadWaiter.GetWaiter(10);
            waiter.Execute(
                /*threadOperationDelegate*/ delegate
                {
                    mDefaultServer = GetDefaultServer.FromConfig(plasticWebRestApi);

                    allWorkspaces = plasticApi.GetAllWorkspacesArray();
                    allRepositories = plasticApi.GetAllRepositories(mDefaultServer, true);

                    if (OrganizationsInformation.IsUnityOrganization(mDefaultServer))
                    {
                        List<string> serverProjects = GetProjectNames.
                            FromOrganization(plasticApi, mDefaultServer);

                        if (serverProjects.Count == 0)
                        {
                            return;
                        }

                        // If any of the organization projects match in name with the local project, we select it.
                        // Otherwise, we return the first project in alphabetic order
                        repositoryProject = serverProjects.Contains(localProjectFolder)
                            ? localProjectFolder
                            : serverProjects.First();
                    }
                },
                /*afterOperationDelegate*/ delegate
                {
                    ((IProgressControls) mProgressControls).HideProgress();

                    if (waiter.Exception != null)
                    {
                        DisplayException(mProgressControls, waiter.Exception);
                        return;
                    }

                    UpdateProposedRepositoryAndWorkspace(allRepositories, repositoryProject, allWorkspaces);
                });
        }

        void UpdateProposedRepositoryAndWorkspace(
            IList repositories,
            string repositoryProject,
            WorkspaceInfo[] workspaces)
        {
            string serverSpecPart = string.Format("@{0}", ResolveServer.ToDisplayString(mDefaultServer));

            string repository = ValidRepositoryName.Get(
                string.Format("{0}{1}", mRepositoryField.value, serverSpecPart),
                repositories);

            if (repositoryProject != null)
            {
                repository = CloudProjectRepository.BuildFullyQualifiedName(
                    repositoryProject, repository);
            }

            string proposedWorkspaceName = repository.Replace(serverSpecPart, string.Empty);

            mRepositoryField.SetValueWithoutNotify(repository);
            mWorkspaceNameField.SetValueWithoutNotify(
                CreateWorkspaceDialogUserAssistant.GetNonExistingWkNameForName(
                    proposedWorkspaceName, workspaces));

            mDialogUserAssistant = CreateWorkspaceDialogUserAssistant.ForWkPathAndName(
                mWorkspacePath,
                workspaces);

            SynchronizeRepositoryAndWorkspace();
        }

        void SynchronizeRepositoryAndWorkspace()
        {
            if (mDialogUserAssistant != null)
            {
                mDialogUserAssistant.RepositoryChanged(
                    mRepositoryField.value,
                    mWorkspaceNameField.value,
                    mWorkspacePath);

                mWorkspaceNameField.SetValueWithoutNotify(
                    mDialogUserAssistant.GetProposedWorkspaceName());
            }

            UpdateValidation();
        }

        void SelectRepository(string repository)
        {
            mRepositoryField.SetValueWithoutNotify(repository);
            SynchronizeRepositoryAndWorkspace();
        }

        void CreateRepository(RepositoryCreationData data)
        {
            if (!data.Result)
                return;

            ((IProgressControls)mProgressControls).ShowProgress(
                PlasticLocalization.GetString(
                    PlasticLocalization.Name.CreatingRepository,
                    data.RepName));

            RepositoryInfo createdRepository = null;

            IThreadWaiter waiter = ThreadWaiter.GetWaiter();
            waiter.Execute(
                /*threadOperationDelegate*/ delegate
                {
                    createdRepository = PlasticGui.Plastic.API.CreateRepository(
                        data.ServerName, data.RepName);
                },
                /*afterOperationDelegate*/ delegate
                {
                    ((IProgressControls)mProgressControls).HideProgress();

                    if (waiter.Exception != null)
                    {
                        DisplayException(mProgressControls, waiter.Exception);
                        return;
                    }

                    if (createdRepository == null)
                        return;

                    SelectRepository(createdRepository.GetRepSpec().ToDisplayString());
                });
        }

        void ValidateAndCreateWorkspace()
        {
            // We need a conversion here because the actual repSpec is used during the AsyncValidation
            // to call UpdateLastUsedRepositoryPreference. Also, it is the one to be used during wk creation
            RepositorySpec repSpec = OrganizationsInformation.TryResolveRepositorySpecFromInput(
                mRepositoryField.value);

            if (repSpec == null)
            {
                ((IProgressControls) mProgressControls).ShowError(
                    PlasticLocalization.Name.UnresolvedRepository.GetString(
                        mRepositoryField.value));

                return;
            }

            mWkCreationData = new WorkspaceCreationData(
                mWorkspaceNameField.value,
                mWorkspacePath,
                repSpec.ToString(),
                mGluonRadioButton.value,
                false);

            // AsyncValidation calls IPlasticDialogCloser.CloseDialog() when the validation is ok
            WorkspaceCreationValidation.AsyncValidation(mWkCreationData, this, mProgressControls);
        }

        void IPlasticDialogCloser.CloseDialog()
        {
            ((IProgressControls) mProgressControls).ShowProgress(string.Empty);

            IThreadWaiter waiter = ThreadWaiter.GetWaiter(10);
            waiter.Execute(
                /*threadOperationDelegate*/ delegate
                {
                    RepositorySpec repSpec = new SpecGenerator().GenRepositorySpec(
                        false, mWkCreationData.Repository, CmConnection.Get().UnityOrgResolver);

                    bool repositoryExist = PlasticGui.Plastic.API.CheckRepositoryExists(
                        repSpec.Server, repSpec.Name);

                    if (!repositoryExist)
                        PlasticGui.Plastic.API.CreateRepository(repSpec.Server, repSpec.Name);
                },
                /*afterOperationDelegate*/ delegate
                {
                    ((IProgressControls)mProgressControls).HideProgress();

                    if (waiter.Exception != null)
                    {
                        DisplayException(mProgressControls, waiter.Exception);
                        return;
                    }

                    // Consolidate the version control mode for the automatic checkin
                    VCSBuiltInPlugin.SaveModeSetting();

                    mWkCreationData.Result = true;
                    mWorkspaceOperations.CreateWorkspace(mWkCreationData);

                    // the operation calls IWorkspacesRefreshableView.RefreshAndSelect
                    // when the workspace is created
                });
        }

        void IWorkspacesRefreshableView.RefreshAndSelect(WorkspaceInfo wkInfo)
        {
            GetWindowIfOpened.BranchExplorer()?.OnWorkspaceCreated(wkInfo);
            GetWindowIfOpened.Diff()?.OnWorkspaceCreated(wkInfo);

            PerformInitialCheckin.IfRepositoryIsEmpty(
                wkInfo,
                mWkCreationData.Repository,
                mWkCreationData.IsGluonWorkspace,
                PlasticGui.Plastic.API,
                mProgressControls,
                mCreateWorkspaceListener,
                mParentWindow);

            UnityCloudProjectLinkMonitor.CheckCloudProjectAlignmentAsync(wkInfo);
        }

        void RepositoryField_ValueChanged(ChangeEvent<string> e)
        {
            SynchronizeRepositoryAndWorkspace();
        }

        void WorkspaceNameField_ValueChanged(ChangeEvent<string> e)
        {
            UpdateValidation();
        }

        void BrowseRepositoryButton_Clicked()
        {
            string selectedRepository = mRepositoryDialogs.BrowseRepository(mDefaultServer);

            if (string.IsNullOrEmpty(selectedRepository))
                return;

            SelectRepository(selectedRepository);
        }

        void NewRepositoryButton_Clicked()
        {
            string repositorySpecInput = mRepositoryField.value;
            string proposedRepositoryName;
            string proposedServer;

            RepositorySpec repSpec = OrganizationsInformation.TryResolveRepositorySpecFromInput(
                repositorySpecInput);

            if (repSpec != null)
            {
                proposedRepositoryName = repSpec.Name;
                proposedServer = repSpec.Server;
            }
            else
            {
                proposedRepositoryName = ExtractRepositoryName(repositorySpecInput);
                proposedServer = mDefaultServer;
            }

            CreateRepository(mRepositoryDialogs.CreateRepository(
                proposedRepositoryName,
                proposedServer,
                mDefaultServer));
        }

        void UpdateValidation()
        {
            bool isRepositoryValid = !string.IsNullOrEmpty(mRepositoryField.value);
            bool isWorkspaceNameValid = !string.IsNullOrEmpty(mWorkspaceNameField.value);

            mRepositoryWarning.SetVisible(!isRepositoryValid);
            mWorkspaceNameWarning.SetVisible(!isWorkspaceNameValid);

            mCreateWorkspaceButtonArea.SetEnabled(isRepositoryValid && isWorkspaceNameValid);
        }

        void BuildComponents(string proposedName)
        {
            mRoot = new VisualElement();
            mRoot.style.flexGrow = 1;
            mRoot.style.paddingLeft = HORIZONTAL_MARGIN;
            mRoot.style.paddingRight = HORIZONTAL_MARGIN;
            mRoot.style.paddingTop = TOP_MARGIN;

            mRoot.Add(CreateTitleLabel());
            mRoot.Add(CreateExplanationLabel());
            mRoot.Add(CreateRepositoryArea(proposedName));
            mRoot.Add(CreateWorkspaceNameArea(proposedName));
            mRoot.Add(CreateWorkPreferenceArea());
            mRoot.Add(CreateLearnMoreArea());
            mRoot.Add(CreateCreateWorkspaceArea());

            UpdateValidation();
        }

        VisualElement CreateRepositoryArea(string proposedName)
        {
            mRepositoryField = CreateTextField(proposedName);

            mBrowseRepositoryButton = ControlBuilder.Button.CreateButton(
                "...", BrowseRepositoryButton_Clicked);
            mBrowseRepositoryButton.style.width = BROWSE_BUTTON_WIDTH;
            mBrowseRepositoryButton.style.marginLeft = REPOSITORY_BUTTONS_LEFT_MARGIN;
            mBrowseRepositoryButton.style.marginRight = 0;

            mNewRepositoryButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.NewButton.GetString(), NewRepositoryButton_Clicked);
            mNewRepositoryButton.style.width = NEW_BUTTON_WIDTH;
            mNewRepositoryButton.style.marginLeft = REPOSITORY_BUTTONS_LEFT_MARGIN;
            mNewRepositoryButton.style.marginRight = 0;

            mRepositoryWarning = CreateWarning(
                PlasticLocalization.Name.RepositoryNameEmpty.GetString());

            VisualElement result = EntriesPacker.CreateHPanel(
                CreateFieldLabel(PlasticLocalization.Name.Repository.GetString()),
                mRepositoryField,
                mBrowseRepositoryButton,
                mNewRepositoryButton,
                mRepositoryWarning);
            result.style.marginTop = FIELDS_AREA_TOP_MARGIN;
            return result;
        }

        VisualElement CreateWorkspaceNameArea(string proposedName)
        {
            mWorkspaceNameField = CreateTextField(proposedName);

            mWorkspaceNameWarning = CreateWarning(
                PlasticLocalization.Name.WorkspaceNameEmpty.GetString());

            return EntriesPacker.CreateHPanel(
                CreateFieldLabel(PlasticLocalization.Name.WorkspaceName.GetString()),
                mWorkspaceNameField,
                mWorkspaceNameWarning);
        }

        VisualElement CreateWorkPreferenceArea()
        {
            mDeveloperRadioButton = CreateRadioButton(
                PlasticLocalization.Name.WorkPreferenceAnswerUnityVCS.GetString());
            mDeveloperRadioButton.value = true;

            mGluonRadioButton = CreateRadioButton(
                PlasticLocalization.Name.WorkPreferenceAnswerGluon.GetString());

            GroupBox radioButtons = new GroupBox();
            radioButtons.style.marginLeft = RADIO_BUTTONS_LEFT_MARGIN;
            radioButtons.style.marginRight = 0;
            radioButtons.style.marginTop = RADIO_BUTTONS_TOP_MARGIN;
            radioButtons.style.marginBottom = 0;
            radioButtons.style.paddingLeft = 0;
            radioButtons.style.paddingRight = 0;
            radioButtons.style.paddingTop = 0;
            radioButtons.style.paddingBottom = 0;
            radioButtons.Add(mDeveloperRadioButton);
            radioButtons.Add(mGluonRadioButton);

            Label questionLabel = new Label(
                PlasticLocalization.Name.WorkPreferenceQuestion.GetString());
            questionLabel.style.whiteSpace = WhiteSpace.Normal;
            questionLabel.style.marginLeft = LABEL_LEFT_MARGIN;

            VisualElement result = EntriesPacker.CreateVPanel(questionLabel, radioButtons);
            result.style.marginTop = WORK_PREFERENCE_AREA_TOP_MARGIN;
            return result;
        }

        VisualElement CreateLearnMoreArea()
        {
            Label label = new Label(
                PlasticLocalization.Name.LearnMoreDifferencesUnityVCS.GetString());
            label.style.fontSize = LEARN_MORE_FONT_SIZE;
            label.style.paddingLeft = LEARN_MORE_LABEL_LEFT_PADDING;
            label.style.marginRight = 0;
            label.style.whiteSpace = WhiteSpace.Normal;
            label.style.flexShrink = 1;

            mLearnMoreLink = ControlBuilder.Button.CreateLinkLabel(
                PlasticLocalization.Name.HereLink.GetString(),
                LearnMoreLink_Clicked);
            mLearnMoreLink.style.fontSize = LEARN_MORE_FONT_SIZE;
            mLearnMoreLink.style.flexShrink = 0;

            VisualElement result = EntriesPacker.CreateHPanel(label, mLearnMoreLink);
            result.style.alignItems = Align.Center;
            result.style.marginTop = LEARN_MORE_AREA_TOP_MARGIN;
            return result;
        }

        VisualElement CreateCreateWorkspaceArea()
        {
            mCreateWorkspaceButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.CreateWorkspaceUnityVCS.GetString(),
                ValidateAndCreateWorkspace);
            mCreateWorkspaceButton.style.width = CREATE_WORKSPACE_BUTTON_WIDTH;
            mCreateWorkspaceButton.style.marginLeft = CREATE_WORKSPACE_BUTTON_LEFT_MARGIN;

            mCreateWorkspaceButtonArea = EntriesPacker.CreateVPanel(mCreateWorkspaceButton);
            mCreateWorkspaceButtonArea.style.flexShrink = 0;

            mProgressControls = new InlineProgressControls(
                new VisualElement[]
                {
                    mRepositoryField,
                    mBrowseRepositoryButton,
                    mNewRepositoryButton,
                    mWorkspaceNameField,
                    mDeveloperRadioButton,
                    mGluonRadioButton,
                    mCreateWorkspaceButton
                });
            mProgressControls.NotificationArea.style.marginLeft =
                CREATE_WORKSPACE_BUTTON_LEFT_MARGIN;
            mProgressControls.NotificationArea.style.marginTop = NOTIFICATION_AREA_TOP_MARGIN;
            mProgressControls.ProgressArea.style.marginLeft = PROGRESS_AREA_LEFT_MARGIN;

            VisualElement buttonRow = EntriesPacker.CreateHPanel(
                mCreateWorkspaceButtonArea, mProgressControls.ProgressArea);

            VisualElement result = EntriesPacker.CreateVPanel(
                buttonRow, mProgressControls.NotificationArea);
            result.style.marginTop = CREATE_WORKSPACE_AREA_TOP_MARGIN;
            return result;
        }

        static void LearnMoreLink_Clicked()
        {
            Application.OpenURL(
                PlasticLocalization.Name.PlasticSCMFullVsPartialWorkspaceLink.GetString());
        }

        static Label CreateTitleLabel()
        {
            Label result = new Label(PlasticLocalization.Name.NewWorkspace.GetString());
            result.style.unityFontStyleAndWeight = FontStyle.Bold;
            result.style.fontSize = UnityStyles.MODAL_FONT_SIZE + 1;
            result.style.whiteSpace = WhiteSpace.Normal;
            result.style.marginLeft = LABEL_LEFT_MARGIN;
            return result;
        }

        static Label CreateExplanationLabel()
        {
            Label result = new Label(
                PlasticLocalization.Name.WorkspacesExplanationLabel.GetString());
            result.style.whiteSpace = WhiteSpace.Normal;
            result.style.marginLeft = EXPLANATION_LEFT_MARGIN;
            result.style.marginTop = EXPLANATION_TOP_MARGIN;
            return result;
        }

        static Label CreateFieldLabel(string text)
        {
            Label result = new Label(text);
            result.style.width = FIELD_LABEL_WIDTH;
            result.style.marginLeft = LABEL_LEFT_MARGIN;
            result.style.flexShrink = 0;
            result.style.alignSelf = Align.Center;
            return result;
        }

        static TextField CreateTextField(string value)
        {
            TextField result = ControlBuilder.TextField.CreateTextField();
            result.value = value;
            result.style.width = TEXT_FIELD_WIDTH;
            result.style.marginLeft = 0;
            result.style.marginRight = 0;
            return result;
        }

        static RadioButton CreateRadioButton(string text)
        {
            RadioButton result = new RadioButton();
            result.text = text;
            result.style.marginLeft = 0;
            result.style.marginTop = RADIO_BUTTON_TOP_MARGIN;
            return result;
        }

        static VisualElement CreateWarning(string message)
        {
            Image icon = new Image();
            icon.image = Images.GetWarnIcon();
            icon.style.width = WARNING_ICON_SIZE;
            icon.style.height = WARNING_ICON_SIZE;
            icon.style.flexShrink = 0;

            Label label = new Label(message);
            label.style.fontSize = WARNING_FONT_SIZE;
            label.style.flexShrink = 1;

            VisualElement result = EntriesPacker.CreateHPanel(icon, label);
            result.style.alignItems = Align.Center;
            result.style.alignSelf = Align.Center;
            result.style.flexShrink = 1;
            result.style.marginLeft = ControlBuilder.Margin.DEFAULT;
            return result;
        }

        static string ExtractRepositoryName(string repositorySpec)
        {
            string[] repositoryParts = repositorySpec.Split('@');

            return repositoryParts.Length > 0 ? repositoryParts[0] : string.Empty;
        }

        static void DisplayException(
            IProgressControls progressControls,
            Exception ex)
        {
            ExceptionsHandler.LogException(
                "CreateWorkspaceView", ex);

            progressControls.ShowError(
                ExceptionsHandler.GetCorrectExceptionMessage(ex));
        }

        VisualElement mRoot;
        TextField mRepositoryField;
        Button mBrowseRepositoryButton;
        Button mNewRepositoryButton;
        VisualElement mRepositoryWarning;
        TextField mWorkspaceNameField;
        VisualElement mWorkspaceNameWarning;
        RadioButton mDeveloperRadioButton;
        RadioButton mGluonRadioButton;
        Button mLearnMoreLink;
        VisualElement mCreateWorkspaceButtonArea;
        Button mCreateWorkspaceButton;
        InlineProgressControls mProgressControls;

        IRepositoryDialogs mRepositoryDialogs;
        WorkspaceCreationData mWkCreationData;
        CreateWorkspaceDialogUserAssistant mDialogUserAssistant;
        string mDefaultServer;

        readonly WorkspaceOperations mWorkspaceOperations;
        readonly string mWorkspacePath;
        readonly ICreateWorkspaceListener mCreateWorkspaceListener;
        readonly UVCSWindow mParentWindow;

        const float HORIZONTAL_MARGIN = 30;
        const float TOP_MARGIN = 15;
        const float LABEL_LEFT_MARGIN = 3;
        const float EXPLANATION_LEFT_MARGIN = 5;
        const float EXPLANATION_TOP_MARGIN = 8;
        const float FIELDS_AREA_TOP_MARGIN = 16;
        const float FIELD_LABEL_WIDTH = 117;
        const float TEXT_FIELD_WIDTH = 375;
        const float REPOSITORY_BUTTONS_LEFT_MARGIN = 2;
        const float BROWSE_BUTTON_WIDTH = 23;
        const float NEW_BUTTON_WIDTH = 58;
        const float WARNING_ICON_SIZE = 16;
        const int WARNING_FONT_SIZE = 11;
        const float WORK_PREFERENCE_AREA_TOP_MARGIN = 13;
        const float RADIO_BUTTONS_LEFT_MARGIN = 10;
        const float RADIO_BUTTONS_TOP_MARGIN = 2;
        const float RADIO_BUTTON_TOP_MARGIN = 4;
        const float LEARN_MORE_AREA_TOP_MARGIN = 4;
        const int LEARN_MORE_FONT_SIZE = 10;
        const float LEARN_MORE_LABEL_LEFT_PADDING = 10;
        const float CREATE_WORKSPACE_AREA_TOP_MARGIN = 10;
        const float CREATE_WORKSPACE_BUTTON_WIDTH = 160;
        const float CREATE_WORKSPACE_BUTTON_LEFT_MARGIN = 2;
        const float NOTIFICATION_AREA_TOP_MARGIN = 11;
        const float PROGRESS_AREA_LEFT_MARGIN = 15;
    }
}
