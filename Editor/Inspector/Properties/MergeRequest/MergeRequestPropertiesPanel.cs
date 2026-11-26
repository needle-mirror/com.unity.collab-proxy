using System;
using System.Collections.Generic;

using UnityEditor;
using UnityEngine;

using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow.MergeRequest.Conversation;
using PlasticGui.WorkspaceWindow.QueryViews.MergeRequests;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.Views.Attributes;

namespace Unity.PlasticSCM.Editor.Inspector.Properties.MergeRequest
{
    internal class MergeRequestPropertiesPanel :
        LoadMergeRequestDetails.IMergeRequestDetailsView
    {
        internal MergeRequestHeaderPanel HeaderPanel { get { return mHeaderPanel; } }
        internal MergeRequestDescriptionPanel DescriptionPanel { get { return mDescriptionPanel; } }
        internal MergeRequestReviewersPanel ReviewersPanel { get { return mReviewersPanel; } }
        internal AttributesPanel AttributesPanel { get { return mAttributesPanel; } }
        internal string AttributesTitle { get { return mAttributesTitle; } }

        internal MergeRequestPropertiesPanel(
            Action repaint,
            IWorkspaceWindow workspaceWindow,
            EditorWindow parentWindow)
        {
            mRepaint = repaint;

            mHeaderPanel = new MergeRequestHeaderPanel(repaint);
            mDescriptionPanel = new MergeRequestDescriptionPanel(repaint);
            mReviewersPanel = new MergeRequestReviewersPanel(repaint);
            mAttributesFoldout = SessionState.GetBool(
                ATTRIBUTES_FOLDOUT_KEY, defaultValue: true);

            mAttributesPanel = new AttributesPanel(repaint, workspaceWindow, parentWindow);

            mLoadMergeRequestDetails = new LoadMergeRequestDetails(this);
        }

        internal void Update()
        {
            mAttributesPanel.Update();
        }

        internal void ResetForTesting()
        {
            ClearInfo();
        }

        internal void ClearInfo()
        {
            mLoadMergeRequestDetails.Cancel();

            mHeaderPanel.ClearInfo();
            mDescriptionPanel.ClearInfo();
            mReviewersPanel.ClearInfo();
            mAttributesTitle = null;
            mAttributesPanel.Clear();

            mRepaint();
        }

        internal void SetSelectedObject(SelectedRepObjectInfoData selectedRepObjectInfoData)
        {
            RepositorySpec repSpec = selectedRepObjectInfoData.RepSpec;
            ReviewInfo reviewInfo = (ReviewInfo)selectedRepObjectInfoData.ObjectInfo;

            mHeaderPanel.SetReviewInfo(repSpec, reviewInfo);
            mDescriptionPanel.SetReviewInfo(repSpec, reviewInfo);
            mReviewersPanel.ClearInfo();
            mAttributesTitle = GetAttributesTitle(reviewInfo);
            mAttributesPanel.Clear();
            mAttributesPanel.UpdateRepositorySpec(repSpec);
            mAttributesPanel.UpdateInfo(reviewInfo.TargetId);

            mLoadMergeRequestDetails.Load(repSpec, reviewInfo);

            mRepaint();
        }

        internal void OnHeaderGUI()
        {
            EditorGUILayout.BeginVertical(UnityStyles.Inspector.HeaderBackgroundStyle);

            mHeaderPanel.OnGUI();

            EditorGUILayout.EndVertical();

            Rect separatorRect = GUILayoutUtility.GetRect(
                0,
                1,
                GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(separatorRect, UnityStyles.Colors.BarBorder);
        }

        internal void OnInspectorGUI()
        {
            mScrollPosition = EditorGUILayout.BeginScrollView(mScrollPosition);

            GUILayout.Space(5);

            mDescriptionPanel.OnGUI();

            GUILayout.Space(5);

            mReviewersPanel.OnGUI();

            GUILayout.Space(5);

            DrawAttributes();

            GUILayout.Space(5);

            // The description label expands; this takes the leftover height instead.
            GUILayout.FlexibleSpace();

            EditorGUILayout.EndScrollView();
        }

        void LoadMergeRequestDetails.IMergeRequestDetailsView.ShowDetails(
            string ownerName,
            RepObjectInfo reviewedObject,
            string destinationBranchName,
            ConversationComment description,
            List<Reviewer> reviewers)
        {
            mHeaderPanel.SetResolvedInfo(
                ownerName,
                CodeReviewsOperations.GetSourceName(reviewedObject),
                destinationBranchName);
            mDescriptionPanel.SetDescription(description);
            mReviewersPanel.SetReviewers(reviewers);

            mRepaint();
        }

        void LoadMergeRequestDetails.IMergeRequestDetailsView.ShowDetailsError()
        {
            mDescriptionPanel.ClearInfo();

            mRepaint();
        }

        void DrawAttributes()
        {
            bool previousAttributesFoldout = mAttributesFoldout;
            mAttributesFoldout = mAttributesPanel.DrawFoldoutHeader(
                mAttributesFoldout, mAttributesTitle);

            if (previousAttributesFoldout != mAttributesFoldout)
                SessionState.SetBool(ATTRIBUTES_FOLDOUT_KEY, mAttributesFoldout);

            if (!mAttributesFoldout)
                return;

            mAttributesPanel.OnGUI();
        }

        static string GetAttributesTitle(ReviewInfo reviewInfo)
        {
            return reviewInfo.TargetType == ObjectType.Branch ?
                PlasticLocalization.Name.BranchAttributes.GetString() :
                PlasticLocalization.Name.ChangesetAttributes.GetString();
        }

        Vector2 mScrollPosition;
        string mAttributesTitle;
        bool mAttributesFoldout;

        readonly MergeRequestHeaderPanel mHeaderPanel;
        readonly MergeRequestDescriptionPanel mDescriptionPanel;
        readonly MergeRequestReviewersPanel mReviewersPanel;
        readonly AttributesPanel mAttributesPanel;
        readonly LoadMergeRequestDetails mLoadMergeRequestDetails;
        readonly Action mRepaint;

        const string ATTRIBUTES_FOLDOUT_KEY = "MergeRequestPropertiesPanel.AttributesFoldout";
    }
}
