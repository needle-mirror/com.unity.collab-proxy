using System.Collections;
using System.Collections.Generic;

using UnityEditor;
using UnityEngine.UIElements;

using Codice.Client.Commands;
using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow;
using PlasticGui.WorkspaceWindow.Update;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;
using Unity.PlasticSCM.Editor.UI.UIElements.DataGrid;
using Unity.PlasticSCM.Editor.UI.UIElements.Table;

using PlasticDialog = Unity.PlasticSCM.Editor.UI.UIElements.PlasticDialog;

namespace Unity.PlasticSCM.Editor.Developer.UpdateReport
{
    internal class UpdateReportDialog :
        PlasticDialog,
        IUpdateReportDialog
    {
        internal PlasticTable<ReportLine> ReportLinesTable { get { return mReportLinesTable; } }
        internal Label ProblemLabel { get { return mProblemLabel; } }
        internal TextField ProblemTextBox { get { return mProblemTextBox; } }
        internal TwoPaneSplitView SplitView { get { return mSplitView; } }
        internal Toggle SelectAllToggle { get { return mSelectAllToggle; } }
        internal Button RetryUpdateButton { get { return mRetryUpdateButton; } }
        internal Button UpdateForcedButton { get { return mUpdateForcedButton; } }
        internal Button CloseButton { get { return mCloseButton; } }
        internal ProgressControlsForDialogs ProgressControls { get { return mProgressControls; } }

        protected override float DefaultWidth
        {
            get { return DIALOG_WIDTH; }
        }

        internal static ResponseType ShowReportDialog(
            WorkspaceInfo wkInfo,
            IList reportLines,
            EditorWindow parentWindow)
        {
            UpdateReportDialog dialog = Create(wkInfo, reportLines);

            return dialog.ShowModal(parentWindow);
        }

        internal static UpdateReportDialog Create(
            WorkspaceInfo wkInfo,
            IList reportLines)
        {
            UpdateReportDialog dialog = CreateInstance<UpdateReportDialog>();
            dialog.mWkInfo = wkInfo;
            dialog.mReportLines = reportLines;
            return dialog;
        }

        void IUpdateReportDialog.Reload()
        {
            FillReportLines();

            mReportLinesTable.SelectionActivator.SetCheckBoxStates(
                mCheckedStateManager.GetCheckedItems(), false);
        }

        protected override string GetTitle()
        {
            return PlasticLocalization.Name.UpdateResultsTitle.GetString();
        }

        protected override void BuildComponents()
        {
            mRelativeSizes = SplitViewRelativeSizes.Load(
                UnityConstants.DEVELOPER_UPDATE_REPORT_SPLITTER_SETTINGS_NAME,
                new float[] { DEFAULT_RELATIVE_SIZE, DEFAULT_RELATIVE_SIZE });

            SetExplanation(PlasticLocalization.Name.UpdateResultsError.GetString());

            mSelectAllToggle = new Toggle();
            mSelectAllToggle.text = PlasticLocalization.Name.SelectAll.GetString();
            mSelectAllToggle.style.marginTop = SELECT_ALL_TOP_MARGIN;

            AddComponents(CreateReportArea(), mSelectAllToggle);

            mRetryUpdateButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.RetryUpdate.GetString(), RetryUpdateButtonAction);
            mRetryUpdateButton.SetEnabled(false);

            mUpdateForcedButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.UpdateForced.GetString(), UpdateForcedButtonAction);
            mUpdateForcedButton.SetEnabled(false);

            mCloseButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.CloseButton.GetString(), CloseButtonAction);

            mProgressControls = new ProgressControlsForDialogs(
                new VisualElement[] { mRetryUpdateButton, mUpdateForcedButton });

            AddLeftPanelInButtonsArea(mRetryUpdateButton);
            AddLeftPanelInButtonsArea(mUpdateForcedButton);
            mRetryUpdateButton.style.height = ControlBuilder.Button.DIALOG_BUTTON_HEIGHT;
            mRetryUpdateButton.style.marginRight = ControlBuilder.Margin.DIALOG_BUTTONS_SPACING;
            mRetryUpdateButton.style.marginBottom = 0;
            mUpdateForcedButton.style.height = ControlBuilder.Button.DIALOG_BUTTON_HEIGHT;
            mUpdateForcedButton.style.marginLeft = 0;
            mUpdateForcedButton.style.marginBottom = 0;
            AddFillPanelInButtonsArea(mProgressControls);
            AddButtons(
                positiveButton: null, neutralButton: null, negativeButton: mCloseButton);

            RegisterEvents();

            FillReportLines();

            mReportLinesTable.schedule.Execute(mReportLinesTable.FocusTable);
        }

        void OnDisable()
        {
            if (mReportLinesTable == null)
                return;

            UnRegisterEvents();

            mReportLinesTable.OnDisable();

            SplitterSettings.Save(
                mRelativeSizes,
                UnityConstants.DEVELOPER_UPDATE_REPORT_SPLITTER_SETTINGS_NAME);
        }

        void RegisterEvents()
        {
            mReportLinesTable.ListView.selectionChanged += OnReportLinesTableSelectionChanged;
            mReportLinesTable.RegisterCallback<KeyDownEvent>(OnReportLinesTableKeyDown);
            mSelectAllToggle.RegisterValueChangedCallback(OnSelectAllToggleValueChanged);
            mSplitView.RegisterCallback<GeometryChangedEvent>(OnSplitViewGeometryChanged);
            mSplitView.RegisterCallback<PointerCaptureOutEvent>(OnSplitViewPointerCaptureOut);
        }

        void UnRegisterEvents()
        {
            mReportLinesTable.ListView.selectionChanged -= OnReportLinesTableSelectionChanged;
            mReportLinesTable.UnregisterCallback<KeyDownEvent>(OnReportLinesTableKeyDown);
            mSelectAllToggle.UnregisterValueChangedCallback(OnSelectAllToggleValueChanged);
            mSplitView.UnregisterCallback<GeometryChangedEvent>(OnSplitViewGeometryChanged);
            mSplitView.UnregisterCallback<PointerCaptureOutEvent>(OnSplitViewPointerCaptureOut);
        }

        void RetryUpdateButtonAction()
        {
            SelectiveUpdateOperation.SelectiveUpdate(
                mWkInfo, mReportLines, mCheckedStateManager.GetCheckedItems(),
                UpdateFlags.None, this, mProgressControls);
        }

        void UpdateForcedButtonAction()
        {
            SelectiveUpdateOperation.SelectiveUpdate(
                mWkInfo, mReportLines, mCheckedStateManager.GetCheckedItems(),
                UpdateFlags.Forced, this, mProgressControls);
        }

        void OnReportLinesTableSelectionChanged(IEnumerable<object> selectedItems)
        {
            mProblemTextBox.value = GetProblemText(mReportLinesTable);
        }

        void OnReportLinesTableKeyDown(KeyDownEvent evt)
        {
            if (KeyboardEvents.IsSpacebarPressed(evt))
            {
                ToggleSelectedReportLines();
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
            mReportLinesTable.SelectionActivator.OnCheckUncheckAllStateChanged(evt.newValue);
        }

        void OnCheckedStatesChanged()
        {
            bool bAreUpdateButtonsEnabled =
                mCheckedStateManager.HasCheckedItems() &&
                !mProgressControls.ProgressData.IsWaitingAsyncResult;

            mRetryUpdateButton.SetEnabled(bAreUpdateButtonsEnabled);
            mUpdateForcedButton.SetEnabled(bAreUpdateButtonsEnabled);
            mSelectAllToggle.SetValueWithoutNotify(
                mReportLinesTable.SelectionActivator.GetCheckUncheckAllState());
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
                mSplitView, evt.target, PROBLEM_PANEL_INDEX, mRelativeSizes);
        }

        void ApplyRelativeSizes()
        {
            SplitViewRelativeSizes.Apply(
                mSplitView, mRelativeSizes, PROBLEM_PANEL_INDEX, PANE_MIN_WIDTH);
        }

        void ToggleSelectedReportLines()
        {
            ReportLine selectedReportLine = mReportLinesTable.GetSelectedRow();

            if (selectedReportLine == null)
                return;

            mReportLinesTable.SelectionActivator.OnSelectionActivated(selectedReportLine);
        }

        void FillReportLines()
        {
            List<ReportLine> reportLines = new List<ReportLine>();

            foreach (ReportLine reportLine in mReportLines)
                reportLines.Add(reportLine);

            ((IPlasticTable<ReportLine>)mReportLinesTable).FillEntriesAndSelectRows(
                reportLines, null, null);
            mReportLinesTable.SelectFirstRow();

            mProblemTextBox.value = GetProblemText(mReportLinesTable);
        }

        VisualElement CreateReportArea()
        {
            mReportLinesTable = new PlasticTable<ReportLine>(
                UpdateReportTableDefinition.BuildColumns(),
                UpdateReportTableDefinition.BuildCellRenderFunction(mWkInfo),
                UpdateReportTableDefinition.GetRowKey,
                new Dictionary<string, IComparer<ReportLine>>(),
                filterFunc: null,
                selectionType: SelectionType.Multiple,
                defaultSortColumnName: null,
                bDefaultAscendingSort: true,
                serializationName: UnityConstants.DEVELOPER_UPDATE_REPORT_TABLE_NAME,
                legacySettingsName:
                    UnityConstants.DEVELOPER_UPDATE_REPORT_LEGACY_TABLE_SETTINGS_NAME,
                legacySettingsColumnNamesByIndex: new string[]
                {
                    UpdateReportTableDefinition.PATH_COLUMN_NAME
                },
                columnsFit: ColumnsFit.None,
                checkedStateManager: mCheckedStateManager,
                checkedStatesChangedAction: OnCheckedStatesChanged,
                getNodeNameFunc: BuildGetNodeNameFunction.ForReportLine());
            mReportLinesTable.style.minWidth = PANE_MIN_WIDTH;

            mSplitView = ControlBuilder.SplitView.CreateHorizontal(
                PROBLEM_PANEL_INDEX, PANE_MIN_WIDTH);
            mSplitView.Add(mReportLinesTable);
            mSplitView.Add(CreateProblemPanel());
            mSplitView.style.height = REPORT_AREA_HEIGHT;

            return mSplitView;
        }

        VisualElement CreateProblemPanel()
        {
            mProblemLabel = new Label(PlasticLocalization.Name.ProblemColumn.GetString());
            mProblemLabel.style.marginTop = PROBLEM_LABEL_TOP_MARGIN;
            mProblemLabel.style.marginLeft = PROBLEM_LABEL_LEFT_MARGIN;

            mProblemTextBox = ControlBuilder.TextField.CreateReadOnlyTextArea();
            mProblemTextBox.style.flexGrow = 1;

            VisualElement result = new VisualElement();
            result.style.minWidth = PANE_MIN_WIDTH;
            result.Add(mProblemLabel);
            result.Add(mProblemTextBox);

            return result;
        }

        static string GetProblemText(PlasticTable<ReportLine> reportLinesTable)
        {
            if (reportLinesTable.GetSelectedRowsCount() != 1)
                return string.Empty;

            return reportLinesTable.GetSelectedRow().Message;
        }

        float[] mRelativeSizes;

        PlasticTable<ReportLine> mReportLinesTable;
        Label mProblemLabel;
        TextField mProblemTextBox;
        TwoPaneSplitView mSplitView;
        Toggle mSelectAllToggle;
        Button mRetryUpdateButton;
        Button mUpdateForcedButton;
        Button mCloseButton;
        ProgressControlsForDialogs mProgressControls;

        WorkspaceInfo mWkInfo;
        IList mReportLines;

        readonly CheckedStateManager<ReportLine> mCheckedStateManager =
            new CheckedStateManager<ReportLine>();

        const float DIALOG_WIDTH = 810f;
        const float REPORT_AREA_HEIGHT = 200f;
        const float SELECT_ALL_TOP_MARGIN = 13f;
        const int PROBLEM_PANEL_INDEX = 1;
        const float PANE_MIN_WIDTH = 100;
        const float PROBLEM_LABEL_TOP_MARGIN = 8f;
        const float PROBLEM_LABEL_LEFT_MARGIN = 4f;
        const float DEFAULT_RELATIVE_SIZE = 0.50f;
    }
}
