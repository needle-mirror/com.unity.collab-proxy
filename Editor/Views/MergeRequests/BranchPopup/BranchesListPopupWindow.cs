using System;
using System.Collections.Generic;
using System.Linq;

using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

using Codice.Client.Common.Threading;
using Codice.CM.Common;
using Codice.LogWrapper;
using PlasticGui;
using PlasticGui.WorkspaceWindow.BranchesList;
using Unity.PlasticSCM.Editor.Views.BranchesList;

namespace Unity.PlasticSCM.Editor.Views.MergeRequests.BranchPopup
{
    internal class BranchesListPopupWindow : PopupWindowContent, BranchesListPanel.IClickListener
    {
        internal interface IOperations
        {
            void SelectBranch(BranchInfo branchInfo);
        }

        internal BranchesListPanel Panel { get { return mPanel; } }

        internal BranchesListPopupWindow(
            IOperations operations,
            RepositorySpec repSpec,
            List<Guid> secondaryBranchGuids,
            string secondarySectionName,
            long sourceBranchIdToSkip)
        {
            mOperations = operations;
            mRepSpec = repSpec;
            mSecondaryBranchGuids = secondaryBranchGuids;
            mSourceBranchIdToSkip = sourceBranchIdToSkip;

            mPanel = new BranchesListPanel(
                secondarySectionName,
                fetchWorkingBranch: null,
                this,
                createBranchAction: null,
                Refresh);
        }

        public override Vector2 GetWindowSize()
        {
            return new Vector2(POPUP_WIDTH, POPUP_HEIGHT);
        }

        public override void OnOpen()
        {
            mPanel.RegisterCallback<AttachToPanelEvent>(Panel_AttachedToPanel);

            editorWindow.rootVisualElement.Add(mPanel);
            mPanel.OnEnable();

            Refresh();
        }

        public override void OnClose()
        {
            mPanel.UnregisterCallback<AttachToPanelEvent>(Panel_AttachedToPanel);

            if (mKeyDownTarget != null)
            {
                mKeyDownTarget.UnregisterCallback<KeyDownEvent>(
                    OnKeyDown, TrickleDown.TrickleDown);
                mKeyDownTarget = null;
            }

            mPanel.OnDisable();
            mPanel.RemoveFromHierarchy();
        }

        public override void OnGUI(Rect rect)
        {
        }

        internal void Refresh()
        {
            mPanel.SetModel(BranchesListModel.BuildEmpty());

            BranchesListModel loadedModel = null;

            IThreadWaiter waiter = ThreadWaiter.GetWaiter(50);
            waiter.Execute(
                /*threadOperationDelegate*/ delegate
                {
                    QueryResult queryResult = PlasticGui.Plastic.API.FindQuery(
                        mRepSpec, "find branch");

                    loadedModel = BranchesListModel.FromBranches(
                        new ClassifiedBranchesList(
                            queryResult.Result[0].Cast<BranchInfo>().ToList(),
                            mSecondaryBranchGuids,
                            WellKnownGuids.MainBranch,
                            mSourceBranchIdToSkip),
                        mRepSpec);
                },
                /*afterOperationDelegate*/ delegate
                {
                    if (waiter.Exception != null)
                    {
                        mLog.ErrorFormat("Error loading branches: {0}", waiter.Exception.Message);
                        mLog.DebugFormat("Stack trace: {0}", waiter.Exception.StackTrace);

                        mPanel.SetModel(BranchesListModel.FromException(waiter.Exception));
                        return;
                    }

                    mPanel.SetModel(loadedModel);
                });
        }

        void Panel_AttachedToPanel(AttachToPanelEvent e)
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
            mOperations.SelectBranch(branchInfo);

            if (editorWindow != null)
                editorWindow.Close();
        }

        VisualElement mKeyDownTarget;

        readonly BranchesListPanel mPanel;

        readonly IOperations mOperations;
        readonly RepositorySpec mRepSpec;
        readonly List<Guid> mSecondaryBranchGuids;
        readonly long mSourceBranchIdToSkip;

        const float POPUP_WIDTH = 350;
        const float POPUP_HEIGHT = 280;

        static readonly ILog mLog = PlasticApp.GetLogger("BranchesListPopupWindow");
    }
}
