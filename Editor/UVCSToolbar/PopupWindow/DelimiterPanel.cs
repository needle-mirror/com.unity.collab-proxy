using UnityEngine.UIElements;

using Unity.PlasticSCM.Editor.UI;

namespace Unity.PlasticSCM.Editor.Toolbar.PopupWindow
{
    internal class DelimiterPanel : VisualElement
    {
        internal const int HEIGHT = 1;

        internal DelimiterPanel()
        {
            style.height = HEIGHT;
            style.flexShrink = 0;
            style.backgroundColor = UnityStyles.Colors.SplitLineColor;
        }
    }
}
