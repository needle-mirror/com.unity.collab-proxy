using System;

using UnityEngine.UIElements;

using PlasticGui;
using PlasticGui.WorkspaceWindow;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;

namespace Unity.PlasticSCM.Editor.Views.Merge.Developer
{
    internal class MergeAlreadyProcessedMessagePanel : VisualElement
    {
        internal Button PendingChangesLinkButton { get { return mPendingChangesLinkButton; } }
        internal Button PreferencesLinkButton { get { return mPreferencesLinkButton; } }

        internal MergeAlreadyProcessedMessagePanel(
            IViewSwitcher switcher,
            Action openPreferencesAction)
        {
            mSwitcher = switcher;
            mOpenPreferencesAction = openPreferencesAction;

            BuildComponents();
        }

        void OpenPendingChanges()
        {
            mSwitcher.ShowPendingChanges();
            mSwitcher.DisableMergeView();
        }

        void BuildComponents()
        {
            style.flexDirection = FlexDirection.Row;

            Label pendingChangesLabel = CreateLabel(
                PlasticLocalization.Name.MergeAlreadyProcessedOpenPendingChangesText.GetString(),
                0);

            mPendingChangesLinkButton = CreateLink(
                PlasticLocalization.Name.MergeAlreadyProcessedOpenPendingChangesLinkText
                    .GetString(),
                OpenPendingChanges);

            Label preferencesLabel = CreateLabel(
                PlasticLocalization.Name.MergeAlreadyProcessedOpenPreferencesText.GetString(),
                CHILD_LEFT_MARGIN);

            mPreferencesLinkButton = CreateLink(
                PlasticLocalization.Name.MergeAlreadyProcessedOpenPreferencesLinkText
                    .GetString(),
                mOpenPreferencesAction);

            Add(pendingChangesLabel);
            Add(mPendingChangesLinkButton);
            Add(preferencesLabel);
            Add(mPreferencesLinkButton);
        }

        static Label CreateLabel(string text, int leftMargin)
        {
            Label result = new Label(text);
            result.style.fontSize = FONT_SIZE;
            result.style.whiteSpace = WhiteSpace.NoWrap;
            result.style.color = UnityStyles.Colors.SidebarLabel;
            result.style.marginLeft = leftMargin;
            result.style.marginRight = 0;
            result.style.marginTop = 0;
            result.style.marginBottom = 0;
            result.style.paddingLeft = 0;
            result.style.paddingRight = 0;
            result.style.paddingTop = TOP_PADDING;
            result.style.paddingBottom = 0;
            return result;
        }

        static Button CreateLink(string text, Action handler)
        {
            Button result = ControlBuilder.Button.CreateLinkLabel(text, handler);
            result.style.fontSize = FONT_SIZE;
            result.style.whiteSpace = WhiteSpace.NoWrap;
            result.style.marginLeft = CHILD_LEFT_MARGIN;
            result.style.marginTop = 0;
            result.style.marginBottom = 0;
            result.style.paddingTop = TOP_PADDING;
            result.style.paddingBottom = 0;
            return result;
        }

        readonly IViewSwitcher mSwitcher;
        readonly Action mOpenPreferencesAction;

        Button mPendingChangesLinkButton;
        Button mPreferencesLinkButton;

        const int FONT_SIZE = 11;
        const int TOP_PADDING = 2;
        const int CHILD_LEFT_MARGIN = 4;
    }
}
