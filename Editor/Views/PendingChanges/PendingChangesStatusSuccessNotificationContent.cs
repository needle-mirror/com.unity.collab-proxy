using System;
using System.Collections.Generic;

using UnityEngine.UIElements;

using Codice.Client.Common;
using PlasticGui;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;

namespace Unity.PlasticSCM.Editor.Views.PendingChanges
{
    internal class PendingChangesStatusSuccessNotificationContent : VisualElement
    {
        internal string Text { get { return mText; } }
        internal IList<Button> Links { get { return mLinks; } }
        internal Button CopyLinkButton { get { return mCopyLinkButton; } }

        internal PendingChangesStatusSuccessNotificationContent(
            MultiLinkLabelData successMessage,
            Action copyLink)
        {
            mText = string.Format(
                successMessage.Text,
                successMessage.LinkNames.ToArray());

            CreateGUI(successMessage, copyLink);
        }

        void CreateGUI(MultiLinkLabelData successMessage, Action copyLink)
        {
            style.flexDirection = FlexDirection.Row;
            style.alignItems = Align.FlexStart;
            style.paddingLeft = CONTENT_LEFT_PADDING;

            VisualElement message = ControlBuilder.Label.CreateMultiLinkLabel(
                successMessage,
                CreateTextLabel,
                CreateLink,
                mLinks);
            message.style.marginTop = MESSAGE_TOP_MARGIN;
            Add(message);

            mCopyLinkButton = CreateCopyLinkButton(copyLink);
            Add(mCopyLinkButton);
        }

        static Label CreateTextLabel(string text)
        {
            Label result = new Label(text);
            result.style.whiteSpace = WhiteSpace.PreWrap;
            result.style.marginLeft = 0;
            result.style.marginRight = 0;
            result.style.paddingLeft = 0;
            result.style.paddingRight = 0;
            return result;
        }

        static Button CreateLink(string text, Action openLink)
        {
            Button result = ControlBuilder.Button.CreateLinkLabel(text, openLink);
            result.style.marginTop = 0;
            result.style.marginBottom = 0;
            result.style.paddingTop = 0;
            result.style.paddingBottom = 0;
            return result;
        }

        static Button CreateCopyLinkButton(Action copyLink)
        {
            Button result = ControlBuilder.Button.CreateImageButton(
                Images.GetClipboardIcon(),
                PlasticLocalization.Name.DiffLinkButtonTooltip.GetString(),
                copyLink);
            result.style.width = COPY_LINK_BUTTON_WIDTH;
            result.style.height = COPY_LINK_BUTTON_HEIGHT;
            result.style.marginLeft = COPY_LINK_BUTTON_LEFT_MARGIN;
            result.style.marginRight = 0;
            result.style.marginTop = 0;
            result.style.marginBottom = 0;
            result.style.paddingLeft = 0;
            result.style.paddingRight = 0;
            result.style.paddingTop = COPY_LINK_BUTTON_VERTICAL_PADDING;
            result.style.paddingBottom = COPY_LINK_BUTTON_VERTICAL_PADDING;
            return result;
        }

        Button mCopyLinkButton;

        readonly string mText;
        readonly List<Button> mLinks = new List<Button>();

        const int CONTENT_LEFT_PADDING = 2;
        const int COPY_LINK_BUTTON_WIDTH = 28;
        const int COPY_LINK_BUTTON_HEIGHT = 22;
        const int COPY_LINK_BUTTON_LEFT_MARGIN = 4;
        const int COPY_LINK_BUTTON_VERTICAL_PADDING = 2;
        const int MESSAGE_TOP_MARGIN = 2;
    }
}
