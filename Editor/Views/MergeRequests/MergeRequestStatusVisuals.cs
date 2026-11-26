using System;

using UnityEngine;

using Codice.CM.Common;
using PlasticGui.WorkspaceWindow.MergeRequest;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;

namespace Unity.PlasticSCM.Editor.Views.MergeRequests
{
    internal static class MergeRequestStatusVisuals
    {
        internal static Texture GetIcon(ReviewInfo reviewInfo)
        {
            if (!reviewInfo.IsMergeRequest)
                return Images.GetCodeReviewIcon();

            return GetStatusIcon(reviewInfo.MergeRequestStatus);
        }

        internal static Texture GetStatusIcon(MergeRequestStatus status)
        {
            switch (status)
            {
                case MergeRequestStatus.Draft:
                    return Images.GetMergeRequestDraftIcon();
                case MergeRequestStatus.Open:
                    return Images.GetMergeRequestOpenIcon();
                case MergeRequestStatus.Closed:
                    return Images.GetMergeRequestClosedIcon();
                case MergeRequestStatus.Merged:
                    return Images.GetMergeRequestMergedIcon();
                default:
                    return Images.GetCodeReviewIcon();
            }
        }

        internal static string GetStatusSvgIcon(MergeRequestStatus status)
        {
            switch (status)
            {
                case MergeRequestStatus.Draft:
                    return SvgImages.GetFileName(SvgImages.Name.IconMergeRequestDraft);
                case MergeRequestStatus.Open:
                    return SvgImages.GetFileName(SvgImages.Name.IconMergeRequestOpen);
                case MergeRequestStatus.Closed:
                    return SvgImages.GetFileName(SvgImages.Name.IconMergeRequestClosed);
                case MergeRequestStatus.Merged:
                    return SvgImages.GetFileName(SvgImages.Name.IconMergeRequestMerged);
                default:
                    return null;
            }
        }

        internal static Color GetColor(MergeRequestStatus status)
        {
            switch (status)
            {
                case MergeRequestStatus.Draft:
                    return UnityStyles.Colors.MergeRequests.DraftColor;
                case MergeRequestStatus.Open:
                    return UnityStyles.Colors.MergeRequests.OpenColor;
                case MergeRequestStatus.Closed:
                    return UnityStyles.Colors.MergeRequests.ClosedColor;
                case MergeRequestStatus.Merged:
                    return UnityStyles.Colors.MergeRequests.MergedColor;
                default:
                    return UnityStyles.Colors.DefaultText;
            }
        }

        internal static Texture GetHealthIcon(MergeRequestHealth.Status health)
        {
            if (health == MergeRequestHealth.Status.Healthy)
                return Images.GetStatusBarSuccessIcon();

            if (health == MergeRequestHealth.Status.Unhealthy)
                return Images.GetCrossCircleIcon();

            return null;
        }

        internal static float GetBadgeWidth(BadgePanel measuringBadge)
        {
            float result = 0;

            foreach (MergeRequestStatus status in Enum.GetValues(typeof(MergeRequestStatus)))
            {
                result = Math.Max(
                    result,
                    measuringBadge.MeasureWidth(
                        GetStatusIcon(status), MergeRequestStatusText.Get(status)));
            }

            return Mathf.Ceil(result);
        }
    }
}
