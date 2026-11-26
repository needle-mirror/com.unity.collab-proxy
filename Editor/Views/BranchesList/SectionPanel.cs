using UnityEngine;
using UnityEngine.UIElements;

using Unity.PlasticSCM.Editor.UI;

namespace Unity.PlasticSCM.Editor.Views.BranchesList
{
    internal class SectionPanel : VisualElement
    {
        internal Label NameLabel { get { return mNameLabel; } }

        internal SectionPanel()
        {
            BuildComponents(out mNameLabel);
        }

        internal void UpdateSectionName(string sectionName)
        {
            mNameLabel.text = sectionName;
        }

        void BuildComponents(out Label nameLabel)
        {
            nameLabel = new Label();
            nameLabel.style.color = UnityStyles.Colors.DefaultText;
            nameLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            nameLabel.style.unityTextAlign = TextAnchor.MiddleLeft;
            nameLabel.style.flexGrow = 1;
            nameLabel.style.marginLeft = 0;
            nameLabel.style.paddingLeft = PADDING;

            style.height = ROW_HEIGHT;
            Add(nameLabel);
        }

        readonly Label mNameLabel;

        const int ROW_HEIGHT = 26;
        const int PADDING = 8;
    }
}
