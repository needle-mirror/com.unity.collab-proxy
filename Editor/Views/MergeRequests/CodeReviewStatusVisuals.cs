using UnityEngine;

using Codice.CM.Common;
using Unity.PlasticSCM.Editor.UI;

namespace Unity.PlasticSCM.Editor.Views.MergeRequests
{
    internal static class CodeReviewStatusVisuals
    {
        internal static Texture GetIcon(CodeReviewStatus status)
        {
            switch (status)
            {
                case CodeReviewStatus.Reviewed:
                    return Images.GetReviewedIcon();
                case CodeReviewStatus.ReworkRequired:
                    return Images.GetReworkRequiredIcon();
                default:
                    return Images.GetUnderReviewIcon();
            }
        }
    }
}
