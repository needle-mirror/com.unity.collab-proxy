using System;
using System.Collections.Generic;

using UnityEditor;
using UnityEngine;

using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow.BranchExplorer;
using PlasticGui.WorkspaceWindow.QueryViews;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.Avatar;
using Unity.PlasticSCM.Editor.Views.MergeRequests;
using Unity.PlasticSCM.Editor.Views.Properties;

namespace Unity.PlasticSCM.Editor.Inspector.Properties.MergeRequest
{
    internal class MergeRequestHeaderPanel
    {
        internal string OwnerName { get { return mOwnerName; } }
        internal string Title { get { return mTitle; } }
        internal string Details { get { return mDetails; } }
        internal string Branches { get { return mBranches; } }
        internal string MergeRequestStatus { get { return mMergeRequestStatus; } }
        internal Texture MergeRequestStatusIcon { get { return mMergeRequestStatusIcon; } }
        internal string ReviewStatus { get { return mReviewStatus; } }
        internal Texture ReviewStatusIcon { get { return mReviewStatusIcon; } }
        internal GUIContent CommentsCount { get { return mCommentsCount; } }
        internal GUIContent UnresolvedIssuesCount { get { return mUnresolvedIssuesCount; } }
        internal List<string> TitleLinkLines { get { return mTitleLinkLines; } }
        internal List<Rect> TitleLinkRects { get { return mTitleLinkRects; } }

        internal MergeRequestHeaderPanel(Action repaint)
        {
            mRepaint = repaint;
        }

        internal void SetReviewInfo(RepositorySpec repSpec, ReviewInfo reviewInfo)
        {
            mReviewInfo = reviewInfo;

            mTitle = GetTitle(repSpec, reviewInfo);
            mTitleLinkText = GetColumnText(
                repSpec, reviewInfo, PlasticLocalization.Name.ReviewTitleColumn);
            mRepositoryName = RepObjectPropertiesView.GetRepositoryName(repSpec);

            mMergeRequestStatus = reviewInfo.IsMergeRequest ?
                GetColumnText(
                    repSpec, reviewInfo, PlasticLocalization.Name.MergeRequestStatusColumn) :
                null;
            mMergeRequestStatusIcon = reviewInfo.IsMergeRequest ?
                MergeRequestStatusVisuals.GetIcon(reviewInfo) :
                null;
            mReviewStatus = GetColumnText(
                repSpec, reviewInfo, PlasticLocalization.Name.ReviewStatusColumn);
            mReviewStatusIcon = CodeReviewStatusVisuals.GetIcon(
                (CodeReviewStatus)reviewInfo.StatusId);

            mCommentsCount = GetCountContent(
                Math.Max(0, reviewInfo.UserCommentsCount),
                Images.GetCommentIcon(),
                PlasticLocalization.Name.CommentsCellTooltip);
            mUnresolvedIssuesCount = GetCountContent(
                Math.Max(0, reviewInfo.UnansweredQuestionsCount) +
                    Math.Max(0, reviewInfo.UnresolvedChangesCount),
                Images.GetUnresolvedIssuesIcon(),
                PlasticLocalization.Name.UnresolvedIssuesCellTooltip);

            mOwnerName = null;
            mDetails = null;
            mBranches = null;
        }

        internal void SetResolvedInfo(
            string ownerName,
            string sourceName,
            string destinationBranchName)
        {
            mOwnerName = ownerName;
            mDetails = PlasticLocalization.Name.DiffHeaderDetailsStringFormat.GetString(
                ownerName, mReviewInfo.LocalTimeStamp);
            mBranches = GetBranches(sourceName, destinationBranchName);
        }

        internal void ClearInfo()
        {
            mReviewInfo = null;
            mOwnerName = null;
            mTitle = null;
            mTitleLinkText = null;
            mRepositoryName = null;
            mDetails = null;
            mBranches = null;
            mMergeRequestStatus = null;
            mMergeRequestStatusIcon = null;
            mReviewStatus = null;
            mReviewStatusIcon = null;
            mCommentsCount = null;
            mUnresolvedIssuesCount = null;
        }

        internal void OnGUI()
        {
            DoOnGUI(bDrawTitleLink: false);
        }

        internal void OnGUIWithTitleLink()
        {
            DoOnGUI(bDrawTitleLink: true);
        }

        internal float GetPreferredWidth()
        {
            return Mathf.Max(
                GetTitleLinkWidth(),
                GetDescriptionWidth(mBranches),
                GetDescriptionWidth(mDetails),
                GetSum(GetStatusItemWidths(GetStatusBadges(), GetStatusCounts())));
        }

        internal static List<int> GetItemsPerLine(
            List<float> itemWidths, float availableWidth)
        {
            List<int> result = new List<int>();

            int itemsInLine = 0;
            float lineWidth = 0;

            foreach (float itemWidth in itemWidths)
            {
                if (itemsInLine > 0 && lineWidth + itemWidth > availableWidth)
                {
                    result.Add(itemsInLine);
                    itemsInLine = 0;
                    lineWidth = 0;
                }

                itemsInLine++;
                lineWidth += itemWidth;
            }

            if (itemsInLine > 0)
                result.Add(itemsInLine);

            return result;
        }

        void DoOnGUI(bool bDrawTitleLink)
        {
            if (mReviewInfo == null)
                return;

            GUILayout.Space(VERTICAL_SPACE);

            GUILayout.BeginHorizontal();

            if (!bDrawTitleLink)
            {
                GUILayout.Space(AVATAR_LEFT_SPACE);

                PropertiesHeaderDrawer.DrawImage(GetAvatar.ForEmail(mOwnerName, mRepaint));

                GUILayout.Space(AVATAR_RIGHT_SPACE);
            }

            GUILayout.BeginVertical();

            Rect availableWidthRect = GUILayoutUtility.GetRect(
                0, 0, GUILayout.ExpandWidth(true));

            if (bDrawTitleLink)
            {
                DrawTitleLink();
            }
            else
            {
                PropertiesHeaderDrawer.DrawTitleWithRepositoryName(
                    mTitle, mRepositoryName, availableWidthRect.width);
            }

            GUILayout.Space(3);

            DrawDescriptionLine(mBranches, availableWidthRect.width);
            DrawDescriptionLine(mDetails, availableWidthRect.width);

            GUILayout.Space(8);

            DrawStatusLines();

            GUILayout.Space(VERTICAL_SPACE);
            GUILayout.EndVertical();

            UpdateAvailableWidth(availableWidthRect.width);

            GUILayout.EndHorizontal();
        }

        void DrawTitleLink()
        {
            GUIStyle linkStyle = UnityStyles.PropertiesPanel.TitleLink;

            float lineWidth = mAvailableWidth - linkStyle.margin.horizontal;

            mTitleLinkLines = TitleLines.Split(
                mTitleLinkText,
                lineWidth,
                lineWidth,
                TITLE_LINK_MAX_LINES,
                text => linkStyle.CalcSize(new GUIContent(text)).x);

            bool bIsRepaint = Event.current.type == EventType.Repaint;

            if (bIsRepaint)
                mTitleLinkRects.Clear();

            for (int i = 0; i < mTitleLinkLines.Count; i++)
            {
                GUIContent lineContent = new GUIContent(mTitleLinkLines[i]);
                Vector2 lineSize = linkStyle.CalcSize(lineContent);

                Rect lineRect = GUILayoutUtility.GetRect(
                    0, lineSize.x, lineSize.y, lineSize.y, linkStyle);

                GUI.Label(lineRect, lineContent, linkStyle);

                if (bIsRepaint)
                    mTitleLinkRects.Add(lineRect);
            }
        }

        void DrawStatusLines()
        {
            List<GUIContent> badges = GetStatusBadges();
            List<GUIContent> counts = GetStatusCounts();

            GUIStyle badgeStyle = UnityStyles.PropertiesPanel.StatusBadge;
            GUIStyle countStyle = UnityStyles.PropertiesPanel.StatusCount;
            Vector2 countIconSize = new Vector2(COUNT_ICON_SIZE, COUNT_ICON_SIZE);

            List<float> itemWidths = GetStatusItemWidths(badges, counts);

            int itemIndex = 0;

            foreach (int itemsInLine in GetItemsPerLine(itemWidths, mAvailableWidth))
            {
                GUILayout.BeginHorizontal();

                for (int i = 0; i < itemsInLine; i++, itemIndex++)
                {
                    if (itemIndex < badges.Count)
                    {
                        DrawStatusItem(badges[itemIndex], badgeStyle);
                        continue;
                    }

                    using (new EditorGUIUtility.IconSizeScope(countIconSize))
                        DrawStatusItem(counts[itemIndex - badges.Count], countStyle);
                }

                GUILayout.EndHorizontal();
            }
        }

        // The lines use the width of the last repaint, so the layout and the repaint
        // events of a frame put the same items in each line.
        void UpdateAvailableWidth(float availableWidth)
        {
            if (Event.current.type != EventType.Repaint || availableWidth <= 1)
                return;

            if (Mathf.Approximately(availableWidth, mAvailableWidth))
                return;

            mAvailableWidth = availableWidth;
            mRepaint();
        }

        float GetTitleLinkWidth()
        {
            if (mTitleLinkText == null)
                return 0;

            return GetItemWidth(
                new GUIContent(mTitleLinkText), UnityStyles.PropertiesPanel.TitleLink);
        }

        List<GUIContent> GetStatusBadges()
        {
            List<GUIContent> result = new List<GUIContent>();

            AddStatusBadge(result, mMergeRequestStatus, mMergeRequestStatusIcon);
            AddStatusBadge(result, mReviewStatus, mReviewStatusIcon);

            return result;
        }

        List<GUIContent> GetStatusCounts()
        {
            List<GUIContent> result = new List<GUIContent>();

            if (mCommentsCount != null)
                result.Add(mCommentsCount);

            if (mUnresolvedIssuesCount != null)
                result.Add(mUnresolvedIssuesCount);

            return result;
        }

        static void AddStatusBadge(List<GUIContent> badges, string text, Texture icon)
        {
            if (string.IsNullOrEmpty(text))
                return;

            badges.Add(new GUIContent(text, icon));
        }

        static List<float> GetStatusItemWidths(List<GUIContent> badges, List<GUIContent> counts)
        {
            GUIStyle badgeStyle = UnityStyles.PropertiesPanel.StatusBadge;
            GUIStyle countStyle = UnityStyles.PropertiesPanel.StatusCount;

            List<float> result = new List<float>();

            foreach (GUIContent badge in badges)
                result.Add(GetItemWidth(badge, badgeStyle));

            using (new EditorGUIUtility.IconSizeScope(
                new Vector2(COUNT_ICON_SIZE, COUNT_ICON_SIZE)))
            {
                foreach (GUIContent count in counts)
                    result.Add(GetItemWidth(count, countStyle));
            }

            return result;
        }

        static float GetDescriptionWidth(string text)
        {
            if (string.IsNullOrEmpty(text))
                return 0;

            return GetItemWidth(new GUIContent(text), UnityStyles.PropertiesPanel.Description);
        }

        static float GetSum(List<float> values)
        {
            float result = 0;

            foreach (float value in values)
                result += value;

            return result;
        }

        static float GetItemWidth(GUIContent content, GUIStyle style)
        {
            return style.CalcSize(content).x + style.margin.horizontal;
        }

        static void DrawStatusItem(GUIContent content, GUIStyle style)
        {
            GUILayout.Label(content, style, GUILayout.Width(style.CalcSize(content).x));
        }

        static void DrawDescriptionLine(string text, float availableWidth)
        {
            if (string.IsNullOrEmpty(text))
                return;

            PropertiesHeaderDrawer.DrawSelectableLabel(
                text, UnityStyles.PropertiesPanel.Description, availableWidth);
        }

        static string GetTitle(RepositorySpec repSpec, ReviewInfo reviewInfo)
        {
            string objectName = reviewInfo.IsMergeRequest ?
                PlasticLocalization.Name.MergeRequestSectionTitle.GetString() :
                PlasticLocalization.Name.CodeReviewSectionTitle.GetString();

            return string.Concat(
                GetColumnText(repSpec, reviewInfo, PlasticLocalization.Name.ReviewTitleColumn),
                " ",
                "(",
                objectName,
                ")");
        }

        static string GetBranches(string sourceName, string destinationBranchName)
        {
            if (string.IsNullOrEmpty(destinationBranchName))
                return sourceName;

            return string.Format("{0} → {1}", sourceName, destinationBranchName);
        }

        static GUIContent GetCountContent(
            int count, Texture icon, PlasticLocalization.Name tooltipFormat)
        {
            if (count <= 0)
                return null;

            return new GUIContent(count.ToString(), icon, tooltipFormat.GetString(count));
        }

        static string GetColumnText(
            RepositorySpec repSpec,
            ReviewInfo reviewInfo,
            PlasticLocalization.Name column)
        {
            return RepObjectInfoView.GetColumnText(repSpec, reviewInfo, column.GetString());
        }

        ReviewInfo mReviewInfo;
        string mOwnerName;
        string mTitle;
        string mTitleLinkText;
        string mRepositoryName;
        string mDetails;
        string mBranches;
        string mMergeRequestStatus;
        Texture mMergeRequestStatusIcon;
        string mReviewStatus;
        Texture mReviewStatusIcon;
        GUIContent mCommentsCount;
        GUIContent mUnresolvedIssuesCount;

        List<string> mTitleLinkLines = new List<string>();
        float mAvailableWidth = float.MaxValue;

        readonly List<Rect> mTitleLinkRects = new List<Rect>();
        readonly Action mRepaint;

        internal const float VERTICAL_SPACE = 5;

        const float COUNT_ICON_SIZE = 14;
        const float AVATAR_LEFT_SPACE = 7;
        const float AVATAR_RIGHT_SPACE = 5;
        const int TITLE_LINK_MAX_LINES = 2;
    }
}
