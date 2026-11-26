using System;

using UnityEngine;
using UnityEngine.UIElements;

using PlasticGui;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;

namespace Unity.PlasticSCM.Editor
{
    internal class AIAssistantSkillBanner
    {
        internal VisualElement Root { get { return mRoot; } }
        internal Label MessageLabel { get { return mMessageLabel; } }
        internal Button SkillsSettingsLink { get { return mSkillsSettingsLink; } }
        internal Button CloseButton { get { return mCloseButton; } }
        internal bool IsVisible { get; private set; }

        internal AIAssistantSkillBanner()
        {
            BuildComponents();
        }

        internal void Refresh()
        {
            string skillFilePath = AIAssistantSkillStatus.GetSkillFilePath();

            SetIsVisible(ShouldBeVisible(
                AIAssistantSkillStatus.IsAssistantInstalled(),
                AIAssistantSkillStatus.IsSkillAllowed(),
                skillFilePath,
                StringSetting.Load(
                    UnityConstants.AI_ASSISTANT_SKILL_BANNER_DISMISSED_KEY_NAME,
                    string.Empty)));
        }

        internal void SetIsVisibleForTesting(bool bIsVisible)
        {
            SetIsVisible(bIsVisible);
        }

        // The dismissal stores the skill path instead of a flag. Assistant keys its allow state
        // on the path of SKILL.md, which changes when the package is updated, so it drops the
        // skill back to Deny. Comparing paths brings the banner back once after an update
        // instead of leaving the integration silently switched off.
        internal static bool ShouldBeVisible(
            bool isAssistantInstalled,
            bool isSkillAllowed,
            string skillPath,
            string dismissedSkillPath)
        {
            if (!isAssistantInstalled)
                return false;

            if (isSkillAllowed)
                return false;

            if (string.IsNullOrEmpty(skillPath))
                return false;

            return dismissedSkillPath != skillPath;
        }

        void Dismiss()
        {
            StringSetting.Save(
                AIAssistantSkillStatus.GetSkillFilePath(),
                UnityConstants.AI_ASSISTANT_SKILL_BANNER_DISMISSED_KEY_NAME);

            SetIsVisible(false);
        }

        void SetIsVisible(bool bIsVisible)
        {
            IsVisible = bIsVisible;

            mRoot.SetVisible(bIsVisible);
        }

        void BuildComponents()
        {
            mMessageLabel = new Label(
                PlasticLocalization.Name.AllowAIAssistantSkillExplanation.GetString());
            mMessageLabel.style.marginTop = 0;
            mMessageLabel.style.marginBottom = 0;
            mMessageLabel.style.marginRight = 0;
            mMessageLabel.style.marginLeft = MESSAGE_LEFT_MARGIN;
            mMessageLabel.style.paddingTop = 0;
            mMessageLabel.style.paddingBottom = 0;
            mMessageLabel.style.paddingLeft = 0;
            mMessageLabel.style.paddingRight = 0;

            mSkillsSettingsLink = ControlBuilder.Button.CreateLinkLabel(
                PlasticLocalization.Name.OpenAIAssistantSkillsSettingsButton.GetString(),
                AIAssistantSkillStatus.ShowSkillsPreferences);
            mSkillsSettingsLink.style.marginLeft = LINK_LEFT_MARGIN;
            mSkillsSettingsLink.style.top = LINK_TOP;

            mCloseButton = CreateCloseButton(Dismiss);

            VisualElement spacer = new VisualElement();
            spacer.style.flexGrow = 1;

            mRoot = EntriesPacker.CreateHPanel(
                mMessageLabel,
                mSkillsSettingsLink,
                spacer,
                mCloseButton);
            mRoot.style.flexShrink = 0;
            mRoot.style.height = BANNER_HEIGHT;
            mRoot.style.alignItems = Align.Center;
            mRoot.style.backgroundColor = UnityStyles.Colors.FooterBarBackground;
            mRoot.style.borderTopWidth = BANNER_BORDER_WIDTH;
            mRoot.style.borderBottomWidth = BANNER_BORDER_WIDTH;
            mRoot.style.borderLeftWidth = BANNER_BORDER_WIDTH;
            mRoot.style.borderRightWidth = BANNER_BORDER_WIDTH;
            mRoot.style.borderTopColor = UnityStyles.Colors.BannerBorder;
            mRoot.style.borderBottomColor = UnityStyles.Colors.BannerBorder;
            mRoot.style.borderLeftColor = UnityStyles.Colors.BannerBorder;
            mRoot.style.borderRightColor = UnityStyles.Colors.BannerBorder;
            mRoot.style.borderTopLeftRadius = BANNER_BORDER_RADIUS;
            mRoot.style.borderTopRightRadius = BANNER_BORDER_RADIUS;
            mRoot.style.borderBottomLeftRadius = BANNER_BORDER_RADIUS;
            mRoot.style.borderBottomRightRadius = BANNER_BORDER_RADIUS;

            mRoot.SetVisible(false);
        }

        static Button CreateCloseButton(Action closeAction)
        {
            Button result = ControlBuilder.Button.CreateImageButton(
                Images.GetCloseIcon(),
                string.Empty,
                closeAction);
            result.style.width = CLOSE_BUTTON_SIZE;
            result.style.height = CLOSE_BUTTON_SIZE;
            result.style.marginTop = 0;
            result.style.marginBottom = 0;
            result.style.marginLeft = 0;
            result.style.marginRight = CLOSE_BUTTON_RIGHT_MARGIN;
            result.style.backgroundColor = Color.clear;
            result.style.borderTopWidth = 0;
            result.style.borderBottomWidth = 0;
            result.style.borderLeftWidth = 0;
            result.style.borderRightWidth = 0;
            result.style.paddingLeft = 0;
            result.style.paddingRight = 0;
            result.style.paddingTop = 0;
            result.style.paddingBottom = 0;
            return result;
        }

        VisualElement mRoot;
        Label mMessageLabel;
        Button mSkillsSettingsLink;
        Button mCloseButton;

        const int BANNER_HEIGHT = 24;
        const int BANNER_BORDER_WIDTH = 1;
        const int BANNER_BORDER_RADIUS = 3;
        const int MESSAGE_LEFT_MARGIN = 4;
        const int LINK_LEFT_MARGIN = 7;
        const int LINK_TOP = -1;
        const int CLOSE_BUTTON_SIZE = 16;
        const int CLOSE_BUTTON_RIGHT_MARGIN = 3;
    }
}
