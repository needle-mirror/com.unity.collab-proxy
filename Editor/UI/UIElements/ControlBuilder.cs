using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

using Codice.Client.Common;

namespace Unity.PlasticSCM.Editor.UI.UIElements
{
    internal static class Styles
    {
        internal const string DROPDOWN_ARROW_CLASS_NAME = "unity-base-popup-field__arrow";

        internal static class Toolbar
        {
            internal static void ApplyImageButtonStyle(ToolbarButton button)
            {
                button.style.width = ImageButtonWidth;
                button.style.justifyContent = Justify.Center;
                button.style.alignItems = Align.Center;
                button.style.paddingBottom = 1;
                button.focusable = false;
            }

            internal static void ApplyButtonStyle(ToolbarButton button)
            {
                button.style.unityTextAlign = TextAnchor.MiddleCenter;
                button.style.height = TextButtonHeight;
                button.style.paddingBottom = 1;
                button.focusable = false;
            }

            static StyleLength ImageButtonWidth = 28;
            static StyleLength TextButtonHeight = 20;
        }

        internal static class Button
        {
            internal static void ApplyImageButtonStyle(UnityEngine.UIElements.Button button)
            {
                button.style.justifyContent = Justify.Center;
                button.style.alignItems = Align.Center;
            }

            internal static void ApplyActionButtonStyle(UnityEngine.UIElements.Button button)
            {
                button.style.color = UnityStyles.Colors.DefaultText;
            }

            internal static void ApplyLinkLabelStyle(UnityEngine.UIElements.Button button)
            {
                button.style.color = UnityStyles.Colors.Link;
                button.style.backgroundColor = Color.clear;
                button.style.borderTopWidth = 0;
                button.style.borderBottomWidth = 0;
                button.style.borderLeftWidth = 0;
                button.style.borderRightWidth = 0;
                button.style.marginLeft = 0;
                button.style.marginRight = 0;
                button.style.paddingLeft = 0;
                button.style.paddingRight = 0;
                button.SetMouseCursor(MouseCursor.Link);
            }
        }

        internal static class Label
        {
            internal static void ApplyWarningMessageStyle(UnityEngine.UIElements.Label label)
            {
                label.style.whiteSpace = WhiteSpace.Normal;
                label.style.backgroundColor = UnityStyles.Colors.Warning;
                label.style.color = UnityStyles.Colors.WarningMessageText;
                label.style.paddingLeft = WARNING_MESSAGE_HORIZONTAL_PADDING;
                label.style.paddingRight = WARNING_MESSAGE_HORIZONTAL_PADDING;
                label.style.paddingTop = WARNING_MESSAGE_VERTICAL_PADDING;
                label.style.paddingBottom = WARNING_MESSAGE_VERTICAL_PADDING;
                label.style.marginLeft = 0;
                label.style.marginRight = 0;
                label.style.marginTop = 0;
                label.style.marginBottom = 0;
            }

            const int WARNING_MESSAGE_HORIZONTAL_PADDING = 8;
            const int WARNING_MESSAGE_VERTICAL_PADDING = 6;
        }

        internal static class TextField
        {
            internal static void ApplyReadOnlyTextAreaStyle(
                UnityEngine.UIElements.TextField textField)
            {
                VisualElement input = textField.Q(
                    className: UnityEngine.UIElements.TextField.inputUssClassName);
                input.style.backgroundColor = UnityStyles.Colors.TreeViewBackground;
                input.style.color = UnityStyles.Colors.TreeLabel;
                input.style.borderTopWidth = 0;
                input.style.borderBottomWidth = 0;
                input.style.borderLeftWidth = 0;
                input.style.borderRightWidth = 0;
            }
        }

        internal static class SplitView
        {
            internal static void ApplyHiddenDividerLineStyle(TwoPaneSplitView splitView)
            {
                VisualElement dividerLine = splitView.Q(className: DRAG_LINE_ANCHOR_CLASS_NAME);
                dividerLine.style.backgroundColor = Color.clear;
            }

            const string DRAG_LINE_ANCHOR_CLASS_NAME =
                "unity-two-pane-split-view__dragline-anchor";
        }

        internal static class SplitButton
        {
            internal static void ApplyNoMarginStyle(UnityEngine.UIElements.Button button)
            {
                button.style.marginLeft = 0;
                button.style.marginRight = 0;
                button.style.marginTop = 0;
                button.style.marginBottom = 0;
            }

            internal static void ApplyMainButtonStyle(UnityEngine.UIElements.Button button)
            {
                button.style.borderTopRightRadius = 0;
                button.style.borderBottomRightRadius = 0;
            }

            internal static void ApplyDropdownButtonStyle(UnityEngine.UIElements.Button button)
            {
                button.style.borderLeftWidth = 0;
                button.style.borderTopLeftRadius = 0;
                button.style.borderBottomLeftRadius = 0;
            }
        }

        internal static class DropDownTextField
        {
            internal static void ApplyTextFieldStyle(UnityEngine.UIElements.TextField textField)
            {
                textField.Q(className: UnityEngine.UIElements.TextField.inputUssClassName)
                    .style.paddingRight = DROPDOWN_BUTTON_WIDTH;
            }

            internal static void ApplyUnfocusedTextStyle(TextElement text)
            {
                text.style.maxWidth = new Length(100, LengthUnit.Percent);
                text.style.overflow = Overflow.Hidden;
                text.style.textOverflow = TextOverflow.Ellipsis;
            }

            internal static void ApplyFocusedTextStyle(TextElement text)
            {
                text.style.maxWidth = StyleKeyword.Null;
                text.style.overflow = StyleKeyword.Null;
                text.style.textOverflow = StyleKeyword.Null;
            }

            internal static void ApplyDropDownButtonStyle(UnityEngine.UIElements.Button button)
            {
                SplitButton.ApplyNoMarginStyle(button);
                button.focusable = false;
                button.style.position = Position.Absolute;
                button.style.right = 0;
                button.style.top = 0;
                button.style.bottom = 0;
                button.style.width = DROPDOWN_BUTTON_WIDTH;
                button.style.paddingLeft = 0;
                button.style.paddingRight = 0;
                button.style.paddingTop = 0;
                button.style.paddingBottom = 0;
                button.style.borderLeftWidth = 0;
                button.style.borderRightWidth = 0;
                button.style.borderTopWidth = 0;
                button.style.borderBottomWidth = 0;
                button.style.backgroundColor = Color.clear;
                Button.ApplyImageButtonStyle(button);
            }

            const int DROPDOWN_BUTTON_WIDTH = 16;
        }

        internal static class ButtonGroup
        {
            internal static void ApplyTopButtonStyle(UnityEngine.UIElements.Button button)
            {
                button.style.marginBottom = 0;
                button.style.borderBottomLeftRadius = 0;
                button.style.borderBottomRightRadius = 0;
            }

            internal static void ApplyBottomButtonStyle(UnityEngine.UIElements.Button button)
            {
                button.style.marginTop = 0;
                button.style.borderTopWidth = 0;
                button.style.borderTopLeftRadius = 0;
                button.style.borderTopRightRadius = 0;
            }
        }

        internal static class BrowseTextField
        {
            internal static void ApplyBrowseButtonStyle(UnityEngine.UIElements.Button button)
            {
                button.focusable = false;
                button.style.width = BROWSE_BUTTON_WIDTH;
                button.style.marginTop = 0;
                button.style.marginBottom = 0;
                button.style.marginRight = 0;
                button.style.paddingLeft = 0;
                button.style.paddingRight = 0;
                button.style.paddingTop = 0;
                button.style.paddingBottom = 0;
                button.style.unityTextAlign = TextAnchor.MiddleCenter;
            }

            const int BROWSE_BUTTON_WIDTH = 18;
        }
    }

    internal static class ControlBuilder
    {
        internal static class Margin
        {
            internal const float DEFAULT = 5f;
            internal const float DIALOG_PADDING = 25f;
            internal const float DIALOG_BUTTONS_AREA = 26f;
            internal const float DIALOG_BUTTONS_SPACING = 2f;
            internal const float DIALOG_PARAGRAPH_INDENT = 5f;
            internal const float DIALOG_LABEL_INDENT = 3f;
            internal const float DIALOG_TOGGLE_BOTTOM = 1f;
            internal const float PARAGRAPH = 14f;
        }

        internal static class Toolbar
        {
            internal static UnityEditor.UIElements.Toolbar Create()
            {
                return new UnityEditor.UIElements.Toolbar();
            }

            internal static ToolbarSearchField CreateSearchField(string tooltip = null)
            {
                ToolbarSearchField searchField = new ToolbarSearchField();
                searchField.tooltip = tooltip;
                searchField.style.width = 200;
                return searchField;
            }

            public static ToolbarButton CreateButtonLeft(string text, Action onClick)
            {
                ToolbarButton button = CreateButton(text, onClick);

                // apply a negative margin to blend with previous button
                button.style.marginRight = -1;
                return button;
            }

            public static ToolbarButton CreateButton(string text, Action onClick)
            {
                ToolbarButton button = new ToolbarButton(onClick);

                Styles.Toolbar.ApplyButtonStyle(button);

                button.text = text;
                return button;
            }

            internal static ToolbarButton CreateImageButtonLeft(
                Texture image,
                string tooltip,
                Action onClick)
            {
                ToolbarButton button = CreateImageButton(
                    image,
                    tooltip,
                    onClick);

                // apply a negative margin to blend with next button
                button.style.marginRight = -1;
                return button;
            }

            internal static ToolbarButton CreateImageButton(
                Texture image,
                string tooltip,
                Action onClick)
            {
                var button = new ToolbarButton(onClick)
                {
                    tooltip = tooltip,
                };

                var icon = new Image
                {
                    image = image,
                };

                Styles.Toolbar.ApplyImageButtonStyle(button);

                button.Add(icon);

                return button;
            }

            internal static ToolbarToggle CreateToggleLeft(
                string text,
                string tooltip)
            {
                ToolbarToggle toggle = CreateToggle(text, tooltip);

                // apply a negative margin to blend with next button
                toggle.style.marginRight = -1;
                return toggle;
            }

            internal static ToolbarToggle CreateToggle(
                string text,
                string tooltip)
            {
                ToolbarToggle toggle = new ToolbarToggle();
                toggle.text = text;
                toggle.tooltip = tooltip;
                toggle.style.unityTextAlign = TextAnchor.MiddleCenter;
                return toggle;
            }

            internal static MultiSelectDropdown CreateMultiSelectDropdownLeft(
                string labelPrefix)
            {
                MultiSelectDropdown dropdown = CreateMultiSelectDropdown(labelPrefix);

                // apply a negative margin to blend with next button
                dropdown.style.marginRight = -1;
                return dropdown;
            }

            internal static MultiSelectDropdown CreateMultiSelectDropdown(
                string labelPrefix)
            {
                return new MultiSelectDropdown(labelPrefix);
            }

            internal static EnumFilterMenu<E> CreateEnumFilterMenu<E>(
                string settingName,
                E defaultValue,
                Action<E> onSelectedAction,
                Func<E, string> getText = null,
                bool bSaveSelectedValue = true) where E : struct, Enum
            {
                return new EnumFilterMenu<E>(
                    settingName, defaultValue, onSelectedAction, getText, bSaveSelectedValue);
            }

            internal static ToolbarToggle CreateImageToggleLeft(
                Texture image,
                string tooltip)
            {
                ToolbarToggle toggle = CreateImageToggle(image, tooltip);
                toggle.style.marginRight = -1;
                return toggle;
            }

            internal static ToolbarToggle CreateImageToggle(
                Texture image,
                string tooltip)
            {
                ToolbarToggle toggle = new ToolbarToggle();
                toggle.tooltip = tooltip;

                Image icon = new Image();
                icon.image = image;
                toggle.Add(icon);

                return toggle;
            }
        }

        internal static class Button
        {
            internal static UnityEngine.UIElements.Button CreateImageButton(
                Texture image,
                string tooltip,
                System.Action onClick)
            {
                UnityEngine.UIElements.Button button = new UnityEngine.UIElements.Button(onClick)
                {
                    tooltip = tooltip,
                    focusable = false
                };

                Image icon = new Image()
                {
                    image = image,
                };

                Styles.Button.ApplyImageButtonStyle(button);

                button.Add(icon);

                return button;
            }

            public static UnityEngine.UIElements.Button CreateButton(string text, Action handler)
            {
                UnityEngine.UIElements.Button result = new UnityEngine.UIElements.Button(handler);
                result.text = text;
                return result;
            }

            internal static UnityEngine.UIElements.Button CreateLinkLabel(
                string text,
                Action handler)
            {
                UnityEngine.UIElements.Button result = new UnityEngine.UIElements.Button(handler);
                result.text = text;
                result.focusable = false;

                Styles.Button.ApplyLinkLabelStyle(result);

                return result;
            }

            public static UnityEngine.UIElements.Button CreateDropDownButton(string text, Action handler)
            {
                UnityEngine.UIElements.Button button = new UnityEngine.UIElements.Button(handler);
                button.style.flexDirection = FlexDirection.Row;

                TextElement textElement = new TextElement();
                textElement.text = text;

                VisualElement dropDownIcon = new VisualElement();
                dropDownIcon.AddToClassList(Styles.DROPDOWN_ARROW_CLASS_NAME);
                dropDownIcon.style.marginLeft = 4;

                button.Add(textElement);
                button.Add(dropDownIcon);

                return button;
            }

            internal static SplitButton CreateSplitButton(
                string text,
                Action mainAction,
                Action<DropdownMenu> populateMenuAction)
            {
                return new SplitButton(text, mainAction, populateMenuAction);
            }

            internal const float DIALOG_BUTTON_MIN_WIDTH = 80f;
            internal const float DIALOG_BUTTON_HEIGHT = 20f;
        }

        internal static class ButtonGroup
        {
            internal static UnityEngine.UIElements.Button CreateImageTopButton(
                Texture image,
                string tooltip,
                System.Action onClick)
            {
                UnityEngine.UIElements.Button button =
                    Button.CreateImageButton(image, tooltip, onClick);

                Styles.ButtonGroup.ApplyTopButtonStyle(button);

                return button;
            }

            internal static UnityEngine.UIElements.Button CreateImageBottomButton(
                Texture image,
                string tooltip,
                System.Action onClick)
            {
                UnityEngine.UIElements.Button button =
                    Button.CreateImageButton(image, tooltip, onClick);

                Styles.ButtonGroup.ApplyBottomButtonStyle(button);

                return button;
            }
        }

        internal static class Overlay
        {
            internal static VisualElement CreateAbsoluteCenteredOverlay(
                VisualElement content)
            {
                VisualElement overlay = EntriesPacker.CreateAbsoluteFillPanel(content);
                overlay.style.backgroundColor = new Color(0f, 0f, 0f, 0.2f);
                overlay.style.justifyContent = Justify.Center;
                overlay.style.alignItems = Align.Center;
                overlay.SetVisible(false);

                return overlay;
            }
        }

        internal static class Separators
        {
            internal static VisualElement CreateHorizontalSeparator()
            {
                VisualElement result = new VisualElement();
                result.style.height = 1;
                result.style.backgroundColor = UnityStyles.Colors.BarBorder;

                return result;
            }
        }

        internal static class Label
        {
            internal static UnityEngine.UIElements.Label CreateWarningMessageLabel()
            {
                UnityEngine.UIElements.Label result = new UnityEngine.UIElements.Label();
                Styles.Label.ApplyWarningMessageStyle(result);
                result.SetVisible(false);

                return result;
            }

            internal static UnityEngine.UIElements.Label CreateParagraphLabel(string text)
            {
                UnityEngine.UIElements.Label result = new UnityEngine.UIElements.Label(text);
                result.style.whiteSpace = WhiteSpace.PreWrap;
                result.style.fontSize = UnityStyles.MODAL_FONT_SIZE;
                result.style.color = UnityStyles.Colors.Paragraph;
                result.style.marginLeft = Margin.DIALOG_PARAGRAPH_INDENT;
                result.style.marginRight = Margin.DIALOG_PARAGRAPH_INDENT;
                result.style.marginBottom = Margin.PARAGRAPH;

                return result;
            }

            internal static UnityEngine.UIElements.Label CreateSelectableLabel(string text = null)
            {
                UnityEngine.UIElements.Label result = new UnityEngine.UIElements.Label();
                result.selection.isSelectable = true;
                result.SetMouseCursor(MouseCursor.Text);
                result.text = text;

                return result;
            }

            internal static VisualElement CreateMultiLinkLabel(
                MultiLinkLabelData data,
                Func<string, UnityEngine.UIElements.Label> createText,
                Func<string, Action, UnityEngine.UIElements.Button> createLink,
                List<UnityEngine.UIElements.Button> links)
            {
                VisualElement result = new VisualElement();
                result.pickingMode = PickingMode.Ignore;
                result.style.flexDirection = FlexDirection.Row;
                result.style.alignItems = Align.Center;

                string[] texts = Regex.Split(data.Text, @"\{\d+\}");

                for (int i = 0; i < texts.Length; i++)
                {
                    result.Add(createText(texts[i]));

                    if (data.LinkNames.Count <= i)
                        break;

                    UnityEngine.UIElements.Button link = createLink(
                        data.LinkNames[i],
                        (Action)data.LinkActions[i]);

                    links.Add(link);
                    result.Add(link);
        }

                return result;
            }
        }

        internal static class TextField
        {
            internal static UnityEngine.UIElements.TextField CreateTextField()
            {
                UnityEngine.UIElements.TextField result = new UnityEngine.UIElements.TextField();
                result.style.flexShrink = 1;

                return result;
            }

            internal static UnityEngine.UIElements.TextField CreateTextFieldMultiline()
            {
                UnityEngine.UIElements.TextField result = CreateTextField();
                result.multiline = true;
                result.verticalScrollerVisibility = ScrollerVisibility.Auto;
                result.style.whiteSpace = WhiteSpace.Normal;

                return result;
            }

            internal static UnityEngine.UIElements.TextField CreateReadOnlyTextArea()
            {
                UnityEngine.UIElements.TextField result = CreateTextFieldMultiline();
                result.isReadOnly = true;
                Styles.TextField.ApplyReadOnlyTextAreaStyle(result);

                return result;
            }

            internal static UnityEngine.UIElements.TextField CreatePasswordField()
            {
                UnityEngine.UIElements.TextField result = CreateTextField();
                result.isPasswordField = true;

                return result;
            }

            internal static DropDownTextField CreateDropDownTextField(
                Action<string> itemSelectedAction,
                Action<string> enterKeyAction = null)
            {
                return new DropDownTextField(itemSelectedAction, enterKeyAction);
            }

            internal static BrowseTextField CreateBrowseTextField(
                Func<string, string> browseFunc)
            {
                return new BrowseTextField(browseFunc);
            }
        }

        internal static class Toggle
        {
            internal static UnityEngine.UIElements.Toggle CreateToggle(string text)
            {
                UnityEngine.UIElements.Toggle result = new UnityEngine.UIElements.Toggle();
                result.text = text;
                result.focusable = false;

                return result;
            }
        }

        internal static class SplitView
        {
            internal static TwoPaneSplitView CreateHorizontal(
                int fixedPaneIndex, float fixedPaneStartDimension)
            {
                TwoPaneSplitView result = new TwoPaneSplitView(
                    fixedPaneIndex,
                    fixedPaneStartDimension,
                    TwoPaneSplitViewOrientation.Horizontal);
                Styles.SplitView.ApplyHiddenDividerLineStyle(result);

                return result;
    }

            internal static TwoPaneSplitView CreateVertical(
                int fixedPaneIndex, float fixedPaneStartDimension)
            {
                TwoPaneSplitView result = new TwoPaneSplitView(
                    fixedPaneIndex,
                    fixedPaneStartDimension,
                    TwoPaneSplitViewOrientation.Vertical);
                Styles.SplitView.ApplyHiddenDividerLineStyle(result);

                return result;
}
    }
}
}
