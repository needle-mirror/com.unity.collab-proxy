using System;
using System.Collections.Generic;

using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

using PlasticGui;
using Unity.PlasticSCM.Editor.UI;

namespace Unity.PlasticSCM.Editor.UI.UIElements
{
    internal abstract class PlasticDialog : EditorWindow, IPlasticDialogCloser
    {
        internal ResponseType Answer { get { return mAnswer; } }
        internal Label ExplanationLabel { get { return mExplanationLabel; } }

        internal ResponseType ShowModal(EditorWindow parentWindow)
        {
            if (mDialogTestAction != null)
            {
                Show(parentWindow);
                return mAnswer;
            }

            InitializeVars(parentWindow);
            ShowModalUtility();
            return mAnswer;
        }

        internal void Show(EditorWindow parentWindow)
        {
            InitializeVars(parentWindow);
            ShowUtility();

            if (mDialogTestAction != null)
                mDialogTestAction(this);
        }

        internal virtual void OkButtonAction()
        {
            CompleteModal(ResponseType.Ok);
        }

        internal virtual void CancelButtonAction()
        {
            CompleteModal(ResponseType.Cancel);
        }

        internal void CloseButtonAction()
        {
            CompleteModal(ResponseType.None);
        }

        internal static void SetDialogTestActionForTesting(Action<PlasticDialog> action)
        {
            mDialogTestAction = action;
        }

        internal static Button[] ButtonsInPlatformOrder(
            RuntimePlatform platform,
            Button positiveButton,
            Button neutralButton,
            Button negativeButton)
        {
            if (platform == RuntimePlatform.WindowsEditor)
                return GetExistingButtons(positiveButton, neutralButton, negativeButton);

            return GetExistingButtons(negativeButton, neutralButton, positiveButton);
        }

        void IPlasticDialogCloser.CloseDialog()
        {
            OkButtonAction();
        }

        protected abstract string GetTitle();

        protected abstract void BuildComponents();

        protected virtual void OnClosed()
        {
        }

        protected virtual float DefaultWidth
        {
            get { return DEFAULT_WIDTH; }
        }

        protected virtual bool IsResizable
        {
            get { return false; }
        }

        protected virtual Vector2 InitialSize
        {
            get { return new Vector2(DEFAULT_WIDTH, DEFAULT_HEIGHT); }
        }

        protected virtual Vector2 MinimumSize
        {
            get { return InitialSize; }
        }

        // The standard chrome lives inside this panel; dialogs that swap the
        // whole content (e.g. an embedded explorer) hide it and show their own
        protected VisualElement DialogPanel { get { return mDialogPanel; } }

        protected void SetTitle(string title)
        {
            // Mutate the shown GUIContent and assign it back: the window
            // container caches the instance at show time, so a plain
            // replacement leaves the visible title at the type-name default
            GUIContent content = titleContent;
            content.text = title;
            titleContent = content;
        }

        protected void SetExplanation(string text)
        {
            mExplanationLabel.text = text;
            mExplanationLabel.style.display = DisplayStyle.Flex;
        }

        protected void AddComponents(params VisualElement[] components)
        {
            foreach (VisualElement component in components)
                mComponentsPanel.Add(component);
        }

        protected void AddButtons(Button positiveButton, Button negativeButton)
        {
            AddButtons(positiveButton, neutralButton: null, negativeButton);
        }

        protected void AddButtons(
            Button positiveButton, Button neutralButton, Button negativeButton)
        {
            mPositiveButton = positiveButton;
            mNegativeButton = negativeButton;

            VisualElement buttonsPanel = CreateButtonsPanel(
                positiveButton, neutralButton, negativeButton);
            buttonsPanel.style.flexShrink = 0;

            mButtonsPanel.Add(buttonsPanel);
        }

        protected void AddButtons(SplitButton positiveButton, Button negativeButton)
        {
            mPositiveButton = positiveButton.MainButton;
            mNegativeButton = negativeButton;

            positiveButton.style.minWidth = ControlBuilder.Button.DIALOG_BUTTON_MIN_WIDTH;
            negativeButton.style.minWidth = ControlBuilder.Button.DIALOG_BUTTON_MIN_WIDTH;
            negativeButton.style.height = ControlBuilder.Button.DIALOG_BUTTON_HEIGHT;
            negativeButton.style.marginTop = 0;
            negativeButton.style.marginBottom = 0;
            negativeButton.style.marginLeft = 0;
            negativeButton.style.marginRight = ControlBuilder.Margin.DIALOG_BUTTONS_SPACING;
            positiveButton.style.marginLeft = 0;
            positiveButton.style.marginRight = ControlBuilder.Margin.DIALOG_BUTTONS_SPACING;

            VisualElement buttonsPanel = Application.platform == RuntimePlatform.WindowsEditor ?
                EntriesPacker.CreateHPanel(positiveButton, negativeButton) :
                EntriesPacker.CreateHPanel(negativeButton, positiveButton);
            buttonsPanel.style.justifyContent = Justify.FlexEnd;
            buttonsPanel.style.marginTop = ControlBuilder.Margin.DIALOG_BUTTONS_AREA;
            buttonsPanel.style.flexShrink = 0;

            mButtonsPanel.Add(buttonsPanel);
        }

        protected void AddButtons(
            VisualElement panel, Button positiveButton, Button negativeButton)
        {
            panel.Add(CreateButtonsPanel(positiveButton, neutralButton: null, negativeButton));
        }

        protected void AddLeftPanelInButtonsArea(VisualElement control)
        {
            control.style.marginRight = ControlBuilder.Margin.DEFAULT;
            control.style.overflow = Overflow.Hidden;
            control.style.flexShrink = 1;

            mButtonsPanel.Insert(mButtonsPanel.IndexOf(mButtonsAreaFillPanel), control);
        }

        protected void AddFillPanelInButtonsArea(VisualElement control)
        {
            control.style.marginRight = ControlBuilder.Margin.DEFAULT;
            control.style.overflow = Overflow.Hidden;

            mButtonsAreaFillPanel.Add(control);
        }

        protected void AddControlConsumingEnterKey(VisualElement control)
        {
            mControlsConsumingEnterKey.Add(control);
        }

        protected void RegisterKeyDownCallback(EventCallback<KeyDownEvent> callback)
        {
            mKeyDownTarget.RegisterCallback(callback, TrickleDown.TrickleDown);
            mKeyDownCallbacks.Add(callback);
        }

        protected void SetWindowFixedSize(Vector2 size)
        {
            minSize = size;
            maxSize = size;
        }

        protected void SetResizable()
        {
            mDialogPanel.UnregisterCallback<GeometryChangedEvent>(DialogPanel_GeometryChanged);

            mDialogPanel.style.flexGrow = 1;
            mDialogPanel.style.flexShrink = StyleKeyword.Null;
            mComponentsPanel.style.flexGrow = 1;

            minSize = MinimumSize;
            maxSize = new Vector2(
                DEFAULT_EDITOR_WINDOW_MAX_SIZE, DEFAULT_EDITOR_WINDOW_MAX_SIZE);

            rootVisualElement.schedule.Execute(() => CenterOnMainWindow(InitialSize));
        }

        protected void SetFitToContent()
        {
            mbIsFittedToContent = false;

            SetWindowFixedSize(new Vector2(DefaultWidth, position.height));

            FitDialogPanelToContent();
        }

        void CreateGUI()
        {
            // A dialog persisted into the Unity layout across a domain reload
            // comes back unconfigured; close it instead of showing an empty
            // window
            if (!mbIsConfigured)
            {
                EditorApplication.delayCall += Close;
                return;
            }

            mDialogPanel = new VisualElement();
            mDialogPanel.style.paddingTop = ControlBuilder.Margin.DIALOG_PADDING;
            mDialogPanel.style.paddingBottom = ControlBuilder.Margin.DIALOG_PADDING;
            mDialogPanel.style.paddingLeft = ControlBuilder.Margin.DIALOG_PADDING;
            mDialogPanel.style.paddingRight = ControlBuilder.Margin.DIALOG_PADDING;
            mDialogPanel.style.flexGrow = 1;

            mExplanationLabel = ControlBuilder.Label.CreateParagraphLabel(string.Empty);
            mExplanationLabel.style.display = DisplayStyle.None;

            mComponentsPanel = new VisualElement();
            mComponentsPanel.style.flexGrow = 1;

            mButtonsAreaFillPanel = new VisualElement();
            mButtonsAreaFillPanel.style.flexGrow = 1;

            mButtonsPanel = EntriesPacker.CreateHPanel(mButtonsAreaFillPanel);
            mButtonsPanel.style.alignItems = Align.FlexEnd;

            mDialogPanel.Add(mExplanationLabel);
            mDialogPanel.Add(mComponentsPanel);
            mDialogPanel.Add(mButtonsPanel);

            rootVisualElement.Add(mDialogPanel);

            mDispatcherPump = rootVisualElement.schedule
                .Execute(EditorDispatcher.Update)
                .Every(DISPATCHER_PUMP_INTERVAL_MS);

            mKeyDownTarget = rootVisualElement.panel.visualTree;

            RegisterKeyDownCallback(OnKeyDown);
            rootVisualElement.RegisterCallback<TooltipEvent>(
                RootVisualElement_Tooltip, TrickleDown.TrickleDown);

            BuildComponents();

            if (!IsResizable)
                FitDialogPanelToContent();
        }

        void OnDestroy()
        {
            OnClosed();

            UnRegisterKeyDownCallbacks();
            rootVisualElement.UnregisterCallback<TooltipEvent>(
                RootVisualElement_Tooltip, TrickleDown.TrickleDown);

            if (mDispatcherPump != null)
                mDispatcherPump.Pause();

            if (mDialogPanel != null)
                mDialogPanel.UnregisterCallback<GeometryChangedEvent>(DialogPanel_GeometryChanged);

            if (mParentWindow == null)
                return;

            mParentWindow.Focus();
        }

        void InitializeVars(EditorWindow parentWindow)
        {
            mbIsConfigured = true;

            // The window container takes its caption when the window is shown;
            // titleContent changes after that are not rendered, so the title
            // must be set before ShowModalUtility or ShowUtility run
            SetTitle(GetTitle());
            mAnswer = ResponseType.None;
            mParentWindow = parentWindow;

            if (IsResizable)
            {
                minSize = MinimumSize;
                CenterOnMainWindow(InitialSize);
                return;
            }

            Vector2 size = new Vector2(DefaultWidth, DEFAULT_HEIGHT);

            SetWindowFixedSize(size);
            CenterOnMainWindow(size);
        }

        void FitDialogPanelToContent()
        {
            mDialogPanel.style.flexGrow = 0;
            mDialogPanel.style.flexShrink = 0;
            mComponentsPanel.style.flexGrow = 0;

            mDialogPanel.RegisterCallback<GeometryChangedEvent>(DialogPanel_GeometryChanged);
        }

        void UnRegisterKeyDownCallbacks()
        {
            if (mKeyDownTarget == null)
                return;

            foreach (EventCallback<KeyDownEvent> callback in mKeyDownCallbacks)
                mKeyDownTarget.UnregisterCallback(callback, TrickleDown.TrickleDown);

            mKeyDownCallbacks.Clear();
        }

        void CenterOnMainWindow(Vector2 size)
        {
            Rect mainWindow = EditorGUIUtility.GetMainWindowPosition();
            position = new Rect(
                mainWindow.x + (mainWindow.width - size.x) / 2f,
                mainWindow.y + (mainWindow.height - size.y) / 2f,
                size.x,
                size.y);
        }

        void RootVisualElement_Tooltip(TooltipEvent e)
        {
            VisualElement tooltipOwner = GetTooltipOwner(e.target as VisualElement);

            if (tooltipOwner == null)
                return;

            Rect bounds = tooltipOwner.worldBound;

            e.rect = new Rect(
                GUIUtility.ScreenToGUIPoint(position.position + bounds.position),
                bounds.size);
        }

        static VisualElement GetTooltipOwner(VisualElement element)
        {
            while (element != null && string.IsNullOrEmpty(element.tooltip))
                element = element.parent;

            return element;
        }

        void OnKeyDown(KeyDownEvent e)
        {
            if (mDialogPanel == null ||
                mDialogPanel.resolvedStyle.display == DisplayStyle.None)
                return;

            if (KeyboardEvents.IsEnterPressed(e))
            {
                if (IsFocusInsideEnterConsumingControl())
                    return;

                rootVisualElement.schedule.Execute(() => ClickButton(mPositiveButton));
                e.imguiEvent?.Use();
                e.StopPropagation();
                return;
            }

            if (KeyboardEvents.IsEnterCharacter(e))
            {
                if (IsFocusInsideEnterConsumingControl())
                    return;

                e.imguiEvent?.Use();
                e.StopPropagation();
                return;
            }

            if (KeyboardEvents.IsEscapePressed(e))
            {
                ClickButton(mNegativeButton);
                e.StopPropagation();
            }
        }

        void DialogPanel_GeometryChanged(GeometryChangedEvent e)
        {
            if (e.newRect.height <= 0)
                return;

            bool bIsFirstFit = !mbIsFittedToContent;
            mbIsFittedToContent = true;

            if (Mathf.Approximately(maxSize.y, e.newRect.height))
                return;

            Vector2 fittedSize = new Vector2(maxSize.x, e.newRect.height);

            SetWindowFixedSize(fittedSize);

            if (bIsFirstFit)
                CenterOnMainWindow(fittedSize);
        }

        bool IsFocusInsideEnterConsumingControl()
        {
            if (rootVisualElement.panel == null)
                return false;

            VisualElement focused =
                rootVisualElement.panel.focusController.focusedElement as VisualElement;

            if (focused == null)
                return false;

            foreach (VisualElement control in mControlsConsumingEnterKey)
            {
                if (focused == control || control.Contains(focused))
                    return true;
            }

            return false;
        }

        void CompleteModal(ResponseType answer)
        {
            mAnswer = answer;
            Close();
        }

        static void ClickButton(Button button)
        {
            if (button == null || !button.enabledInHierarchy)
                return;

            using (NavigationSubmitEvent submitEvent = NavigationSubmitEvent.GetPooled())
            {
                submitEvent.target = button;
                button.SendEvent(submitEvent);
            }
        }

        static VisualElement CreateButtonsPanel(
            Button positiveButton, Button neutralButton, Button negativeButton)
        {
            Button[] buttons = ButtonsInPlatformOrder(
                Application.platform, positiveButton, neutralButton, negativeButton);

            foreach (Button button in buttons)
            {
                button.style.minWidth = ControlBuilder.Button.DIALOG_BUTTON_MIN_WIDTH;
                button.style.height = ControlBuilder.Button.DIALOG_BUTTON_HEIGHT;
                button.style.marginLeft = 0;
                button.style.marginRight = ControlBuilder.Margin.DIALOG_BUTTONS_SPACING;
                button.style.marginBottom = 0;
            }

            return EntriesPacker.CreateRightAlignedButtonsPanel(buttons);
        }

        static Button[] GetExistingButtons(params Button[] buttons)
        {
            List<Button> result = new List<Button>();

            foreach (Button button in buttons)
            {
                if (button == null)
                    continue;

                result.Add(button);
            }

            return result.ToArray();
        }

        VisualElement mDialogPanel;
        Label mExplanationLabel;
        VisualElement mComponentsPanel;
        VisualElement mButtonsPanel;
        VisualElement mButtonsAreaFillPanel;
        Button mPositiveButton;
        Button mNegativeButton;
        VisualElement mKeyDownTarget;
        IVisualElementScheduledItem mDispatcherPump;

        EditorWindow mParentWindow;
        ResponseType mAnswer;
        bool mbIsConfigured;
        bool mbIsFittedToContent;

        readonly List<VisualElement> mControlsConsumingEnterKey = new List<VisualElement>();
        readonly List<EventCallback<KeyDownEvent>> mKeyDownCallbacks =
            new List<EventCallback<KeyDownEvent>>();

        const float DEFAULT_WIDTH = 500f;
        const float DEFAULT_HEIGHT = 150f;
        const float DEFAULT_EDITOR_WINDOW_MAX_SIZE = 4000f;
        const long DISPATCHER_PUMP_INTERVAL_MS = 50;

        static Action<PlasticDialog> mDialogTestAction;
    }
}
