using System;

using UnityEngine;
using UnityEngine.UIElements;

using PlasticGui;
using PlasticGui.WorkspaceWindow;
using Unity.PlasticSCM.Editor.Developer;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;
using Unity.PlasticSCM.Editor.UnityInternals.UnityEditor.UIElements;

namespace Unity.PlasticSCM.Editor.Topbar
{
    internal class NotificationsArea : VisualElement
    {
        internal interface IIncomingChangesNotification
        {
            VisualElement Root { get; }
            bool HasNotification { get; }
            void Show(
                string infoText,
                string actionText,
                string tooltipText,
                bool hasUpdateAction,
                UVCSNotificationStatus.IncomingChangesStatus status);
            void Hide();
        }

        internal interface IShelvedChangesNotification :
            CheckShelvedChanges.IUpdateShelvedChangesNotification
        {
            VisualElement Root { get; }
            bool HasNotification { get; }
            void SetWorkspaceWindow(
                WorkspaceWindow workspaceWindow);
            void SetShelvedChangesUpdater(
                IShelvedChangesUpdater shelvedChangesUpdater);
        }

        internal NotificationsArea(
            WorkspaceWindow workspaceWindow,
            IIncomingChangesNotification incomingChangesNotification,
            IShelvedChangesNotification shelvedChangesNotification)
        {
            mIncomingChangesNotification = incomingChangesNotification;
            mShelvedChangesNotification = shelvedChangesNotification;

            if (incomingChangesNotification is IncomingChangesNotification)
                ((IncomingChangesNotification)incomingChangesNotification).SetWorkspaceWindow(workspaceWindow);

            shelvedChangesNotification.SetWorkspaceWindow(workspaceWindow);

            BuildComponents();

            Refresh();
        }

        internal void Refresh()
        {
            bool bAreBothVisible =
                mIncomingChangesNotification.HasNotification &&
                mShelvedChangesNotification.HasNotification;

            mShelvedChangesNotification.Root.style.marginLeft =
                bAreBothVisible ? NOTIFICATIONS_GAP : 0;
        }

        internal static VisualElement CreateIncomingPanel(
            Action onActionClick,
            out Image icon,
            out Label infoLabel,
            out Button actionButton)
        {
            icon = CreateIcon(
                null,
                UnityConstants.INCOMING_CHANGES_NOTIFICATION_ICON_SIZE,
                INCOMING_ICON_TOP);

            infoLabel = CreateLabel(null, null);
            infoLabel.style.marginLeft = INCOMING_ICON_TO_LABEL_SPACING;

            actionButton = CreateActionButton(onActionClick);

            VisualElement result = EntriesPacker.CreateHPanel(icon, infoLabel, actionButton);
            result.style.alignItems = Align.Center;
            result.SetVisible(false);

            return result;
        }

        internal static VisualElement CreateShelvedPanel(
            Action onViewClick,
            Action<DropdownMenu> populateMenu,
            out Image icon,
            out Label label,
            out Button viewButton,
            out Button dropDownButton)
        {
            icon = CreateIcon(
                Images.GetInfoBellNotificationIcon(),
                UnityConstants.SHELVED_CHANGES_NOTIFICATION_ICON_SIZE,
                SHELVED_ICON_TOP);

            label = CreateLabel(
                PlasticLocalization.Name.ShelvedChanges.GetString(),
                PlasticLocalization.Name.ShelvedChangesExplanation.GetString());
            label.style.marginLeft = SHELVED_ICON_TO_LABEL_SPACING;

            viewButton = CreateViewButton(onViewClick);
            viewButton.text = PlasticLocalization.Name.ViewButton.GetString();
            viewButton.tooltip =
                PlasticLocalization.Name.ViewShelvedChangesButtonExplanation.GetString();

            Button dropDown = null;
            dropDown = CreateDropDownButton(() => DisplayMenu(dropDown, populateMenu));
            dropDownButton = dropDown;

            VisualElement result = EntriesPacker.CreateHPanel(
                icon, label, viewButton, dropDownButton);
            result.style.alignItems = Align.Center;
            result.SetVisible(false);

            return result;
        }

        void BuildComponents()
        {
            style.flexDirection = FlexDirection.Row;
            style.alignItems = Align.Center;
            style.height = TOOLBAR_HEIGHT;

            Add(mIncomingChangesNotification.Root);
            Add(mShelvedChangesNotification.Root);
        }

        static void DisplayMenu(Button dropDownButton, Action<DropdownMenu> populateMenu)
        {
            DropdownMenu menu = new DropdownMenu();

            populateMenu(menu);

            menu.DoDisplayEditorMenu(dropDownButton.worldBound, dropDownButton);
        }

        static Image CreateIcon(
            Texture2D icon,
            int size,
            int top)
        {
            Image result = new Image();
            result.image = icon;
            result.style.width = size;
            result.style.height = size;
            result.style.top = top;
            result.style.flexShrink = 0;

            return result;
        }

        static Label CreateLabel(string text, string tooltip)
        {
            Label result = new Label();
            result.text = text;
            result.tooltip = tooltip;
            result.style.marginLeft = 0;
            result.style.marginRight = 0;
            result.style.marginTop = 0;
            result.style.marginBottom = 0;
            result.style.paddingLeft = 0;
            result.style.paddingRight = 0;
            result.style.paddingTop = 0;
            result.style.paddingBottom = 0;
            result.style.top = LABEL_TOP;

            return result;
        }

        static Button CreateActionButton(Action onClick)
        {
            Button result = BuildButton(onClick);
            result.style.width = ACTION_BUTTON_WIDTH;

            return result;
        }

        static Button CreateViewButton(Action onClick)
        {
            Button result = BuildButton(onClick);
            Styles.SplitButton.ApplyMainButtonStyle(result);
            result.style.paddingLeft = VIEW_BUTTON_HORIZONTAL_PADDING;
            result.style.paddingRight = VIEW_BUTTON_HORIZONTAL_PADDING;

            return result;
        }

        static Button CreateDropDownButton(Action onClick)
        {
            Button result = new Button(onClick);
            result.style.width = DROPDOWN_BUTTON_WIDTH;
            result.style.height = BUTTON_HEIGHT;
            result.style.paddingLeft = 0;
            result.style.paddingRight = 0;
            result.style.justifyContent = Justify.Center;
            result.style.alignItems = Align.Center;
            result.style.flexShrink = 0;
            result.focusable = false;

            VisualElement arrow = new VisualElement();
            arrow.AddToClassList(Styles.DROPDOWN_ARROW_CLASS_NAME);
            result.Add(arrow);

            Styles.SplitButton.ApplyNoMarginStyle(result);
            Styles.SplitButton.ApplyDropdownButtonStyle(result);

            return result;
        }

        static Button BuildButton(Action onClick)
        {
            Button result = new Button(onClick);
            result.style.height = BUTTON_HEIGHT;
            result.style.flexShrink = 0;
            result.focusable = false;

            Styles.SplitButton.ApplyNoMarginStyle(result);
            result.style.marginLeft = LABEL_TO_BUTTON_SPACING;

            return result;
        }

        readonly IIncomingChangesNotification mIncomingChangesNotification;
        readonly IShelvedChangesNotification mShelvedChangesNotification;

        const int TOOLBAR_HEIGHT = 20;
        const int BUTTON_HEIGHT = 18;
        const int ACTION_BUTTON_WIDTH = 60;
        const int DROPDOWN_BUTTON_WIDTH = 16;
        const int VIEW_BUTTON_HORIZONTAL_PADDING = 11;
        const int LABEL_TO_BUTTON_SPACING = 7;
        const int NOTIFICATIONS_GAP = 15;
        const int INCOMING_ICON_TO_LABEL_SPACING = 4;
        const int SHELVED_ICON_TO_LABEL_SPACING = 5;
        const int INCOMING_ICON_TOP = -1;
        const int SHELVED_ICON_TOP = 0;
        const int LABEL_TOP = -1;
    }
}
