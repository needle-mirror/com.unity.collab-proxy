using System;
using System.Collections.Generic;

using UnityEditor;
using UnityEngine.UIElements;

using Codice.CM.Common;
using GluonGui.WorkspaceWindow.Views.WorkspaceExplorer.Explorer;
using PlasticGui;
using PlasticGui.WorkspaceWindow;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;
using Unity.PlasticSCM.Editor.UI.UIElements.DataGrid;
using Unity.PlasticSCM.Editor.UI.UIElements.Errors;
using Unity.PlasticSCM.Editor.UI.UIElements.Table;

using PlasticDialog = Unity.PlasticSCM.Editor.UI.UIElements.PlasticDialog;

namespace Unity.PlasticSCM.Editor.Gluon.UpdateReport
{
    internal class UpdateReportDialog : PlasticDialog
    {
        internal PlasticTable<ErrorMessage> ErrorsTable { get { return mErrorsTable; } }
        internal TextField ErrorDetailsTextBox { get { return mErrorDetailsTextBox; } }
        internal TwoPaneSplitView SplitView { get { return mSplitView; } }
        internal Toggle SelectAllToggle { get { return mSelectAllToggle; } }
        internal Button UpdateForcedButton { get { return mUpdateForcedButton; } }
        internal Button CloseButton { get { return mCloseButton; } }

        protected override float DefaultWidth
        {
            get { return DIALOG_WIDTH; }
        }

        internal static UpdateReportResult ShowUpdateReport(
            WorkspaceInfo wkInfo,
            List<ErrorMessage> errors,
            EditorWindow parentWindow)
        {
            UpdateReportDialog dialog = Create(wkInfo, errors);

            ResponseType dialogResult = dialog.ShowModal(parentWindow);

            UpdateReportResult result = dialog.GetUpdateReportResult();
            result.Result = dialogResult == ResponseType.Ok;
            return result;
        }

        internal static UpdateReportDialog Create(
            WorkspaceInfo wkInfo,
            List<ErrorMessage> errors)
        {
            UpdateReportDialog dialog = CreateInstance<UpdateReportDialog>();
            dialog.mWkInfo = wkInfo;
            dialog.mErrors = errors;
            return dialog;
        }

        protected override string GetTitle()
        {
            return PlasticLocalization.Name.UpdateResultsTitle.GetString();
        }

        protected override void BuildComponents()
        {
            mRelativeSizes = SplitViewRelativeSizes.Load(
                UnityConstants.GLUON_UPDATE_REPORT_SPLITTER_SETTINGS_NAME,
                new float[] { DEFAULT_RELATIVE_SIZE, DEFAULT_RELATIVE_SIZE });

            SetExplanation(PlasticLocalization.Name.UpdateResultsExplanation.GetString());

            AddComponents(CreateReportArea());

            mSelectAllToggle = new Toggle();
            mSelectAllToggle.text = PlasticLocalization.Name.SelectAll.GetString();

            mUpdateForcedButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.UpdateForced.GetString(), OkButtonAction);
            mUpdateForcedButton.SetEnabled(false);

            mCloseButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.CloseButton.GetString(), CancelButtonAction);

            AddLeftPanelInButtonsArea(mSelectAllToggle);
            AddButtons(mUpdateForcedButton, mCloseButton);

            RegisterEvents();

            ((IPlasticTable<ErrorMessage>)mErrorsTable).FillEntriesAndSelectRows(
                mErrors, null, null);
            mErrorsTable.SelectFirstRow();

            mErrorsTable.schedule.Execute(mErrorsTable.FocusTable);
        }

        void OnDisable()
        {
            if (mErrorsTable == null)
                return;

            UnRegisterEvents();

            mErrorsTable.OnDisable();

            SplitterSettings.Save(
                mRelativeSizes,
                UnityConstants.GLUON_UPDATE_REPORT_SPLITTER_SETTINGS_NAME);
        }

        void RegisterEvents()
        {
            mErrorsTable.ListView.selectionChanged += OnErrorsTableSelectionChanged;
            mErrorsTable.RegisterCallback<KeyDownEvent>(OnErrorsTableKeyDown);
            mSelectAllToggle.RegisterValueChangedCallback(OnSelectAllToggleValueChanged);
            mSplitView.RegisterCallback<GeometryChangedEvent>(OnSplitViewGeometryChanged);
            mSplitView.RegisterCallback<PointerCaptureOutEvent>(OnSplitViewPointerCaptureOut);
        }

        void UnRegisterEvents()
        {
            mErrorsTable.ListView.selectionChanged -= OnErrorsTableSelectionChanged;
            mErrorsTable.UnregisterCallback<KeyDownEvent>(OnErrorsTableKeyDown);
            mSelectAllToggle.UnregisterValueChangedCallback(OnSelectAllToggleValueChanged);
            mSplitView.UnregisterCallback<GeometryChangedEvent>(OnSplitViewGeometryChanged);
            mSplitView.UnregisterCallback<PointerCaptureOutEvent>(OnSplitViewPointerCaptureOut);
        }

        void OnErrorsTableSelectionChanged(IEnumerable<object> selectedItems)
        {
            mErrorDetailsTextBox.value = GetErrorDetailsText(mErrorsTable);
        }

        void OnErrorsTableKeyDown(KeyDownEvent evt)
        {
            if (KeyboardEvents.IsSpacebarPressed(evt))
            {
                ToggleSelectedErrors();
                evt.imguiEvent?.Use();
                evt.StopPropagation();
                return;
            }

            if (KeyboardEvents.IsSpacebarCharacter(evt))
            {
                evt.imguiEvent?.Use();
                evt.StopPropagation();
            }
        }

        void OnSelectAllToggleValueChanged(ChangeEvent<bool> evt)
        {
            mErrorsTable.SelectionActivator.OnCheckUncheckAllStateChanged(evt.newValue);
        }

        void OnCheckedStatesChanged()
        {
            mUpdateForcedButton.SetEnabled(mCheckedStateManager.HasCheckedItems());
            mSelectAllToggle.SetValueWithoutNotify(
                mErrorsTable.SelectionActivator.GetCheckUncheckAllState());
        }

        void OnSplitViewGeometryChanged(GeometryChangedEvent evt)
        {
            if (evt.newRect.width <= 0)
                return;

            mSplitView.UnregisterCallback<GeometryChangedEvent>(OnSplitViewGeometryChanged);

            mSplitView.schedule.Execute(ApplyRelativeSizes);
        }

        void OnSplitViewPointerCaptureOut(PointerCaptureOutEvent evt)
        {
            mRelativeSizes = SplitViewRelativeSizes.FromSplitterDrag(
                mSplitView, evt.target, ERROR_DETAILS_PANEL_INDEX, mRelativeSizes);
        }

        void ApplyRelativeSizes()
        {
            SplitViewRelativeSizes.Apply(
                mSplitView, mRelativeSizes, ERROR_DETAILS_PANEL_INDEX, PANE_MIN_WIDTH);
        }

        void ToggleSelectedErrors()
        {
            ErrorMessage selectedError = mErrorsTable.GetSelectedRow();

            if (selectedError == null)
                return;

            mErrorsTable.SelectionActivator.OnSelectionActivated(selectedError);
        }

        UpdateReportResult GetUpdateReportResult()
        {
            UpdateReportResult result = new UpdateReportResult();
            result.UpdateForcedPaths = new List<string>();
            result.UnaffectedErrors = new List<ErrorMessage>();

            foreach (ErrorMessage error in mErrors)
            {
                if (mCheckedStateManager.GetCheckedValue(error))
                {
                    result.UpdateForcedPaths.Add(error.Path);
                    continue;
                }

                result.UnaffectedErrors.Add(error);
            }

            return result;
        }

        VisualElement CreateReportArea()
        {
            mErrorsTable = new PlasticTable<ErrorMessage>(
                UpdateReportTableDefinition.BuildColumns(),
                UpdateReportTableDefinition.BuildCellRenderFunction(mWkInfo),
                ErrorsTableDefinition.GetRowKey,
                new Dictionary<string, IComparer<ErrorMessage>>(),
                filterFunc: null,
                selectionType: SelectionType.Multiple,
                defaultSortColumnName: null,
                bDefaultAscendingSort: true,
                serializationName: UnityConstants.GLUON_UPDATE_REPORT_TABLE_NAME,
                legacySettingsName: UnityConstants.GLUON_UPDATE_REPORT_LEGACY_TABLE_SETTINGS_NAME,
                legacySettingsColumnNamesByIndex: new string[]
                {
                    UpdateReportTableDefinition.PATH_COLUMN_NAME
                },
                columnsFit: ColumnsFit.None,
                checkedStateManager: mCheckedStateManager,
                checkedStatesChangedAction: OnCheckedStatesChanged,
                getNodeNameFunc: BuildGetNodeNameFunction.ForErrorMessage());
            mErrorsTable.style.minWidth = PANE_MIN_WIDTH;

            VisualElement errorDetailsPanel = new VisualElement();
            errorDetailsPanel.style.minWidth = PANE_MIN_WIDTH;
            errorDetailsPanel.Add(CreateErrorDetailsTextBox());

            mSplitView = ControlBuilder.SplitView.CreateHorizontal(
                ERROR_DETAILS_PANEL_INDEX, PANE_MIN_WIDTH);
            mSplitView.Add(mErrorsTable);
            mSplitView.Add(errorDetailsPanel);
            mSplitView.style.height = SPLIT_VIEW_HEIGHT;

            return mSplitView;
        }

        TextField CreateErrorDetailsTextBox()
        {
            mErrorDetailsTextBox = new TextField();
            mErrorDetailsTextBox.multiline = true;
            mErrorDetailsTextBox.isReadOnly = true;
            mErrorDetailsTextBox.verticalScrollerVisibility = ScrollerVisibility.Auto;
            mErrorDetailsTextBox.style.whiteSpace = WhiteSpace.Normal;
            mErrorDetailsTextBox.style.flexGrow = 1;

            return mErrorDetailsTextBox;
        }

        static string GetErrorDetailsText(PlasticTable<ErrorMessage> errorsTable)
        {
            if (errorsTable.GetSelectedRowsCount() != 1)
                return string.Empty;

            ErrorMessage selectedError = errorsTable.GetSelectedRow();

            return string.Format("{0}:{1}{2}",
                selectedError.Path,
                Environment.NewLine,
                selectedError.Error);
        }

        float[] mRelativeSizes;

        PlasticTable<ErrorMessage> mErrorsTable;
        TextField mErrorDetailsTextBox;
        TwoPaneSplitView mSplitView;
        Toggle mSelectAllToggle;
        Button mUpdateForcedButton;
        Button mCloseButton;

        WorkspaceInfo mWkInfo;
        List<ErrorMessage> mErrors;

        readonly CheckedStateManager<ErrorMessage> mCheckedStateManager =
            new CheckedStateManager<ErrorMessage>();

        const float DIALOG_WIDTH = 800f;
        const float SPLIT_VIEW_HEIGHT = 273f;
        const int ERROR_DETAILS_PANEL_INDEX = 1;
        const float PANE_MIN_WIDTH = 100;
        const float DEFAULT_RELATIVE_SIZE = 0.50f;
    }
}
