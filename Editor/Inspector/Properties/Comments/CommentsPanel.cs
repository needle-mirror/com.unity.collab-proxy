using System;
using System.Collections.Generic;

using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

using Codice.Client.Common.Threading;
using Codice.CM.Common;
using PlasticGui;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;
using Unity.PlasticSCM.Editor.UI.UndoRedo;

namespace Unity.PlasticSCM.Editor.Inspector.Properties.Comments
{
    internal class CommentsPanel : VisualElement
    {
        internal Foldout Foldout { get { return mFoldout; } }
        internal Button EditButton { get { return mEditButton; } }
        internal Button SaveButton { get { return mSaveButton; } }
        internal Button CancelButton { get { return mCancelButton; } }
        internal TextField CommentTextField { get { return mCommentTextField; } }
        internal UnityEngine.UIElements.Label CommentLabel { get { return mCommentLabel; } }
        internal bool IsEditing { get { return mbIsEditing; } }

        internal CommentsPanel(
            string title,
            string emptyCommentText,
            string foldoutStateKey,
            Action afterCommentSavedAction)
        {
            mEmptyCommentText = emptyCommentText;
            mFoldoutStateKey = foldoutStateKey;
            mAfterCommentSavedAction = afterCommentSavedAction;

            BuildComponents(title);

            RegisterEvents();

            ClearInfo();
        }

        internal void OnEnable()
        {
            RegisterEvents();
        }

        internal void OnDisable()
        {
            UnRegisterEvents();
        }

        internal void UpdateSelectedObject(
            RepObjectInfo selectedObject,
            RepositorySpec repSpec)
        {
            PersistCommentDraftIfNeeded();
            ExitEditMode();

            mSelectedObject = selectedObject;
            mRepSpec = repSpec;

            mCommentScrollView.scrollOffset = Vector2.zero;
            SetComment(selectedObject.Comment);
            TryRestoreCommentDraft();
            UpdateControlsVisibility();

            this.SetVisible(mRepSpec != null);
        }

        internal void ClearInfo()
        {
            PersistCommentDraftIfNeeded();
            ExitEditMode();

            mSelectedObject = null;
            mRepSpec = null;

            SetComment(null);
            UpdateControlsVisibility();

            this.SetVisible(false);
        }

        internal void Refresh()
        {
            if (mSelectedObject == null)
                return;

            SetComment(mSelectedObject.Comment);
        }

        void RegisterEvents()
        {
            mFoldout.RegisterValueChangedCallback(Foldout_OnValueChanged);
            mHeaderButtonsPanel.RegisterCallback<PointerDownEvent>(
                HeaderButtonsPanel_OnPointerDown);

            mCommentUndoRedo.RegisterEvents();
        }

        void UnRegisterEvents()
        {
            mFoldout.UnregisterValueChangedCallback(Foldout_OnValueChanged);
            mHeaderButtonsPanel.UnregisterCallback<PointerDownEvent>(
                HeaderButtonsPanel_OnPointerDown);

            mCommentUndoRedo.UnRegisterEvents();
        }

        void Foldout_OnValueChanged(ChangeEvent<bool> evt)
        {
            SessionState.SetBool(mFoldoutStateKey, evt.newValue);
        }

        void HeaderButtonsPanel_OnPointerDown(PointerDownEvent evt)
        {
            evt.StopPropagation();
        }

        void EditButton_Clicked()
        {
            EnterEditMode(mComment ?? string.Empty);
        }

        void SaveButton_Clicked()
        {
            RepObjectInfo savedObject = mSelectedObject;
            Guid savedObjectGuid = savedObject.GUID;
            RepositorySpec repSpec = mRepSpec;
            string newComment = mCommentTextField.value;

            mSavingObjectGuids.Add(savedObjectGuid);
            UpdateEditingButtonsEnabled();

            IThreadWaiter waiter = ThreadWaiter.GetWaiter();
            waiter.Execute(
                threadOperationDelegate: delegate
                {
                    PlasticGui.Plastic.API.UpdateObjectComment(
                        repSpec, savedObject, newComment);
                },
                afterOperationDelegate: delegate
                {
                    mSavingObjectGuids.Remove(savedObjectGuid);

                    if (waiter.Exception != null)
                    {
                        ExceptionsHandler.DisplayException(waiter.Exception);
                        UpdateEditingButtonsEnabled();
                        return;
                    }

                    ClearCommentDraft(savedObject);
                    mAfterCommentSavedAction();

                    if (!IsSelectedObject(savedObjectGuid))
                        return;

                    ExitEditMode();
                    SetComment(newComment);
                });
        }

        void CancelButton_Clicked()
        {
            ClearCommentDraft(mSelectedObject);
            ExitEditMode();
        }

        void EnterEditMode(string text)
        {
            if (mbIsEditing)
                return;

            mbIsEditing = true;
            mOriginalComment = mComment ?? string.Empty;
            mCommentUndoRedo.SetValueWithoutNotifyAndClearHistory(text);

            UpdateControlsVisibility();
            OpenFoldout();

            schedule.Execute(FocusAndSelectAll);
        }

        void ExitEditMode()
        {
            mbIsEditing = false;
            mOriginalComment = null;
            mCommentUndoRedo.SetValueWithoutNotify(string.Empty);

            UpdateControlsVisibility();
        }

        void FocusAndSelectAll()
        {
            if (!mbIsEditing)
                return;

            mCommentTextField.Focus();
            mCommentTextField.SelectAll();
        }

        void OpenFoldout()
        {
            mFoldout.SetValueWithoutNotify(true);
            SessionState.SetBool(mFoldoutStateKey, true);
        }

        void SetComment(string comment)
        {
            mComment = comment;

            bool bIsEmpty = string.IsNullOrEmpty(comment);

            mCommentLabel.text = bIsEmpty ? mEmptyCommentText : comment;
            mCommentLabel.style.unityFontStyleAndWeight = bIsEmpty ?
                FontStyle.Italic : new StyleEnum<FontStyle>(StyleKeyword.Null);
            mCommentLabel.style.color = bIsEmpty ?
                UnityStyles.Colors.SecondaryLabel : new StyleColor(StyleKeyword.Null);
        }

        void UpdateEditingButtonsEnabled()
        {
            bool bIsEnabled = mSelectedObject == null
                || !mSavingObjectGuids.Contains(mSelectedObject.GUID);

            mSaveButton.SetEnabled(bIsEnabled);
            mCancelButton.SetEnabled(bIsEnabled);
        }

        void UpdateControlsVisibility()
        {
            bool bIsEditable = IsObjectEditable();

            mEditButton.SetVisible(bIsEditable && !mbIsEditing);
            mSaveButton.SetVisible(bIsEditable && mbIsEditing);
            mCancelButton.SetVisible(bIsEditable && mbIsEditing);

            mCommentContainer.SetVisible(!mbIsEditing);
            mCommentTextField.SetVisible(mbIsEditing);

            UpdateEditingButtonsEnabled();
        }

        bool IsSelectedObject(Guid objectGuid)
        {
            return mSelectedObject != null
                && mSelectedObject.GUID == objectGuid;
        }

        bool IsObjectEditable()
        {
            return mSelectedObject != null
                && mSelectedObject.Id != -1
                && mRepSpec != null;
        }

        void PersistCommentDraftIfNeeded()
        {
            if (!mbIsEditing || mSelectedObject == null)
                return;

            if (mCommentTextField.value == mOriginalComment)
            {
                ClearCommentDraft(mSelectedObject);
                return;
            }

            SessionState.SetString(
                GetCommentDraftKey(mSelectedObject),
                mCommentTextField.value);
        }

        void TryRestoreCommentDraft()
        {
            if (!IsObjectEditable())
                return;

            string commentDraft = SessionState.GetString(
                GetCommentDraftKey(mSelectedObject), null);

            if (string.IsNullOrEmpty(commentDraft))
                return;

            EnterEditMode(commentDraft);
        }

        void BuildComponents(string title)
        {
            mFoldout = BuildPropertiesFoldout.Element(title, mFoldoutStateKey);

            mEditButton = CreateHeaderButton(
                PlasticLocalization.Name.EditButton.GetString(),
                EditButton_Clicked);
            mSaveButton = CreateHeaderButton(
                PlasticLocalization.Name.SaveButton.GetString(),
                SaveButton_Clicked);
            mCancelButton = CreateHeaderButton(
                PlasticLocalization.Name.CancelButton.GetString(),
                CancelButton_Clicked);
            mCancelButton.style.marginLeft = BUTTON_SPACING;

            mHeaderButtonsPanel = new VisualElement();
            mHeaderButtonsPanel.style.flexDirection = FlexDirection.Row;
            mHeaderButtonsPanel.style.flexShrink = 0;
            mHeaderButtonsPanel.style.marginLeft = StyleKeyword.Auto;
            mHeaderButtonsPanel.style.paddingRight = RIGHT_PADDING;
            mHeaderButtonsPanel.Add(mEditButton);
            mHeaderButtonsPanel.Add(mSaveButton);
            mHeaderButtonsPanel.Add(mCancelButton);

            mFoldout.Q<Toggle>(className: Foldout.toggleUssClassName)
                .Add(mHeaderButtonsPanel);

            mCommentLabel = ControlBuilder.Label.CreateSelectableLabel();
            mCommentLabel.style.whiteSpace = WhiteSpace.Normal;
            mCommentLabel.style.marginLeft = MARGIN_HORIZONTAL;
            mCommentLabel.style.marginRight = MARGIN_HORIZONTAL;
            mCommentLabel.style.marginTop = MARGIN_VERTICAL;
            mCommentLabel.style.marginBottom = MARGIN_VERTICAL;
            mCommentLabel.style.paddingLeft = COMMENT_PADDING_HORIZONTAL;
            mCommentLabel.style.paddingRight = COMMENT_PADDING_HORIZONTAL;
            mCommentLabel.style.paddingTop = COMMENT_PADDING_TOP;
            mCommentLabel.style.paddingBottom = COMMENT_PADDING_BOTTOM;

            mCommentScrollView = new ScrollView(ScrollViewMode.Vertical);
            mCommentScrollView.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            mCommentScrollView.verticalScrollerVisibility = ScrollerVisibility.Auto;
            mCommentScrollView.style.maxHeight = COMMENT_MAX_HEIGHT;
            mCommentScrollView.style.flexShrink = 0;
            mCommentScrollView.style.marginBottom = COMMENT_BOTTOM_SPACE;
            mCommentScrollView.Add(mCommentLabel);

            mCommentContainer = new VisualElement();
            mCommentContainer.style.maxHeight = COMMENT_MAX_HEIGHT;
            mCommentContainer.style.flexShrink = 0;
            mCommentContainer.Add(mCommentScrollView);

            mCommentTextField = ControlBuilder.TextField.CreateTextFieldMultiline();
            mCommentTextField.textSelection.selectAllOnFocus = false;
            mCommentTextField.textSelection.selectAllOnMouseUp = false;
            mCommentTextField.style.height = EDIT_TEXTAREA_HEIGHT;
            mCommentTextField.style.marginLeft = EDIT_TEXTAREA_MARGIN_HORIZONTAL;
            mCommentTextField.style.marginRight = EDIT_TEXTAREA_MARGIN_HORIZONTAL;
            mCommentTextField.style.marginTop = MARGIN_VERTICAL;
            mCommentTextField.style.marginBottom = MARGIN_VERTICAL;

            mCommentUndoRedo = new UndoRedoTextField(mCommentTextField);

            mFoldout.Add(mCommentContainer);
            mFoldout.Add(mCommentTextField);

            Add(mFoldout);
        }

        static Button CreateHeaderButton(string text, Action clickedAction)
        {
            Button result = ControlBuilder.Button.CreateButton(text, clickedAction);
            result.focusable = false;
            result.style.height = HEADER_BUTTON_HEIGHT;
            result.style.marginLeft = 0;
            result.style.marginRight = 0;
            result.style.marginTop = 0;
            result.style.marginBottom = 0;
            result.style.paddingLeft = HEADER_BUTTON_PADDING_HORIZONTAL;
            result.style.paddingRight = HEADER_BUTTON_PADDING_HORIZONTAL;
            result.style.paddingTop = 0;
            result.style.paddingBottom = 0;

            return result;
        }

        static string GetCommentDraftKey(RepObjectInfo repObject)
        {
            return string.Format(
                COMMENT_DRAFT_KEY_FORMAT,
                repObject.GUID.ToString());
        }

        static void ClearCommentDraft(RepObjectInfo repObject)
        {
            if (repObject == null)
                return;

            SessionState.EraseString(GetCommentDraftKey(repObject));
        }

        RepObjectInfo mSelectedObject;
        RepositorySpec mRepSpec;
        string mComment;
        string mOriginalComment;
        bool mbIsEditing;

        Foldout mFoldout;
        VisualElement mHeaderButtonsPanel;
        Button mEditButton;
        Button mSaveButton;
        Button mCancelButton;
        VisualElement mCommentContainer;
        ScrollView mCommentScrollView;
        UnityEngine.UIElements.Label mCommentLabel;
        TextField mCommentTextField;
        UndoRedoTextField mCommentUndoRedo;

        readonly HashSet<Guid> mSavingObjectGuids = new HashSet<Guid>();
        readonly string mEmptyCommentText;
        readonly string mFoldoutStateKey;
        readonly Action mAfterCommentSavedAction;

        internal const float EDIT_TEXTAREA_HEIGHT = 90;
        internal const float COMMENT_MAX_HEIGHT = 6 * COMMENT_LINE_HEIGHT;
        internal const float COMMENT_BOTTOM_SPACE = 3;
        internal const float EDIT_TEXTAREA_MARGIN_HORIZONTAL = 3;
        internal const float BUTTON_SPACING = 4;
        internal const float RIGHT_PADDING = 4;
        internal const float HEADER_BUTTON_PADDING_HORIZONTAL = 6;

        const string COMMENT_DRAFT_KEY_FORMAT = "CommentDraft|{0}";
        const float COMMENT_LINE_HEIGHT = 15;
        const float COMMENT_PADDING_HORIZONTAL = 2;
        const float COMMENT_PADDING_TOP = 1;
        const float COMMENT_PADDING_BOTTOM = 2;
        const float MARGIN_HORIZONTAL = 4;
        const float MARGIN_VERTICAL = 2;
        const float HEADER_BUTTON_HEIGHT = 18;
    }
}
