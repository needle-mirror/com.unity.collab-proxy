using System;
using System.Collections.Generic;

using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

using PlasticGui;
using Unity.PlasticSCM.Editor.UI;

namespace Unity.PlasticSCM.Editor.Toolbar.PopupWindow
{
    internal class UncontrolledPopupWindow : PopupWindowContent
    {
        internal interface IOperations
        {
            void ShowUVCSWindow();
            void HideUVCSToolbarButton();
            void ShowUVCSSettings();
            void OpenUVCSLandingPageInBrowser();
        }

        internal MenuItemPanel UseUnityVersionControlMenuItem
        {
            get { return mUseUnityVersionControlMenuItem; }
        }
        internal MenuItemPanel HideVersionControlToolbarMenuItem
        {
            get { return mHideVersionControlToolbarMenuItem; }
        }
        internal MenuItemPanel SettingsMenuItem
        {
            get { return mSettingsMenuItem; }
        }
        internal MenuItemPanel LearnMoreMenuItem
        {
            get { return mLearnMoreMenuItem; }
        }

        internal UncontrolledPopupWindow(
            IOperations operations,
            Action repaintToolbar)
        {
            mOperations = operations;
            mRepaintToolbar = repaintToolbar;

            BuildComponents(
                out mContent,
                out mUseUnityVersionControlMenuItem,
                out mHideVersionControlToolbarMenuItem,
                out mSettingsMenuItem,
                out mLearnMoreMenuItem);

            mMenuItems = new List<MenuItemPanel>
            {
                mUseUnityVersionControlMenuItem,
                mHideVersionControlToolbarMenuItem,
                mSettingsMenuItem,
                mLearnMoreMenuItem,
            };
        }

        public override Vector2 GetWindowSize()
        {
            return new Vector2(
                POPUP_WIDTH,
                TOP_PADDING +
                MenuItemPanel.HEIGHT * mMenuItems.Count +
                DelimiterPanel.HEIGHT * DELIMITERS_COUNT);
        }

        public override void OnOpen()
        {
            mContent.RegisterCallback<AttachToPanelEvent>(Content_AttachedToPanel);

            editorWindow.rootVisualElement.Add(mContent);

            foreach (MenuItemPanel menuItem in mMenuItems)
                menuItem.RegisterEvents();
        }

        public override void OnClose()
        {
            mContent.UnregisterCallback<AttachToPanelEvent>(Content_AttachedToPanel);

            if (mKeyDownTarget != null)
            {
                mKeyDownTarget.UnregisterCallback<KeyDownEvent>(
                    OnKeyDown, TrickleDown.TrickleDown);
                mKeyDownTarget = null;
            }

            foreach (MenuItemPanel menuItem in mMenuItems)
                menuItem.UnRegisterEvents();

            mContent.RemoveFromHierarchy();

            mRepaintToolbar();
        }

        public override void OnGUI(Rect rect)
        {
#if UNITY_EDITOR_WIN && !UNITY_6000_3_OR_NEWER
            if (ToolbarMouseBoundary.IsAboveToolbar(rect, Event.current.mousePosition))
            {
                editorWindow.Close();
                return;
            }

            editorWindow.Repaint();
#endif
        }

        void Content_AttachedToPanel(AttachToPanelEvent e)
        {
            mKeyDownTarget = e.destinationPanel.visualTree;
            mKeyDownTarget.RegisterCallback<KeyDownEvent>(
                OnKeyDown, TrickleDown.TrickleDown);
        }

        void OnKeyDown(KeyDownEvent e)
        {
            if (e.keyCode != KeyCode.Escape)
                return;

            editorWindow.Close();
        }

        void ShowUVCSWindow()
        {
            ExecuteAndClosePopup(mOperations.ShowUVCSWindow);
        }

        void HideUVCSToolbarButton()
        {
            ExecuteAndClosePopup(mOperations.HideUVCSToolbarButton);
        }

        void ShowUVCSSettings()
        {
            ExecuteAndClosePopup(mOperations.ShowUVCSSettings);
        }

        void OpenUVCSLandingPageInBrowser()
        {
            ExecuteAndClosePopup(mOperations.OpenUVCSLandingPageInBrowser);
        }

        void ExecuteAndClosePopup(Action action)
        {
            editorWindow.Close();
            EditorDispatcher.Dispatch(action);
        }

        void BuildComponents(
            out VisualElement content,
            out MenuItemPanel useUnityVersionControlMenuItem,
            out MenuItemPanel hideVersionControlToolbarMenuItem,
            out MenuItemPanel settingsMenuItem,
            out MenuItemPanel learnMoreMenuItem)
        {
            useUnityVersionControlMenuItem = new MenuItemPanel(
                PlasticLocalization.Name.UseUnityVersionControl.GetString(),
                null,
                null,
                ShowUVCSWindow);

            hideVersionControlToolbarMenuItem = new MenuItemPanel(
                PlasticLocalization.Name.HideVersionControlToolbar.GetString(),
                Images.GetHideVersionControlIcon(),
                null,
                HideUVCSToolbarButton);

            settingsMenuItem = new MenuItemPanel(
                PlasticLocalization.Name.Settings.GetString(),
                Images.GetSettingsIcon(),
                null,
                ShowUVCSSettings);

            learnMoreMenuItem = new MenuItemPanel(
                PlasticLocalization.Name.LearnMoreAboutUnityVersionControl.GetString(),
                null,
                null,
                OpenUVCSLandingPageInBrowser);

            content = new VisualElement();
            content.style.flexGrow = 1;
            content.style.paddingTop = TOP_PADDING;
            content.Add(useUnityVersionControlMenuItem);
            content.Add(hideVersionControlToolbarMenuItem);
            content.Add(new DelimiterPanel());
            content.Add(settingsMenuItem);
            content.Add(new DelimiterPanel());
            content.Add(learnMoreMenuItem);
        }

        VisualElement mKeyDownTarget;

        readonly VisualElement mContent;
        readonly MenuItemPanel mUseUnityVersionControlMenuItem;
        readonly MenuItemPanel mHideVersionControlToolbarMenuItem;
        readonly MenuItemPanel mSettingsMenuItem;
        readonly MenuItemPanel mLearnMoreMenuItem;
        readonly List<MenuItemPanel> mMenuItems;

        readonly IOperations mOperations;
        readonly Action mRepaintToolbar;

        const float POPUP_WIDTH = 285;
        const int DELIMITERS_COUNT = 2;
        const int TOP_PADDING = 1;
    }
}
