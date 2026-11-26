using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UIElements;

using Codice.CM.Common;
using PlasticGui.WorkspaceWindow.MergeRequest;
using Unity.PlasticSCM.Editor.UI.UIElements;

namespace Unity.PlasticSCM.Editor.Views.MergeRequests
{
    internal class MergeRequestTooltipPopup
    {
        internal MergeRequestTooltip Tooltip { get { return mTooltip; } }
        internal bool IsOpen { get { return mTooltipPopup.IsOpen; } }

        internal MergeRequestTooltipPopup(
            VisualElement host,
            RepositorySpec repSpec,
            TooltipPopup.PlacementMode placement,
            Action<ReviewInfo> openMergeRequestAction)
        {
            mRepSpec = repSpec;
            mOpenMergeRequestAction = openMergeRequestAction;

            mTooltip = new MergeRequestTooltip(OnMergeRequestTitleLinkClicked);
            mTooltipPopup = new TooltipPopup(host, mTooltip, placement, UpdateTooltipIfAny);
        }

        internal void OnTargetPointerEntered(
            AsyncMergeRequestLoader mergeRequestLoader,
            long branchId,
            string branchName,
            VisualElement target)
        {
            mMergeRequestLoader = mergeRequestLoader;
            mBranchId = branchId;
            mBranchName = branchName;

            mTooltipPopup.OnAnchorPointerEntered(target, branchId);
        }

        internal void OnTargetPointerEntered(
            AsyncMergeRequestLoader mergeRequestLoader,
            long branchId,
            string branchName,
            VisualElement target,
            Vector2 pointerPosition)
        {
            mMergeRequestLoader = mergeRequestLoader;
            mBranchId = branchId;
            mBranchName = branchName;

            mTooltipPopup.OnAnchorPointerEntered(target, branchId, pointerPosition);
        }

        internal void OnTargetPointerLeft()
        {
            mTooltipPopup.OnAnchorPointerLeft();
        }

        internal void Hide()
        {
            mTooltipPopup.Close();
        }

        internal void Dispose()
        {
            mTooltipPopup.Dispose();
            mTooltip.Dispose();
        }

        bool UpdateTooltipIfAny()
        {
            if (mMergeRequestLoader == null)
                return false;

            List<MergeRequestData> mergeRequests =
                mMergeRequestLoader.GetMergeRequests(mBranchId);

            if (mergeRequests.Count == 0)
                return false;

            mTooltip.SetInfo(mRepSpec, mBranchName, mergeRequests);
            return true;
        }

        void OnMergeRequestTitleLinkClicked(ReviewInfo mergeRequest)
        {
            Hide();

            mOpenMergeRequestAction(mergeRequest);
        }

        AsyncMergeRequestLoader mMergeRequestLoader;
        long mBranchId;
        string mBranchName;

        readonly MergeRequestTooltip mTooltip;
        readonly TooltipPopup mTooltipPopup;
        readonly RepositorySpec mRepSpec;
        readonly Action<ReviewInfo> mOpenMergeRequestAction;
    }
}
