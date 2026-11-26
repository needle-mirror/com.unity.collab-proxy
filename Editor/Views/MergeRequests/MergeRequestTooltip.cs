using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UIElements;

using Codice.CM.Common;
using PlasticGui.WorkspaceWindow.MergeRequest;
using Unity.PlasticSCM.Editor.Inspector.Properties.MergeRequest;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;

namespace Unity.PlasticSCM.Editor.Views.MergeRequests
{
    internal class MergeRequestTooltip : VisualElement
    {
        internal MergeRequestInfoView InfoView { get { return mInfoView; } }

        internal MergeRequestTooltip(Action<ReviewInfo> openMergeRequestAction)
        {
            mInfoView = new MergeRequestInfoView(
                openMergeRequestAction, InfoView_HeaderRepainted);

            BuildComponents(mInfoView);
        }

        internal void SetInfo(
            RepositorySpec repSpec,
            string sourceBranchName,
            List<MergeRequestData> mergeRequests)
        {
            mbHasMultipleMergeRequests = mergeRequests.Count > 1;

            float headerVerticalSpace = MergeRequestHeaderPanel.VERTICAL_SPACE;

            style.paddingTop = mbHasMultipleMergeRequests ?
                MULTIPLE_PADDING_TOP : SINGLE_PADDING_TOP - headerVerticalSpace;
            style.paddingBottom = (mbHasMultipleMergeRequests ?
                MULTIPLE_PADDING_BOTTOM : SINGLE_PADDING_BOTTOM) - headerVerticalSpace;

            mInfoView.SetInfo(repSpec, sourceBranchName, mergeRequests);

            mWidth = CalculateWidth();
            ApplyWidth();
        }

        internal void Dispose()
        {
            mInfoView.Dispose();
        }

        void InfoView_HeaderRepainted()
        {
            mWidth = CalculateWidth();

            if (mbIsWidthUpdatePending ||
                Mathf.Approximately(style.width.value.value, mWidth))
                return;

            mbIsWidthUpdatePending = true;
            schedule.Execute(ApplyPendingWidth);
        }

        void ApplyPendingWidth()
        {
            mbIsWidthUpdatePending = false;
            ApplyWidth();
        }

        void ApplyWidth()
        {
            style.width = mWidth;
        }

        float CalculateWidth()
        {
            return GetWidth(
                mbHasMultipleMergeRequests,
                mInfoView.HeaderPanel.GetPreferredWidth());
        }

        void BuildComponents(MergeRequestInfoView infoView)
        {
            style.backgroundColor = UnityStyles.Colors.InspectorHeaderBackground;
            this.SetBorder(UnityStyles.Colors.BarBorder, BORDER_WIDTH, BORDER_RADIUS);
            style.paddingLeft = PADDING_LEFT;
            style.paddingRight = PADDING_RIGHT;

            Add(infoView);
        }

        static float GetWidth(bool bHasMultiple, float preferredHeaderWidth)
        {
            if (bHasMultiple)
                return MAX_WIDTH;

            float preferredWidth = preferredHeaderWidth +
                PADDING_LEFT + PADDING_RIGHT + 2 * BORDER_WIDTH;

            return Mathf.Clamp(Mathf.Ceil(preferredWidth), SINGLE_MIN_WIDTH, MAX_WIDTH);
        }

        float mWidth;
        bool mbHasMultipleMergeRequests;
        bool mbIsWidthUpdatePending;

        readonly MergeRequestInfoView mInfoView;

        const float MAX_WIDTH = 450;
        const float SINGLE_MIN_WIDTH = 350;
        const float PADDING_LEFT = 10;
        const float PADDING_RIGHT = 10;
        const float SINGLE_PADDING_TOP = 10;
        const float SINGLE_PADDING_BOTTOM = 10;
        const float MULTIPLE_PADDING_TOP = 6;
        const float MULTIPLE_PADDING_BOTTOM = 10;
        const float BORDER_WIDTH = 1;
        const float BORDER_RADIUS = 3;
    }
}
