using System.Collections.Generic;
using System.Linq;

using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

using Codice.Client.Common;
using Codice.Client.Common.WebApi;
using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow.Home.Repositories;
using PlasticGui.WorkspaceWindow.Servers;
using Unity.PlasticSCM.Editor.Tool;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;
using Unity.PlasticSCM.Editor.UI.UIElements.Table;

using DropDownTextField = Unity.PlasticSCM.Editor.UI.UIElements.DropDownTextField;
using PlasticDialog = Unity.PlasticSCM.Editor.UI.UIElements.PlasticDialog;

namespace Unity.PlasticSCM.Editor.Views.CreateWorkspace.Dialogs
{
    internal class RepositoryExplorerDialog :
        PlasticDialog,
        KnownServersListOperations.IKnownServersList,
        FillRepositoriesTable.IGetFilterText,
        IRepositoriesViewRefreshListener
    {
        internal DropDownTextField ServerField { get { return mServerField; } }
        internal Button RefreshButton { get { return mRefreshButton; } }
        internal ToolbarSearchField SearchField { get { return mFilterEntry.SearchField; } }
        internal PlasticTable<RepositoryInfo> Table { get { return mTable; } }
        internal Button OkButton { get { return mOkButton; } }
        internal Button CancelButton { get { return mCancelButton; } }
        internal ProgressControlsForDialogs ProgressControls { get { return mProgressControls; } }

        internal static string BrowseRepository(
            EditorWindow parentWindow,
            IPlasticWebRestApi plasticWebRestApi,
            string defaultServer)
        {
            RepositoryExplorerDialog dialog = Create(
                plasticWebRestApi,
                defaultServer,
                new UnityPlasticGuiMessage(),
                IsExeAvailable.ForLocalServer());

            ResponseType dialogResult = dialog.ShowModal(parentWindow);

            if (dialogResult != ResponseType.Ok)
                return null;

            return dialog.GetSelectedRepository();
        }

        internal static RepositoryExplorerDialog Create(
            IPlasticWebRestApi plasticWebRestApi,
            string defaultServer,
            GuiMessage.IGuiMessage guiMessage,
            bool bIsLocalServerAvailable)
        {
            RepositoryExplorerDialog dialog = CreateInstance<RepositoryExplorerDialog>();
            dialog.mPlasticWebRestApi = plasticWebRestApi;
            dialog.mDefaultServer = defaultServer;
            dialog.mGuiMessage = guiMessage;
            dialog.mbIsLocalServerAvailable = bIsLocalServerAvailable;
            return dialog;
        }

        protected override float DefaultWidth
        {
            get { return DIALOG_WIDTH; }
        }

        protected override string GetTitle()
        {
            return PlasticLocalization.Name.ChooseRepositoryTitle.GetString();
        }

        protected override void BuildComponents()
        {
            SetExplanation(PlasticLocalization.Name.SelectRepositoryBelow.GetString());

            mTable = new PlasticTable<RepositoryInfo>(
                RepositoriesTableDefinition.BuildColumns(),
                RepositoriesTableDefinition.BuildCellRenderFunction(),
                RepositoriesTableDefinition.GetRowKey,
                RepositoriesTableDefinition.BuildColumnComparers(),
                RepositoriesTableDefinition.BuildFilterFunction(),
                selectionType: SelectionType.Single,
                defaultSortColumnName: RepositoriesTableDefinition.NAME_COLUMN_NAME,
                bDefaultAscendingSort: true,
                serializationName: UnityConstants.REPOSITORIES_EXPLORER_TABLE_NAME,
                legacySettingsName: UnityConstants.REPOSITORIES_LEGACY_TABLE_SETTINGS_NAME,
                legacySettingsColumnNamesByIndex:
                    RepositoriesTableDefinition.BuildLegacyColumnNamesByIndex(),
                afterItemsChangedAction: OnTableItemsChanged);
            mTable.style.height = TABLE_HEIGHT;

            mFilterEntry = new FilterEntry<RepositoryInfo>(
                mTable, rootVisualElement, bIsFilterDelayed: false);
            mFilterEntry.SearchField.style.width = SEARCH_FIELD_WIDTH;

            AddComponents(BuildToolbar(), mTable);

            mOkButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.OkButton.GetString(), OkButtonAction);
            mCancelButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.CancelButton.GetString(), CancelButtonAction);

            AddButtons(mOkButton, mCancelButton);

            mProgressControls = new ProgressControlsForDialogs(
                new VisualElement[]
                {
                    mServerField,
                    mRefreshButton,
                    mFilterEntry.SearchField,
                    mTable
                });

            AddFillPanelInButtonsArea(mProgressControls);

            AddControlConsumingEnterKey(mServerField);

            RegisterEvents();

            KnownServersListOperations.GetCombinedServers(
                true,
                new List<string>(),
                mProgressControls,
                this,
                mPlasticWebRestApi,
                CmConnection.Get().GetProfileManager());
        }

        void KnownServersListOperations.IKnownServersList.FillValues(List<string> knownServers)
        {
            if (knownServers.Contains(LocalOnlyServer.Alias) && !mbIsLocalServerAvailable)
                knownServers.Remove(LocalOnlyServer.Alias);

            List<string> servers = knownServers.Select(ResolveServer.ToDisplayString).ToList();
            servers.Sort();

            mServerField.FillItems(servers);

            Refresh();
        }

        string FillRepositoriesTable.IGetFilterText.Get()
        {
            return mFilterEntry.GetText();
        }

        void IRepositoriesViewRefreshListener.OnViewRefreshed()
        {
            mTable.SelectFirstRow();
            mTable.schedule.Execute(mTable.FocusTable);
        }

        void OnDisable()
        {
            if (mTable == null)
                return;

            UnRegisterEvents();

            mTable.OnDisable();
            mServerField.OnDisable();
        }

        void RegisterEvents()
        {
            mTable.ListView.itemsChosen += OnTableItemsChosen;
            mFilterEntry.RegisterEvents();
        }

        void UnRegisterEvents()
        {
            mTable.ListView.itemsChosen -= OnTableItemsChosen;
            mFilterEntry.UnRegisterEvents();
        }

        void OnTableItemsChosen(IEnumerable<object> chosenItems)
        {
            OkButtonAction();
        }

        void OnTableItemsChanged(IEnumerable<RepositoryInfo> rows)
        {
            if (mTable.GetSelectedRowsCount() > 0)
                return;

            mTable.SelectFirstRow();
        }

        void OnServerChosen(string server)
        {
            Refresh();
        }

        void Refresh()
        {
            string server = mServerField.TextField.value;
            string resolvedServer = OrganizationsInformation.TryResolveServerFromInput(server);

            mFillRepositoriesTable.FillTable(
                mTable,
                repositoriesToSelect: null,
                mProgressControls,
                refreshListener: this,
                new FillRepositoriesTable.SaveLastUsedServer(bSaveLastUsedServer: true),
                mGuiMessage,
                guiHelp: null,
                helpPanel: null,
                getFilterText: this,
                resolvedServer ?? server,
                isCloud: false,
                includeDeleted: false,
                isModalMode: true);
        }

        string GetSelectedRepository()
        {
            RepositoryInfo selectedRepository = mTable.GetSelectedRow();

            if (selectedRepository == null)
                return null;

            return selectedRepository.GetRepSpec().ToDisplayString();
        }

        VisualElement BuildToolbar()
        {
            mServerField = ControlBuilder.TextField.CreateDropDownTextField(
                OnServerChosen, enterKeyAction: OnServerChosen);
            mServerField.style.width = SERVER_FIELD_WIDTH;
            mServerField.TextField.SetValueWithoutNotify(
                ResolveServer.ToDisplayString(mDefaultServer) ?? string.Empty);

            mRefreshButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.RefreshButton.GetString(), Refresh);
            mRefreshButton.style.marginLeft = 0;

            Label serverLabel = new Label(
                PlasticLocalization.Name.RepositoryExplorerServerLabel.GetString());
            serverLabel.style.marginLeft = ControlBuilder.Margin.DIALOG_PARAGRAPH_INDENT;

            VisualElement spacer = new VisualElement();
            spacer.style.flexGrow = 1;

            VisualElement result = EntriesPacker.CreateHPanel(
                serverLabel,
                mServerField,
                mRefreshButton,
                spacer,
                mFilterEntry.SearchField);
            result.style.alignItems = Align.Center;
            result.style.marginBottom = 2 * ControlBuilder.Margin.DEFAULT;

            return result;
        }

        DropDownTextField mServerField;
        Button mRefreshButton;
        FilterEntry<RepositoryInfo> mFilterEntry;
        PlasticTable<RepositoryInfo> mTable;
        Button mOkButton;
        Button mCancelButton;
        ProgressControlsForDialogs mProgressControls;

        IPlasticWebRestApi mPlasticWebRestApi;
        string mDefaultServer;
        GuiMessage.IGuiMessage mGuiMessage;
        bool mbIsLocalServerAvailable;

        readonly FillRepositoriesTable mFillRepositoriesTable =
            new FillRepositoriesTable(new LocalRepositoriesProvider());

        const float DIALOG_WIDTH = 750f;
        const float TABLE_HEIGHT = 292f;
        const float SERVER_FIELD_WIDTH = 256f;
        const float SEARCH_FIELD_WIDTH = 225f;
    }
}
