using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UIElements;

using Codice.CM.Common;
using PlasticGui;
using Unity.PlasticSCM.Editor.UI.UIElements.DataGrid;
using Unity.PlasticSCM.Editor.UI.UIElements.Table;

namespace Unity.PlasticSCM.Editor.UI.UIElements.Errors
{
    internal class ErrorsPanel : VisualElement
    {
        internal Label TitleLabel { get { return mTitleLabel; } }
        internal PlasticTable<ErrorMessage> Table { get { return mErrorsTable; } }
        internal TextField ErrorTextBox { get { return mErrorTextBox; } }
        internal TwoPaneSplitView SplitView { get { return mSplitView; } }

        internal static ErrorsPanel BuildForPendingChanges()
        {
            ErrorsPanel result = new ErrorsPanel(
                PlasticLocalization.Name.ChangesCannotBeApplied.GetString(),
                UnityConstants.PENDING_CHANGES_ERRORS_TABLE_NAME,
                UnityConstants.PENDING_CHANGES_ERRORS_LEGACY_TABLE_SETTINGS_NAME,
                UnityConstants.PENDING_CHANGES_ERRORS_PANEL_SPLITTER_SETTINGS_NAME);
            result.style.flexShrink = 0;
            return result;
        }

        internal static ErrorsPanel BuildForErrorsDialog()
        {
            ErrorsPanel result = new ErrorsPanel(
                title: null,
                UnityConstants.ERRORS_DIALOG_TABLE_NAME,
                legacyTableSettingsName: null,
                UnityConstants.ERRORS_DIALOG_SPLITTER_SETTINGS_NAME);
            return result;
        }

        ErrorsPanel(
            string title,
            string tableSerializationName,
            string legacyTableSettingsName,
            string splitterSettingsName)
        {
            mSplitterSettingsName = splitterSettingsName;
            mRelativeSizes = SplitViewRelativeSizes.Load(
                splitterSettingsName,
                new float[]
                {
                    DEFAULT_TABLE_RELATIVE_SIZE,
                    DEFAULT_ERROR_TEXT_BOX_RELATIVE_SIZE
                });

            BuildComponents(title, tableSerializationName, legacyTableSettingsName);

            RegisterEvents();
        }

        internal void Fill(List<ErrorMessage> errorMessages)
        {
            ((IPlasticTable<ErrorMessage>)mErrorsTable).FillEntriesAndSelectRows(
                errorMessages, null, null);

            mErrorsTable.SelectFirstRow();

            UpdateErrorTextBox();
        }

        internal void ClearErrorTextBox()
        {
            mErrorTextBox.value = string.Empty;
        }

        internal void OnEnable()
        {
            mErrorsTable.OnEnable();

            RegisterEvents();
        }

        internal void OnDisable()
        {
            mErrorsTable.OnDisable();

            UnRegisterEvents();

            SplitterSettings.Save(mRelativeSizes, mSplitterSettingsName);
        }

        void RegisterEvents()
        {
            mErrorsTable.ListView.selectionChanged += OnErrorsTableSelectionChanged;
            mSplitView.RegisterCallback<GeometryChangedEvent>(OnSplitViewGeometryChanged);
            mSplitView.RegisterCallback<PointerCaptureOutEvent>(OnSplitViewPointerCaptureOut);
        }

        void UnRegisterEvents()
        {
            mErrorsTable.ListView.selectionChanged -= OnErrorsTableSelectionChanged;
            mSplitView.UnregisterCallback<GeometryChangedEvent>(OnSplitViewGeometryChanged);
            mSplitView.UnregisterCallback<PointerCaptureOutEvent>(OnSplitViewPointerCaptureOut);
        }

        void OnErrorsTableSelectionChanged(IEnumerable<object> selectedItems)
        {
            UpdateErrorTextBox();
        }

        void OnSplitViewGeometryChanged(GeometryChangedEvent evt)
        {
            if (evt.newRect.width <= 0 || evt.newRect.width == evt.oldRect.width)
                return;

            mSplitView.schedule.Execute(ApplyRelativeSizes);
        }

        void OnSplitViewPointerCaptureOut(PointerCaptureOutEvent evt)
        {
            mRelativeSizes = SplitViewRelativeSizes.FromSplitterDrag(
                mSplitView, evt.target, ERROR_TEXT_BOX_PANEL_INDEX, mRelativeSizes);
        }

        void ApplyRelativeSizes()
        {
            SplitViewRelativeSizes.Apply(
                mSplitView, mRelativeSizes, ERROR_TEXT_BOX_PANEL_INDEX, PANE_MIN_WIDTH);
        }

        void UpdateErrorTextBox()
        {
            mErrorTextBox.value = GetSelectedErrorText(mErrorsTable);
        }

        void BuildComponents(
            string title,
            string tableSerializationName,
            string legacyTableSettingsName)
        {
            if (title != null)
                BuildTitle(title);

            mErrorsTable = new PlasticTable<ErrorMessage>(
                ErrorsTableDefinition.BuildColumns(),
                ErrorsTableDefinition.BuildCellRenderFunction(),
                ErrorsTableDefinition.GetRowKey,
                new Dictionary<string, IComparer<ErrorMessage>>(),
                filterFunc: null,
                selectionType: SelectionType.Multiple,
                defaultSortColumnName: null,
                bDefaultAscendingSort: true,
                serializationName: tableSerializationName,
                legacySettingsName: legacyTableSettingsName,
                legacySettingsColumnNamesByIndex:
                    ErrorsTableDefinition.BuildLegacyColumnNamesByIndex(),
                rowBackground: RowBackground.Striped);
            mErrorsTable.style.minWidth = PANE_MIN_WIDTH;

            VisualElement errorTextBoxPanel = new VisualElement();
            errorTextBoxPanel.style.minWidth = PANE_MIN_WIDTH;
            errorTextBoxPanel.Add(CreateErrorTextBox());

            mSplitView = ControlBuilder.SplitView.CreateHorizontal(
                ERROR_TEXT_BOX_PANEL_INDEX, PANE_MIN_WIDTH);
            mSplitView.Add(mErrorsTable);
            mSplitView.Add(errorTextBoxPanel);
            mSplitView.style.flexGrow = 1;

            Add(mSplitView);
        }

        void BuildTitle(string title)
        {
            VisualElement separator = new VisualElement();
            separator.style.height = UnityConstants.SPLITTER_INDICATOR_HEIGHT;
            separator.style.backgroundColor = UnityStyles.Colors.Splitter;

            mTitleLabel = new Label(title);
            mTitleLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            mTitleLabel.style.color = UnityStyles.Colors.TreeLabel;
            mTitleLabel.style.marginLeft = TITLE_HORIZONTAL_MARGIN;
            mTitleLabel.style.marginTop = TITLE_VERTICAL_MARGIN;
            mTitleLabel.style.marginBottom = TITLE_VERTICAL_MARGIN;

            Add(separator);
            Add(mTitleLabel);
        }

        TextField CreateErrorTextBox()
        {
            mErrorTextBox = ControlBuilder.TextField.CreateReadOnlyTextArea();
            mErrorTextBox.style.flexGrow = 1;

            return mErrorTextBox;
        }

        static string GetSelectedErrorText(PlasticTable<ErrorMessage> errorsTable)
        {
            if (errorsTable.GetSelectedRowsCount() != 1)
                return string.Empty;

            return errorsTable.GetSelectedRow().Error;
        }

        float[] mRelativeSizes;

        Label mTitleLabel;
        PlasticTable<ErrorMessage> mErrorsTable;
        TextField mErrorTextBox;
        TwoPaneSplitView mSplitView;

        readonly string mSplitterSettingsName;

        const int ERROR_TEXT_BOX_PANEL_INDEX = 1;
        const float TITLE_HORIZONTAL_MARGIN = 4;
        const float TITLE_VERTICAL_MARGIN = 2;
        const float PANE_MIN_WIDTH = 100;
        const float DEFAULT_TABLE_RELATIVE_SIZE = 0.60f;
        const float DEFAULT_ERROR_TEXT_BOX_RELATIVE_SIZE = 0.40f;
    }
}
