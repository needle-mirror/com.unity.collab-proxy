using System;

using UnityEditor;

using Codice.Client.Common;
using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow.MergeRequest.Conversation;
using Unity.PlasticSCM.Editor.Views.Properties;

namespace Unity.PlasticSCM.Editor.Inspector.Properties.MergeRequest
{
    internal class MergeRequestDescriptionPanel
    {
        internal CommentsPanel CommentsPanel { get { return mCommentsPanel; } }
        internal string Description { get { return mDescription; } }
        internal bool IsEditable { get { return mDescription != null && !mbIsSaving; } }

        internal MergeRequestDescriptionPanel(Action repaint)
        {
            mRepaint = repaint;

            mFoldout = SessionState.GetBool(FOLDOUT_KEY, defaultValue: true);

            mCommentsPanel = new CommentsPanel(
                repaint, PlasticLocalization.Name.NoDescriptionSet.GetString());
        }

        internal void SetReviewInfo(RepositorySpec repSpec, ReviewInfo reviewInfo)
        {
            PersistDraftIfNeeded();

            mReviewInfo = reviewInfo;
            mActiveReviewPanel = new ReviewDescriptionPanel(this);
            mOperations = new DescriptionPanelOperations(
                mActiveReviewPanel, GuiMessage.Get(), repSpec, reviewInfo.Id);

            mDescription = null;
            mbIsSaving = false;
            mbIsSaveRequested = false;
            mCommentsPanel.ClearInfo();
        }

        internal void SetDescription(ConversationComment description)
        {
            mOperations.Initialize(description);

            TryRestoreDraft();
        }

        internal void ClearInfo()
        {
            PersistDraftIfNeeded();

            mReviewInfo = null;
            mActiveReviewPanel = null;
            mOperations = null;
            mDescription = null;
            mbIsSaving = false;
            mbIsSaveRequested = false;
            mCommentsPanel.ClearInfo();
        }

        internal void Edit()
        {
            mOperations.EditDescription();

            mFoldout = true;
            SessionState.SetBool(FOLDOUT_KEY, true);
        }

        internal void Save()
        {
            mbIsSaveRequested = true;

            mOperations.UpdateDescription();
        }

        internal void Cancel()
        {
            ClearDraft();

            mOperations.DiscardChanges();
        }

        internal void OnGUI()
        {
            if (mReviewInfo == null)
                return;

            DrawFoldoutHeader();

            if (mFoldout)
                mCommentsPanel.OnGUI();
        }

        void ShowAddDescription(string description)
        {
            mCommentsPanel.RestoreDraft(description ?? string.Empty);

            mRepaint();
        }

        void SetSaving(bool bIsSaving)
        {
            mbIsSaving = bIsSaving;

            mRepaint();
        }

        void ShowDescription(string description)
        {
            mDescription = description;
            mCommentsPanel.ExitEditMode(description);

            if (mbIsSaveRequested)
            {
                mbIsSaveRequested = false;
                ClearDraft();
            }

            mRepaint();
        }

        void DrawFoldoutHeader()
        {
            bool previousFoldout = mFoldout;
            mFoldout = mCommentsPanel.DrawFoldoutHeader(
                mFoldout,
                PlasticLocalization.Name.MergeRequestDescriptionLabel.GetString(),
                mDescription != null,
                mbIsSaving,
                Edit,
                Save,
                Cancel);

            if (previousFoldout != mFoldout)
                SessionState.SetBool(FOLDOUT_KEY, mFoldout);
        }

        void PersistDraftIfNeeded()
        {
            if (mReviewInfo == null || !mCommentsPanel.IsDirty)
                return;

            SessionState.SetString(GetDraftKey(mReviewInfo), mCommentsPanel.EditedComment);
        }

        void TryRestoreDraft()
        {
            string draft = SessionState.GetString(GetDraftKey(mReviewInfo), null);

            if (string.IsNullOrEmpty(draft))
                return;

            mCommentsPanel.RestoreDraft(draft);

            mFoldout = true;
            SessionState.SetBool(FOLDOUT_KEY, true);
        }

        void ClearDraft()
        {
            if (mReviewInfo == null)
                return;

            SessionState.EraseString(GetDraftKey(mReviewInfo));
        }

        static string GetDraftKey(ReviewInfo reviewInfo)
        {
            return string.Format(DRAFT_KEY_FORMAT, reviewInfo.GUID.ToString());
        }

        ReviewInfo mReviewInfo;
        ReviewDescriptionPanel mActiveReviewPanel;
        DescriptionPanelOperations mOperations;
        string mDescription;
        bool mFoldout;
        bool mbIsSaving;
        bool mbIsSaveRequested;

        readonly CommentsPanel mCommentsPanel;
        readonly Action mRepaint;

        const string DRAFT_KEY_FORMAT = "MergeRequestDescriptionDraft|{0}";
        const string FOLDOUT_KEY = "MergeRequestPropertiesPanel.DescriptionFoldout";

        // The operations of a review call back after their save finishes, possibly when
        // another review is selected; only the active review may update the panel.
        class ReviewDescriptionPanel : DescriptionPanelOperations.IDescriptionPanel
        {
            internal ReviewDescriptionPanel(MergeRequestDescriptionPanel owner)
            {
                mOwner = owner;
            }

            string DescriptionPanelOperations.IDescriptionPanel.GetDescription()
            {
                return mOwner.mCommentsPanel.EditedComment;
            }

            void DescriptionPanelOperations.IDescriptionPanel.ShowNoDescriptionPanel()
            {
                if (!IsActive())
                    return;

                mOwner.ShowDescription(string.Empty);
            }

            void DescriptionPanelOperations.IDescriptionPanel.ShowDescriptionPanel(
                ConversationComment description)
            {
                if (!IsActive())
                    return;

                mOwner.ShowDescription(description.GetText());
            }

            void DescriptionPanelOperations.IDescriptionPanel.ShowAddDescriptionPanel(
                string description)
            {
                if (!IsActive())
                    return;

                mOwner.ShowAddDescription(description);
            }

            void DescriptionPanelOperations.IDescriptionPanel.EnableButtons()
            {
                if (!IsActive())
                    return;

                mOwner.SetSaving(false);
            }

            void DescriptionPanelOperations.IDescriptionPanel.DisableButtons()
            {
                if (!IsActive())
                    return;

                mOwner.SetSaving(true);
            }

            bool IsActive()
            {
                return mOwner.mActiveReviewPanel == this;
            }

            readonly MergeRequestDescriptionPanel mOwner;
        }
    }
}
