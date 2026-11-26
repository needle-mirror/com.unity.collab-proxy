using UnityEngine.UIElements;

using PlasticGui;

namespace Unity.PlasticSCM.Editor.UI.UIElements
{
    internal class LabelCalcTextSize : ICalcTextSize
    {
        internal LabelCalcTextSize(Label label)
        {
            mLabel = label;
        }

        float ICalcTextSize.GetTextWidth(string text)
        {
            return mLabel.MeasureTextSize(
                text,
                0, VisualElement.MeasureMode.Undefined,
                0, VisualElement.MeasureMode.Undefined).x;
        }

        readonly Label mLabel;
    }
}
