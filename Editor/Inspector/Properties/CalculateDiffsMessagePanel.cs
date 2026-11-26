using System;

using UnityEngine;
using UnityEngine.UIElements;

using PlasticGui;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;

namespace Unity.PlasticSCM.Editor.Inspector.Properties
{
    internal class CalculateDiffsMessagePanel : VisualElement
    {
        internal Button CalculateDiffsButton { get { return mCalculateDiffsButton; } }

        internal CalculateDiffsMessagePanel(Action calculateDiffsButtonAction)
        {
            BuildComponents(calculateDiffsButtonAction, out mCalculateDiffsButton);
        }

        void BuildComponents(
            Action calculateDiffsButtonAction,
            out Button calculateDiffsButton)
        {
            style.flexGrow = 1;
            style.justifyContent = Justify.Center;
            style.marginLeft = CALCULATE_DIFFS_MESSAGE_PANEL_MARGIN;
            style.marginRight = CALCULATE_DIFFS_MESSAGE_PANEL_MARGIN;

            UnityEngine.UIElements.Label explanationLabel = new UnityEngine.UIElements.Label(
                PlasticLocalization.Name.MainBranchDiffDeferredExplanation.GetString());
            explanationLabel.style.whiteSpace = WhiteSpace.Normal;
            explanationLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
            explanationLabel.style.fontSize = UnityConstants.EMPTY_STATE_FONT_SIZE;
            explanationLabel.style.color = UnityStyles.Colors.DefaultText;
            explanationLabel.style.marginLeft = 0;
            explanationLabel.style.marginRight = 0;
            explanationLabel.style.paddingLeft = UnityConstants.EMPTY_STATE_HORIZONTAL_PADDING;
            explanationLabel.style.paddingRight = UnityConstants.EMPTY_STATE_HORIZONTAL_PADDING;
            explanationLabel.style.paddingTop = UnityConstants.EMPTY_STATE_VERTICAL_PADDING;
            explanationLabel.style.paddingBottom = UnityConstants.EMPTY_STATE_VERTICAL_PADDING;

            calculateDiffsButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.CalculateDiffsButton.GetString(),
                calculateDiffsButtonAction);
            calculateDiffsButton.style.width = CALCULATE_BUTTON_WIDTH;
            calculateDiffsButton.style.alignSelf = Align.Center;
            calculateDiffsButton.style.marginTop = CALCULATE_BUTTON_TOP_MARGIN;

            Add(explanationLabel);
            Add(calculateDiffsButton);
        }

        readonly Button mCalculateDiffsButton;

        const int CALCULATE_DIFFS_MESSAGE_PANEL_MARGIN = 20;
        const int CALCULATE_BUTTON_WIDTH = 150;
        const int CALCULATE_BUTTON_TOP_MARGIN = 10;
    }
}
