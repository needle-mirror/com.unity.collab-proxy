using System;

using UnityEditor;
using UnityEngine.UIElements;

using Codice.CM.Common;
using PlasticGui;
using Unity.PlasticSCM.Editor.Inspector.Properties.Attributes;
using Unity.PlasticSCM.Editor.Inspector.Properties.Header;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.Views.Properties;

using CommentsPanel = Unity.PlasticSCM.Editor.Inspector.Properties.Comments.CommentsPanel;

namespace Unity.PlasticSCM.Editor.Inspector.Properties
{
    internal class PropertiesPanel : VisualElement
    {
        internal PropertiesHeaderPanel HeaderPanel { get { return mHeaderPanel; } }
        internal CommentsPanel CommentsPanel { get { return mCommentsPanel; } }
        internal RepObjectAttributesPanel AttributesPanel { get { return mAttributesPanel; } }

        internal PropertiesPanel(
            Action repaintAction,
            IWorkspaceWindow workspaceWindow,
            EditorWindow window)
        {
            mRepaintAction = repaintAction;

            BuildComponents(
                workspaceWindow,
                window,
                out mHeaderPanel,
                out mCommentsPanel,
                out mAttributesPanel);

            UpdateAttributesBottomSpace();
        }

        internal void OnEnable()
        {
            mCommentsPanel.OnEnable();
            mAttributesPanel.OnEnable();

            mAttributesPanel.Foldout.RegisterValueChangedCallback(
                AttributesFoldout_OnValueChanged);
        }

        internal void OnDisable()
        {
            mCommentsPanel.OnDisable();
            mAttributesPanel.OnDisable();

            mAttributesPanel.Foldout.UnregisterValueChangedCallback(
                AttributesFoldout_OnValueChanged);
        }

        internal void ClearInfo()
        {
            mCommentsPanel.ClearInfo();
            mAttributesPanel.ClearInfo();
            mHeaderPanel.ClearInfo();

            mSelectedObject = null;
            mRepSpec = null;

            mRepaintAction();
        }

        internal void SetIsFollowedByPanel(bool bIsFollowedByPanel)
        {
            mbIsFollowedByPanel = bIsFollowedByPanel;
            UpdateAttributesBottomSpace();
        }

        internal void UpdateInfo(
            RepObjectInfo selectedObject,
            RepositorySpec repSpec)
        {
            mSelectedObject = selectedObject;
            mRepSpec = repSpec;

            mAttributesPanel.ClearInfo();
            mCommentsPanel.UpdateSelectedObject(mSelectedObject, mRepSpec);

            mAttributesPanel.UpdateRepositorySpec(mRepSpec);
            mAttributesPanel.UpdateInfo(mSelectedObject.Id);

            mHeaderPanel.UpdateSelectedObject(mSelectedObject, mRepSpec);

            mRepaintAction();
        }

        internal void Update()
        {
            mHeaderPanel.Update();

            if (mSelectedObject == null ||
                mRepSpec == null ||
                mLastRefreshVersion == PropertiesRefreshNotifier.Version)
                return;

            mLastRefreshVersion = PropertiesRefreshNotifier.Version;
            RefreshCommentAndAttributes();
        }

        void OnCommentSaved()
        {
            PropertiesRefreshNotifier.Notify();
            mLastRefreshVersion = PropertiesRefreshNotifier.Version;
        }

        void AttributesFoldout_OnValueChanged(ChangeEvent<bool> evt)
        {
            UpdateAttributesBottomSpace();
        }

        void UpdateAttributesBottomSpace()
        {
            bool bHasBottomSpace =
                mAttributesPanel.Foldout.value || !mbIsFollowedByPanel;

            mAttributesPanel.style.marginBottom = bHasBottomSpace ? BOTTOM_SPACE : 0;
        }

        void RefreshCommentAndAttributes()
        {
            mCommentsPanel.Refresh();
            mAttributesPanel.Refresh();
            mHeaderPanel.RefreshReplicationSource();
            mRepaintAction();
        }

        void BuildComponents(
            IWorkspaceWindow workspaceWindow,
            EditorWindow window,
            out PropertiesHeaderPanel headerPanel,
            out CommentsPanel commentsPanel,
            out RepObjectAttributesPanel attributesPanel)
        {
            style.flexShrink = 0;
            style.backgroundColor = UnityStyles.Colors.InspectorHeaderBackground;

            headerPanel = new PropertiesHeaderPanel();
            headerPanel.style.flexShrink = 0;

            commentsPanel = new CommentsPanel(
                PlasticLocalization.Name.CommentsLabelSingular.GetString(),
                PlasticLocalization.Name.NoCommentSet.GetString(),
                COMMENTS_FOLDOUT_KEY,
                OnCommentSaved);
            commentsPanel.style.flexShrink = 0;

            attributesPanel = new RepObjectAttributesPanel(
                PlasticLocalization.Name.Attributes.GetString(),
                ATTRIBUTES_FOLDOUT_KEY,
                workspaceWindow,
                window);
            attributesPanel.style.marginTop = ATTRIBUTES_TOP_SPACE;

            Add(headerPanel);
            Add(commentsPanel);
            Add(attributesPanel);
        }

        RepObjectInfo mSelectedObject;
        RepositorySpec mRepSpec;

        long mLastRefreshVersion = PropertiesRefreshNotifier.Version;
        bool mbIsFollowedByPanel;

        readonly PropertiesHeaderPanel mHeaderPanel;
        readonly CommentsPanel mCommentsPanel;
        readonly RepObjectAttributesPanel mAttributesPanel;
        readonly Action mRepaintAction;

        internal const string COMMENTS_FOLDOUT_KEY = "PropertiesPanel.CommentsFoldout";
        internal const string ATTRIBUTES_FOLDOUT_KEY = "PropertiesPanel.AttributesFoldout";

        const int ATTRIBUTES_TOP_SPACE = 5;
        const int BOTTOM_SPACE = 9;
    }
}
