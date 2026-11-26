using UnityEditor;
using UnityEngine.UIElements;

namespace Unity.PlasticSCM.Editor.Inspector.Properties
{
    internal static class BuildPropertiesFoldout
    {
        internal static Foldout Element(string title, string foldoutStateKey)
        {
            Foldout result = new Foldout();
            result.text = title;
            result.SetValueWithoutNotify(
                SessionState.GetBool(foldoutStateKey, defaultValue: true));
            result.contentContainer.style.marginLeft = 0;

            Toggle header = result.Q<Toggle>(className: Foldout.toggleUssClassName);
            header.style.marginLeft = 0;
            header.style.marginRight = HEADER_MARGIN_RIGHT;
            header.style.marginTop = 0;
            header.style.marginBottom = 0;
            header.Q(className: Toggle.checkmarkUssClassName).style.marginRight =
                CHECKMARK_SPACING;
            header.Q(className: Toggle.textUssClassName).style.marginLeft = 0;

            return result;
        }

        internal const float CHECKMARK_SPACING = 2;

        const float HEADER_MARGIN_RIGHT = 4;
    }
}
