using System;

using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

using Codice.CM.Common;
using PlasticGui;
using Unity.PlasticSCM.Editor.Toolbar.PopupWindow.Operations;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.Views.BranchesList;

namespace Unity.PlasticSCM.Editor.Toolbar.PopupWindow
{
    internal class ControlledPopupWindow : PopupWindowContent, BranchesListPanel.IClickListener
    {
        internal interface IOperations
        {
            void ShowPendingChangesView();
            void ShowIncomingChangesView();
            void SwitchToBranch(BranchInfo branchInfo, RepositorySpec repSpec);
            void CreateBranch(string proposedBranchName);
        }

        internal MenuItemPanel CheckinMenuItem { get { return mCheckinMenuItem; } }
        internal MenuItemPanel IncomingChangesMenuItem { get { return mIncomingChangesMenuItem; } }
        internal PopupProgressBar ProgressBar { get { return mProgressBar; } }
        internal BranchesListPanel Panel { get { return mPanel; } }

        internal ControlledPopupWindow(
            IOperations operations,
            Action<ControlledPopupWindow> refreshBranches,
            Func<BranchInfo> fetchWorkingBranch,
            Action repaintToolbar)
        {
            mOperations = operations;
            mRefreshBranches = refreshBranches;
            mRepaintToolbar = repaintToolbar;

            BuildComponents(
                fetchWorkingBranch,
                out mContent,
                out mCheckinMenuItem,
                out mIncomingChangesMenuItem,
                out mProgressBar,
                out mPanel);
        }

        public override Vector2 GetWindowSize()
        {
            return new Vector2(POPUP_WIDTH, POPUP_HEIGHT);
        }

        public override void OnOpen()
        {
            mContent.RegisterCallback<AttachToPanelEvent>(Content_AttachedToPanel);

            editorWindow.rootVisualElement.Add(mContent);

            mCheckinMenuItem.RegisterEvents();
            mIncomingChangesMenuItem.RegisterEvents();
            mPanel.OnEnable();
        }

        public override void OnClose()
        {
            mContent.UnregisterCallback<AttachToPanelEvent>(Content_AttachedToPanel);

            if (mKeyDownTarget != null)
            {
                mKeyDownTarget.UnregisterCallback<KeyDownEvent>(
                    OnKeyDown, TrickleDown.TrickleDown);
                mKeyDownTarget = null;
            }

            mCheckinMenuItem.UnRegisterEvents();
            mIncomingChangesMenuItem.UnRegisterEvents();
            mPanel.OnDisable();
            mProgressBar.Hide();
            mContent.RemoveFromHierarchy();

            mRepaintToolbar();
        }

        public override void OnGUI(Rect rect)
        {
#if UNITY_EDITOR_WIN && !UNITY_6000_3_OR_NEWER
            if (ToolbarMouseBoundary.IsAboveToolbar(rect, Event.current.mousePosition))
            {
                editorWindow.Close();
                return;
            }

            editorWindow.Repaint();
#endif
        }

        internal void ShowProgressBarAfterDelay()
        {
            mProgressBar.ShowAfterDelay();
        }

        internal void HideProgressBar()
        {
            mProgressBar.Hide();
        }

        internal void SetModel(BranchesListModel model)
        {
            mModel = model == null ? BranchesListModel.BuildEmpty() : model;

            mPanel.SetModel(mModel);
        }

        void Content_AttachedToPanel(AttachToPanelEvent e)
        {
            mKeyDownTarget = e.destinationPanel.visualTree;
            mKeyDownTarget.RegisterCallback<KeyDownEvent>(
                OnKeyDown, TrickleDown.TrickleDown);
        }

        void OnKeyDown(KeyDownEvent e)
        {
            if (e.keyCode != KeyCode.Escape)
                return;

            editorWindow.Close();
        }

        void BranchesListPanel.IClickListener.OnBranchClicked(BranchInfo branchInfo)
        {
            mOperations.SwitchToBranch(branchInfo, mModel.RepSpec);

            if (editorWindow != null)
                editorWindow.Close();
        }

        void ShowPendingChangesView()
        {
            ExecuteAndClosePopup(mOperations.ShowPendingChangesView);
        }

        void ShowIncomingChangesView()
        {
            ExecuteAndClosePopup(mOperations.ShowIncomingChangesView);
        }

        void CreateBranch(string proposedBranchName)
        {
            ExecuteAndClosePopup(() => mOperations.CreateBranch(proposedBranchName));
        }

        void RefreshBranches()
        {
            mRefreshBranches(this);
        }

        void ExecuteAndClosePopup(Action action)
        {
            editorWindow.Close();
            EditorDispatcher.Dispatch(action);
        }

        void BuildComponents(
            Func<BranchInfo> fetchWorkingBranch,
            out VisualElement content,
            out MenuItemPanel checkinMenuItem,
            out MenuItemPanel incomingChangesMenuItem,
            out PopupProgressBar progressBar,
            out BranchesListPanel panel)
        {
            checkinMenuItem = new MenuItemPanel(
                PlasticLocalization.Name.CheckinPendingChanges.GetString(),
                Images.GetPendingChangesIcon(),
                ToolbarOperationsShortcut.GetPendingChangesShortcutString(),
                ShowPendingChangesView);

            incomingChangesMenuItem = new MenuItemPanel(
                PlasticLocalization.Name.ViewIncomingChanges.GetString(),
                Images.GetOutOfSyncIcon(),
                ToolbarOperationsShortcut.GetIncomingChangesShortcutString(),
                ShowIncomingChangesView);

            progressBar = new PopupProgressBar();

            DelimiterPanel delimiter = new DelimiterPanel();
            delimiter.Add(progressBar);

            panel = new BranchesListPanel(
                PlasticLocalization.Name.RecentBranchesSection.GetString(),
                fetchWorkingBranch,
                this,
                CreateBranch,
                RefreshBranches);

            content = new VisualElement();
            content.style.flexGrow = 1;
            content.style.paddingTop = TOP_PADDING;
            content.Add(checkinMenuItem);
            content.Add(incomingChangesMenuItem);
            content.Add(delimiter);
            content.Add(panel);
        }

        VisualElement mKeyDownTarget;
        BranchesListModel mModel = BranchesListModel.BuildEmpty();

        readonly VisualElement mContent;
        readonly MenuItemPanel mCheckinMenuItem;
        readonly MenuItemPanel mIncomingChangesMenuItem;
        readonly PopupProgressBar mProgressBar;
        readonly BranchesListPanel mPanel;

        readonly IOperations mOperations;
        readonly Action<ControlledPopupWindow> mRefreshBranches;
        readonly Action mRepaintToolbar;

        const float POPUP_WIDTH = 375;
        const float POPUP_HEIGHT = 425;
        const int TOP_PADDING = 1;
    }
}
