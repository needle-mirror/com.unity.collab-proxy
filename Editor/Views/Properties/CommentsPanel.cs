using System;

using UnityEditor;
using UnityEngine;

using PlasticGui;
using Unity.PlasticSCM.Editor.UI;

namespace Unity.PlasticSCM.Editor.Views.Properties
{
    internal class CommentsPanel
    {
        internal bool IsEditing { get; private set; }
        internal string EditedComment => mCommentTextArea?.Text;
        internal bool IsDirty => IsEditing && EditedComment != mOriginalComment;

        internal CommentsPanel(
            Action repaintAction,
            string emptyCommentText)
        {
            mRepaintAction = repaintAction;
            mEmptyCommentText = emptyCommentText;
            mCommentTextArea = new CommentTextArea(mRepaintAction);
        }

        internal void SetComment(string comment)
        {
            mComment = comment;
        }

        internal void EnterEditMode()
        {
            DoEnterEditMode(mComment);
        }

        internal void RestoreDraft(string draftText)
        {
            DoEnterEditMode(draftText);
        }

        internal void CancelEditMode()
        {
            IsEditing = false;
            mCommentTextArea.Text = null;
            mOriginalComment = null;
        }

        internal void ExitEditMode(string comment)
        {
            mComment = comment;
            IsEditing = false;
            mCommentTextArea.Text = null;
            mOriginalComment = null;
        }

        internal void ClearInfo()
        {
            mNeedsCommentScroll = false;
            mCommentScrollPosition = Vector2.zero;
            mCommentTextHeight = 0f;
            mViewAvailableWidth = 0f;
            mComment = null;

            // Reset edit state
            IsEditing = false;
            mCommentTextArea.Text = null;
            mOriginalComment = null;
        }

        internal void SetEditedCommentForTesting(string comment)
        {
            mCommentTextArea.Text = comment;
        }

        internal void OnGUI()
        {
            if (mComment == null && !IsEditing)
                return;

            if (IsEditing)
            {
                DrawEditMode();
                return;
            }

            DrawReadOnlyMode();
        }

        internal bool DrawFoldoutHeader(
            bool foldout,
            string label,
            bool bIsEditable,
            bool bIsSaving,
            Action editAction,
            Action saveAction,
            Action cancelAction)
        {
            Rect headerRect = GUILayoutUtility.GetRect(
                GUIContent.none,
                EditorStyles.foldout,
                GUILayout.ExpandWidth(true),
                GUILayout.Height(EditorGUIUtility.singleLineHeight));

            GUIContent editContent = new GUIContent(
                PlasticLocalization.Name.EditButton.GetString());
            GUIContent saveContent = new GUIContent(
                PlasticLocalization.Name.SaveButton.GetString());
            GUIContent cancelContent = new GUIContent(
                PlasticLocalization.Name.CancelButton.GetString());

            Vector2 editSize = EditorStyles.miniButton.CalcSize(editContent);
            Vector2 saveSize = EditorStyles.miniButton.CalcSize(saveContent);
            Vector2 cancelSize = EditorStyles.miniButton.CalcSize(cancelContent);

            float buttonsWidth = 0f;

            if (bIsEditable)
            {
                buttonsWidth = IsEditing
                    ? saveSize.x + BUTTON_SPACING + cancelSize.x + RIGHT_PADDING
                    : editSize.x + RIGHT_PADDING;
            }

            Rect foldoutRect = new Rect(
                headerRect.x,
                headerRect.y,
                headerRect.width - buttonsWidth,
                headerRect.height);

            bool result = EditorGUI.Foldout(
                foldoutRect, foldout, label, toggleOnLabelClick: true);

            if (!bIsEditable)
                return result;

            if (IsEditing)
            {
                DrawEditingButtons(
                    headerRect,
                    bIsSaving,
                    saveSize,
                    cancelSize,
                    saveContent,
                    cancelContent,
                    saveAction,
                    cancelAction);
                return result;
            }

            Rect editRect = new Rect(
                headerRect.xMax - RIGHT_PADDING - editSize.x,
                headerRect.y,
                editSize.x,
                headerRect.height);

            if (!GUI.Button(editRect, editContent, EditorStyles.miniButton))
                return result;

            editAction();
            return true;
        }

        void DrawReadOnlyMode()
        {
            GUIContent commentContent = new GUIContent(
                mComment == string.Empty ?
                    mEmptyCommentText :
                    mComment);

            // Get the available width
            Rect availableWidthRect = GUILayoutUtility.GetRect(
                0,
                0,
                GUILayout.ExpandWidth(true));

            GUIStyle commentsStyle = mComment == string.Empty
                ? UnityStyles.PropertiesPanel.EmptyComment
                : UnityStyles.PropertiesPanel.Comment;

            bool needsScroll = mNeedsCommentScroll;

            // Max height is 6 lines of text
            float maxCommentHeight = commentsStyle.lineHeight * 6;

            // calculate the text height only if we have a valid width
            // so the layout pass has already happened
            if (Event.current.type == EventType.Repaint && availableWidthRect.width > 1)
            {
                mViewAvailableWidth = availableWidthRect.width;
                mCommentTextHeight = commentsStyle.CalcHeight(
                    commentContent,
                    mViewAvailableWidth);

                needsScroll = mCommentTextHeight >= maxCommentHeight;
            }

            // Use cached height, or maxHeight as fallback
            float scrollViewHeight = Mathf.Min(
                mCommentTextHeight > 0 ? mCommentTextHeight : maxCommentHeight,
                maxCommentHeight);

            if (mNeedsCommentScroll)
            {
                mCommentScrollPosition = GUILayout.BeginScrollView(
                    mCommentScrollPosition,
                    GUILayout.Height(scrollViewHeight));
            }

            Rect textRect = GUILayoutUtility.GetRect(
                commentContent,
                commentsStyle,
                GUILayout.ExpandHeight(true));

            EditorGUI.SelectableLabel(textRect, commentContent.text, commentsStyle);

            if (mNeedsCommentScroll)
                GUILayout.EndScrollView();
            else
                GUILayout.Space(3);

            if (mNeedsCommentScroll != needsScroll)
            {
                mNeedsCommentScroll = needsScroll;
                mRepaintAction();
            }
        }

        void DrawEditMode()
        {
            mCommentTextArea.OnGUI(EDIT_TEXTAREA_HEIGHT);
        }

        static void DrawEditingButtons(
            Rect headerRect,
            bool bIsSaving,
            Vector2 saveSize,
            Vector2 cancelSize,
            GUIContent saveContent,
            GUIContent cancelContent,
            Action saveAction,
            Action cancelAction)
        {
            using (new GuiEnabled(!bIsSaving))
            {
                Rect saveRect = new Rect(
                    headerRect.xMax - RIGHT_PADDING - cancelSize.x - BUTTON_SPACING - saveSize.x,
                    headerRect.y,
                    saveSize.x,
                    headerRect.height);

                Rect cancelRect = new Rect(
                    headerRect.xMax - RIGHT_PADDING - cancelSize.x,
                    headerRect.y,
                    cancelSize.x,
                    headerRect.height);

                if (GUI.Button(saveRect, saveContent, EditorStyles.miniButton))
                    saveAction();

                if (GUI.Button(cancelRect, cancelContent, EditorStyles.miniButton))
                    cancelAction();
            }
        }

        void DoEnterEditMode(string comment)
        {
            if (IsEditing)
                return;

            IsEditing = true;
            mOriginalComment = mComment ?? string.Empty;
            mCommentTextArea.Text = comment;
            mCommentTextArea.SetFocusAndSelectAll();
        }

        readonly Action mRepaintAction;
        readonly string mEmptyCommentText;

        string mComment;
        string mOriginalComment;

        Vector2 mCommentScrollPosition = Vector2.zero;

        bool mNeedsCommentScroll;
        float mCommentTextHeight = 0f;
        float mViewAvailableWidth = 0f;

        CommentTextArea mCommentTextArea;

        const float EDIT_TEXTAREA_HEIGHT = 90f;
        const float BUTTON_SPACING = 4f;
        const float RIGHT_PADDING = 4f;
    }
}
