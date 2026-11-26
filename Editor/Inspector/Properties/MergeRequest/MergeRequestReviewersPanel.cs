using System;
using System.Collections.Generic;

using UnityEditor;
using UnityEngine;

using PlasticGui;
using PlasticGui.WorkspaceWindow.MergeRequest.Conversation;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.Avatar;
using Unity.PlasticSCM.Editor.Views.MergeRequests;

namespace Unity.PlasticSCM.Editor.Inspector.Properties.MergeRequest
{
    internal class MergeRequestReviewersPanel
    {
        internal List<Reviewer> Reviewers { get { return mReviewers; } }

        internal MergeRequestReviewersPanel(Action repaint)
        {
            mRepaint = repaint;

            mFoldout = SessionState.GetBool(FOLDOUT_KEY, defaultValue: true);
        }

        internal void SetReviewers(List<Reviewer> reviewers)
        {
            mReviewers = reviewers;
        }

        internal void ClearInfo()
        {
            mReviewers = null;
        }

        internal void OnGUI()
        {
            bool previousFoldout = mFoldout;
            mFoldout = EditorGUILayout.Foldout(
                mFoldout,
                PlasticLocalization.Name.Reviewers.GetString(),
                toggleOnLabelClick: true);

            if (previousFoldout != mFoldout)
                SessionState.SetBool(FOLDOUT_KEY, mFoldout);

            if (!mFoldout || mReviewers == null)
                return;

            if (mReviewers.Count == 0)
            {
                GUILayout.Label(
                    PlasticLocalization.Name.NoReviewersAddedYet.GetString(),
                    UnityStyles.PropertiesPanel.ReviewersEmptyState,
                    GUILayout.MinHeight(ROW_HEIGHT));
                return;
            }

            foreach (Reviewer reviewer in mReviewers)
                DrawReviewer(reviewer, mRepaint);
        }

        internal static Texture GetReviewerImage(Reviewer reviewer, Action repaint)
        {
            if (reviewer.Info.Reviewer.IsGroup)
                return Images.GetGroupIcon();

            return GetAvatar.ForEmail(reviewer.Name, repaint);
        }

        static void DrawReviewer(Reviewer reviewer, Action repaint)
        {
            GUILayout.Space(ROW_MARGIN);

            GUILayout.BeginHorizontal(GUILayout.Height(IMAGE_SIZE));

            GUILayout.Space(INDENT);

            DrawCenteredImage(
                CodeReviewStatusVisuals.GetIcon(reviewer.Info.Status),
                STATUS_IMAGE_SIZE,
                STATUS_IMAGE_SIZE);

            GUILayout.Space(ROW_MARGIN);

            DrawCenteredImage(
                GetReviewerImage(reviewer, repaint),
                IMAGE_SIZE,
                reviewer.Info.Reviewer.IsGroup ? GROUP_IMAGE_SIZE : IMAGE_SIZE);

            GUILayout.Space(ROW_MARGIN);

            GUILayout.Label(
                reviewer.Name,
                UnityStyles.PropertiesPanel.ReviewerName,
                GUILayout.Height(IMAGE_SIZE),
                GUILayout.ExpandWidth(false));

            if (reviewer.IsAuthor)
            {
                GUILayout.Space(ROW_MARGIN);
                DrawAuthorBadge();
            }

            GUILayout.FlexibleSpace();

            GUILayout.EndHorizontal();

            GUILayout.Space(ROW_MARGIN);
        }

        static void DrawCenteredImage(Texture image, float width, float imageSize)
        {
            Rect rect = GUILayoutUtility.GetRect(
                width,
                IMAGE_SIZE,
                GUILayout.Width(width),
                GUILayout.Height(IMAGE_SIZE));

            if (image == null)
                return;

            Rect imageRect = new Rect(
                rect.x + (rect.width - imageSize) / 2,
                rect.y + (rect.height - imageSize) / 2,
                imageSize,
                imageSize);

            GUI.DrawTexture(imageRect, image, ScaleMode.ScaleToFit);
        }

        static void DrawAuthorBadge()
        {
            GUILayout.BeginVertical(
                GUILayout.Height(IMAGE_SIZE), GUILayout.ExpandWidth(false));
            GUILayout.FlexibleSpace();

            GUILayout.Label(
                PlasticLocalization.Name.Author.GetString(),
                UnityStyles.PropertiesPanel.AuthorBadge,
                GUILayout.ExpandWidth(false));

            GUILayout.FlexibleSpace();
            GUILayout.EndVertical();
        }

        List<Reviewer> mReviewers;
        bool mFoldout;

        readonly Action mRepaint;

        const float INDENT = 12f;
        const float ROW_MARGIN = 5f;
        const float IMAGE_SIZE = 24f;
        const float STATUS_IMAGE_SIZE = 20f;
        const float GROUP_IMAGE_SIZE = 18f;
        const float ROW_HEIGHT = IMAGE_SIZE + 2 * ROW_MARGIN;
        const string FOLDOUT_KEY = "MergeRequestPropertiesPanel.ReviewersFoldout";
    }
}
