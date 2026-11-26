using System;

using UnityEngine;
using UnityEngine.UIElements;

using PlasticGui;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;

namespace Unity.PlasticSCM.Editor.Views.BranchesList
{
    internal class ErrorPanel : VisualElement
    {
        internal Image ErrorDetailsIcon { get { return mErrorDetailsIcon; } }
        internal Button RetryButton { get { return mRetryButton; } }

        internal ErrorPanel(Action retryAction)
        {
            mRetryAction = retryAction;

            BuildComponents(out mErrorDetailsIcon, out mRetryButton);
        }

        internal void SetError(Exception exception)
        {
            mRetryButton.SetEnabled(true);
            mErrorDetailsIcon.tooltip = exception.Message;
        }

        void RetryButton_Clicked()
        {
            mRetryButton.SetEnabled(false);
            mRetryAction();
        }

        void BuildComponents(out Image errorDetailsIcon, out Button retryButton)
        {
            Label titleLabel = new Label(
                PlasticLocalization.Name.CannotLoadBranches.GetString());
            titleLabel.style.color = UnityStyles.Colors.DefaultText;
            titleLabel.style.unityFontStyleAndWeight = FontStyle.Bold;

            errorDetailsIcon = new Image();
            errorDetailsIcon.image = Images.GetInfoDialogIcon();
            errorDetailsIcon.style.width = ICON_SIZE;
            errorDetailsIcon.style.height = ICON_SIZE;
            errorDetailsIcon.style.flexShrink = 0;

            VisualElement titleRow = EntriesPacker.CreateHPanel(titleLabel, errorDetailsIcon);
            titleRow.style.alignItems = Align.Center;
            titleRow.style.justifyContent = Justify.Center;

            Label explanationLabel = new Label(
                PlasticLocalization.Name.CannotLoadBranchesExplanation.GetString());
            explanationLabel.style.color = UnityStyles.Colors.DefaultText;
            explanationLabel.style.whiteSpace = WhiteSpace.Normal;
            explanationLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
            explanationLabel.style.paddingLeft = EXPLANATION_HORIZONTAL_PADDING;
            explanationLabel.style.paddingRight = EXPLANATION_HORIZONTAL_PADDING;

            retryButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.RetryButton.GetString(),
                RetryButton_Clicked);
            retryButton.style.alignSelf = Align.Center;

            style.position = Position.Absolute;
            style.left = 0;
            style.right = 0;
            style.top = 0;
            style.bottom = 0;
            style.justifyContent = Justify.Center;

            Add(titleRow);
            Add(explanationLabel);
            Add(retryButton);
        }

        readonly Image mErrorDetailsIcon;
        readonly Button mRetryButton;
        readonly Action mRetryAction;

        const int ICON_SIZE = 16;
        const int EXPLANATION_HORIZONTAL_PADDING = 15;
    }
}
