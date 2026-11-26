using System.Collections.Generic;
using System.IO;

using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

using Codice.Client.Common;
using Codice.Client.Common.EventTracking;
using Codice.CM.Common;
using GluonGui;
using PlasticGui;
using PlasticGui.Gluon;
using PlasticGui.WorkspaceWindow;
using Unity.PlasticSCM.Editor.AssetsOverlays;
using Unity.PlasticSCM.Editor.AssetsOverlays.Cache;
using Unity.PlasticSCM.Editor.AssetUtils;
using Unity.PlasticSCM.Editor.AssetUtils.Processor;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;
using Unity.PlasticSCM.Editor.UI.UIElements.DataGrid;

using PlasticDialog = Unity.PlasticSCM.Editor.UI.UIElements.PlasticDialog;
using PlasticTableCell = Unity.PlasticSCM.Editor.UI.UIElements.DataGrid.PlasticTableCell;

namespace Unity.PlasticSCM.Editor.AssetMenu.Dialogs
{
    internal class CheckinDialog : PlasticDialog
    {
        internal Label CommentTitleLabel { get { return mCommentTitleLabel; } }
        internal TextField CommentField { get { return mCommentField; } }
        internal Label FilesTitleLabel { get { return mFilesTitleLabel; } }
        internal ListView FileList { get { return mFileList; } }
        internal Button CheckinButton { get { return mCheckinButton; } }
        internal Button CancelButton { get { return mCancelButton; } }
        internal ProgressControlsForDialogs ProgressControls { get { return mProgressControls; } }

        internal static bool CheckinPaths(
            WorkspaceInfo wkInfo,
            List<string> paths,
            IAssetStatusCache assetStatusCache,
            bool isGluonMode,
            IWorkspaceWindow workspaceWindow,
            ViewHost viewHost,
            WorkspaceOperationsMonitor workspaceOperationsMonitor,
            IPendingChangesUpdater pendingChangesUpdater,
            ISaveAssets saveAssets,
            GuiMessage.IGuiMessage guiMessage,
            IMergeViewLauncher mergeViewLauncher,
            IGluonViewSwitcher gluonViewSwitcher)
        {
            CheckinDialog dialog = Create(
                wkInfo,
                paths,
                assetStatusCache,
                isGluonMode,
                workspaceWindow,
                viewHost,
                workspaceOperationsMonitor,
                pendingChangesUpdater,
                saveAssets,
                guiMessage,
                mergeViewLauncher,
                gluonViewSwitcher);

            return dialog.ShowModal(focusedWindow) == ResponseType.Ok;
        }

        internal static CheckinDialog Create(
            WorkspaceInfo wkInfo,
            List<string> paths,
            IAssetStatusCache assetStatusCache,
            bool isGluonMode,
            IWorkspaceWindow workspaceWindow,
            ViewHost viewHost,
            WorkspaceOperationsMonitor workspaceOperationsMonitor,
            IPendingChangesUpdater pendingChangesUpdater,
            ISaveAssets saveAssets,
            GuiMessage.IGuiMessage guiMessage,
            IMergeViewLauncher mergeViewLauncher,
            IGluonViewSwitcher gluonViewSwitcher)
        {
            MetaCache metaCache = new MetaCache();
            metaCache.Build(paths);

            CheckinDialog dialog = CreateInstance<CheckinDialog>();
            dialog.mWkInfo = wkInfo;
            dialog.mPaths = paths;
            dialog.mAssetStatusCache = assetStatusCache;
            dialog.mMetaCache = metaCache;
            dialog.mbIsGluonMode = isGluonMode;
            dialog.mWorkspaceWindow = workspaceWindow;
            dialog.mViewHost = viewHost;
            dialog.mWorkspaceOperationsMonitor = workspaceOperationsMonitor;
            dialog.mPendingChangesUpdater = pendingChangesUpdater;
            dialog.mSaveAssets = saveAssets;
            dialog.mGuiMessage = guiMessage;
            dialog.mMergeViewLauncher = mergeViewLauncher;
            dialog.mGluonViewSwitcher = gluonViewSwitcher;
            return dialog;
        }

        internal override void CancelButtonAction()
        {
            if (!mbIsCancelTrackEventSent)
            {
                TrackFeatureUseEvent.For(
                    PlasticGui.Plastic.API.GetRepositorySpec(mWkInfo),
                    TrackFeatureUseEvent.Features.UnityPackage.ContextMenuCheckinDialogCancel);

                mbIsCancelTrackEventSent = true;
            }

            base.CancelButtonAction();
        }

        protected override bool IsResizable
        {
            get { return true; }
        }

        protected override Vector2 InitialSize
        {
            get { return new Vector2(DIALOG_WIDTH, DIALOG_HEIGHT); }
        }

        protected override Vector2 MinimumSize
        {
            get { return new Vector2(DIALOG_MIN_WIDTH, DIALOG_MIN_HEIGHT); }
        }

        protected override string GetTitle()
        {
            return PlasticLocalization.Name.CheckinChanges.GetString();
        }

        protected override void BuildComponents()
        {
            mCommentTitleLabel = CreateTitle(
                PlasticLocalization.Name.CheckinOnlyComment.GetString());
            mFilesTitleLabel = CreateTitle(PlasticLocalization.Name.Files.GetString());
            mFilesTitleLabel.style.marginTop = ControlBuilder.Margin.DEFAULT;

            AddComponents(
                mCommentTitleLabel,
                CreateCommentField(),
                mFilesTitleLabel,
                CreateFileListBox());

            mCheckinButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.CheckinButton.GetString(), CheckinButtonAction);
            mCancelButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.CancelButton.GetString(), CancelButtonAction);

            AddButtons(mCheckinButton, mCancelButton);

            mProgressControls = new ProgressControlsForDialogs(
                new VisualElement[] { mCheckinButton },
                ProgressControlsForDialogs.StatusDisplay.HelpBox);

            mProgressControls.style.minHeight = ProgressControlsForDialogs.HELP_BOX_MIN_HEIGHT;

            AddLeftPanelInButtonsArea(mProgressControls);

            AddControlConsumingEnterKey(mCommentField);

            UpdateCheckinButtonEnabled();

            mCommentField.RegisterValueChangedCallback(CommentField_ValueChanged);

            mCommentField.schedule.Execute(() => mCommentField.Focus());
        }

        void OnDisable()
        {
            if (mCommentField == null)
                return;

            mCommentField.UnregisterValueChangedCallback(CommentField_ValueChanged);
        }

        void CommentField_ValueChanged(ChangeEvent<string> e)
        {
            UpdateCheckinButtonEnabled();
        }

        void CheckinButtonAction()
        {
            if (!mbIsCheckinTrackEventSent)
            {
                TrackFeatureUseEvent.For(
                    PlasticGui.Plastic.API.GetRepositorySpec(mWkInfo),
                    TrackFeatureUseEvent.Features.UnityPackage.ContextMenuCheckinDialogCheckin);

                mbIsCheckinTrackEventSent = true;
            }

            bool isCancelled;
            mSaveAssets.ForPathsWithConfirmation(
                mWkInfo.ClientPath, mPaths, mWorkspaceOperationsMonitor,
                canContinueWithDirtyScenes: true,
                out isCancelled);

            if (isCancelled)
                return;

            mbIsRunningCheckin = true;
            UpdateCheckinButtonEnabled();

            mPaths.AddRange(mMetaCache.GetExistingMeta(mPaths));

            if (mbIsGluonMode)
            {
                CheckinDialogOperations.CheckinPathsPartial(
                    mWkInfo,
                    mPaths,
                    mCommentField.value,
                    mViewHost,
                    this,
                    mGuiMessage,
                    mProgressControls,
                    mGluonViewSwitcher,
                    mPendingChangesUpdater);
                return;
            }

            CheckinDialogOperations.CheckinPaths(
                mWkInfo,
                mPaths,
                mCommentField.value,
                mWorkspaceWindow,
                this,
                mGuiMessage,
                mProgressControls,
                mMergeViewLauncher,
                mPendingChangesUpdater);
        }

        void UpdateCheckinButtonEnabled()
        {
            mCheckinButton.SetEnabled(
                !string.IsNullOrEmpty(mCommentField.value) && !mbIsRunningCheckin);
        }

        TextField CreateCommentField()
        {
            mCommentField = ControlBuilder.TextField.CreateTextFieldMultiline();
            mCommentField.style.height = COMMENT_HEIGHT;
            mCommentField.style.flexShrink = 0;
            mCommentField.style.marginLeft = 0;
            mCommentField.style.marginRight = 0;

            return mCommentField;
        }

        VisualElement CreateFileListBox()
        {
            mFileListCells = BuildFileListCells(mWkInfo, mPaths, mAssetStatusCache, mMetaCache);

            mFileList = new ListView(
                mFileListCells,
                UnityConstants.TREEVIEW_ROW_HEIGHT + EditorGUIUtility.standardVerticalSpacing,
                MakeFileRow,
                BindFileRow);
            mFileList.selectionType = SelectionType.None;
            mFileList.makeNoneElement = () => new VisualElement();
            mFileList.style.flexGrow = 1;

            VisualElement result = new VisualElement();
            result.AddToClassList(HelpBox.ussClassName);
            result.style.alignItems = Align.Stretch;
            result.style.flexGrow = 1;
            result.style.flexBasis = 0;
            result.style.marginLeft = 0;
            result.style.marginRight = 0;
            result.style.marginBottom = 0;
            result.Add(mFileList);

            return result;
        }

        void BindFileRow(VisualElement row, int index)
        {
            PlasticTableCell cell = mFileListCells[index];

            PlasticTableCellBuilder.BindCellIcon(row, cell);
            row.Q<Label>().text = cell.MainText;
        }

        static VisualElement MakeFileRow()
        {
            VisualElement row = PlasticTableCellBuilder.MakeCellContainer();
            row.style.alignItems = Align.Center;
            row.Add(PlasticTableCellBuilder.MakeCellIcon());

            Label label = new Label();
            label.style.flexShrink = 1;
            label.style.minWidth = 0;
            label.style.whiteSpace = WhiteSpace.NoWrap;
            label.style.overflow = Overflow.Hidden;
            label.style.unityTextAlign = TextAnchor.MiddleLeft;
            label.style.color = UnityStyles.Colors.TreeLabel;
            row.Add(label);

            return row;
        }

        static List<PlasticTableCell> BuildFileListCells(
            WorkspaceInfo wkInfo,
            List<string> paths,
            IAssetStatusCache assetStatusCache,
            MetaCache metaCache)
        {
            List<PlasticTableCell> result = new List<PlasticTableCell>();

            foreach (string path in paths)
            {
                if (MetaPath.IsMetaPath(path))
                    continue;

                string label = WorkspacePath.GetWorkspaceRelativePath(wkInfo.ClientPath, path);

                if (metaCache.HasMeta(path))
                    label = string.Concat(label, UnityConstants.TREEVIEW_META_LABEL);

                result.Add(new PlasticTableCell()
                {
                    MainText = label,
                    Icon = Directory.Exists(path) ?
                        Images.GetFolderIcon() :
                        Images.GetFileIcon(path),
                    OverlayIcon = DrawAssetOverlayIcon.GetOverlayIcon(
                        assetStatusCache.GetStatus(path))
                });
            }

            return result;
        }

        static Label CreateTitle(string text)
        {
            Label result = new Label(text);
            result.style.unityFontStyleAndWeight = FontStyle.Bold;
            result.style.fontSize = UnityStyles.MODAL_FONT_SIZE;
            result.style.color = UnityStyles.Colors.TreeLabel;
            result.style.marginBottom = ControlBuilder.Margin.DEFAULT;

            return result;
        }

        Label mCommentTitleLabel;
        TextField mCommentField;
        Label mFilesTitleLabel;
        ListView mFileList;
        Button mCheckinButton;
        Button mCancelButton;
        ProgressControlsForDialogs mProgressControls;

        List<PlasticTableCell> mFileListCells;

        bool mbIsRunningCheckin;
        bool mbIsCheckinTrackEventSent;
        bool mbIsCancelTrackEventSent;

        WorkspaceInfo mWkInfo;
        List<string> mPaths;
        IAssetStatusCache mAssetStatusCache;
        MetaCache mMetaCache;
        bool mbIsGluonMode;
        IWorkspaceWindow mWorkspaceWindow;
        ViewHost mViewHost;
        WorkspaceOperationsMonitor mWorkspaceOperationsMonitor;
        IPendingChangesUpdater mPendingChangesUpdater;
        ISaveAssets mSaveAssets;
        GuiMessage.IGuiMessage mGuiMessage;
        IMergeViewLauncher mMergeViewLauncher;
        IGluonViewSwitcher mGluonViewSwitcher;

        const float DIALOG_WIDTH = 700f;
        const float DIALOG_HEIGHT = 450f;
        const float DIALOG_MIN_WIDTH = 520f;
        const float DIALOG_MIN_HEIGHT = 370f;
        const float COMMENT_HEIGHT = 120f;
    }
}
