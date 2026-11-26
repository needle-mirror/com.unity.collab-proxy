using System;
using System.Collections.Generic;

using UnityEditor;
using UnityEngine;

using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow.Attributes;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.Progress;
using Unity.PlasticSCM.Editor.Views.Properties;

namespace Unity.PlasticSCM.Editor.Views.Attributes
{
    internal class AttributesPanel :
        AttributesPanelOperations.IAttributesPanel,
        AttributePanel.IAttributesPanel
    {
        internal long ObjId { get { return mObjId; } }
        internal bool IsEmptyStateMessageVisible { get { return mbIsEmptyStateMessageVisible; } }

        internal AttributesPanel(
                Action repaint,
                IWorkspaceWindow workspaceWindow,
                EditorWindow window)
        {
            mRepaint = repaint;
            mWorkspaceWindow = workspaceWindow;
            mWindow = window;

            mProgressControls = new ProgressControlsForViews();
        }

        internal void UpdateRepositorySpec(RepositorySpec repSpec)
        {
            mRepSpec = repSpec;
        }

        internal void UpdateInfo(long objId)
        {
            if (objId == -1)
            {
                Clear();
                return;
            }

            if (mObjId == objId)
                return;

            mObjId = objId;

            ClearAttributePanels();
            AttributesPanelOperations.Refresh(
                mRepSpec, mObjId, mProgressControls, this);
        }

        internal void Clear()
        {
            mObjId = -1;

            ClearAttributePanels();
        }

        internal void Refresh()
        {
            if (mObjId == -1 || mRepSpec == null)
                return;

            mIsApplyingAttribute = false;
            AttributesPanelOperations.Refresh(
                mRepSpec, mObjId, mProgressControls, this);
        }

        internal void Update()
        {
            foreach (AttributePanel attributePanel in mAttributePanels)
                attributePanel.Update();

            if (!mbOpenApplyAttributeDialog)
                return;

            mbOpenApplyAttributeDialog = false;
            ApplyAttributesButton_Click();
        }

        internal void OnGUI()
        {
            if (mObjId == -1)
                return;

            if (mAttributePanels.Count == 0)
            {
                DrawEmptyState(mbIsEmptyStateMessageVisible);
            }
            else
            {
                using (new GUILayout.HorizontalScope())
                {
                    EditorGUILayout.Space(HORIZONTAL_MARGIN, false);

                    DrawAttributePanels(
                        mAttributePanels, mLastValidAvailableWidth - 2 * HORIZONTAL_MARGIN);

                    EditorGUILayout.Space(HORIZONTAL_MARGIN, false);
                }
            }

            Rect layoutRect = GUILayoutUtility.GetRect(0, 0, GUILayout.ExpandWidth(true));
            if (Event.current.type == EventType.Repaint)
            {
                mLastValidAvailableWidth = layoutRect.width;
            }

            DrawAddAttributeButton();
        }

        internal bool IsAvailable()
        {
            return mObjId != -1;
        }

        internal bool DrawFoldoutHeader(bool foldout, string label)
        {
            if (!IsAvailable())
                return foldout;

            Rect foldoutRect = GUILayoutUtility.GetRect(
                GUIContent.none,
                EditorStyles.foldout,
                GUILayout.ExpandWidth(true),
                GUILayout.Height(EditorGUIUtility.singleLineHeight));

            return EditorGUI.Foldout(foldoutRect, foldout, label, toggleOnLabelClick: true);
        }

        internal static GUIContent GetAddAttributeButtonContent()
        {
            return new GUIContent(PlasticLocalization.Name.AddAttributeButton.GetString());
        }

        void DrawAttributePanels(List<AttributePanel> attributePanels, float availableWidth)
        {
            float currentLineWidth = 0f;
            bool isNewLine = true;
            bool showScrollbar = mLastDesiredHeight > MAX_HEIGHT;

            if (showScrollbar)
                availableWidth -= UnityConstants.SCROLLBAR_WIDTH;

            mScrollPosition = GUILayout.BeginScrollView(
                mScrollPosition,
                false,
                false,
                GUIStyle.none,
                showScrollbar ? GUI.skin.verticalScrollbar : GUIStyle.none,
                GUILayout.Height(showScrollbar ? MAX_HEIGHT : mLastDesiredHeight));

            if (Event.current.type == EventType.Repaint)
                mLastDesiredHeight = 0;

            using (new GUILayout.VerticalScope())
            {
                foreach (AttributePanel attributePanel in attributePanels)
                {
                    float panelWidth = attributePanel.DesiredSize.x;

                    if (currentLineWidth + panelWidth >= availableWidth && !isNewLine)
                    {
                        GUILayout.EndHorizontal();
                        isNewLine = true;
                        currentLineWidth = 0f;
                    }

                    if (isNewLine)
                    {
                        GUILayout.BeginHorizontal();
                        isNewLine = false;

                        if (Event.current.type == EventType.Repaint)
                            mLastDesiredHeight += attributePanel.DesiredSize.y;
                    }

                    attributePanel.OnGUI(availableWidth);
                    currentLineWidth = currentLineWidth + panelWidth;
                }

                if (!isNewLine)
                    GUILayout.EndHorizontal();
            }

            GUILayout.EndScrollView();
        }

        void DrawAddAttributeButton()
        {
            if (GUILayout.Button(
                    GetAddAttributeButtonContent(),
                    UnityStyles.AttributesPanel.AddAttributeButton,
                    GUILayout.MinHeight(ADD_BUTTON_MIN_HEIGHT),
                    GUILayout.ExpandWidth(false)))
            {
                mbOpenApplyAttributeDialog = true;
            }
        }

        void ApplyAttributesButton_Click()
        {
            ApplyAttributeData applyAttributeData = AttributeDataDialog.BuildForApplyAttribute(
                mRepSpec, mWorkspaceWindow, mWindow);

            mIsApplyingAttribute = true;
            AttributesPanelOperations.ApplyAttribute(
                mRepSpec, mObjId, applyAttributeData, mProgressControls, this);
        }

        void AttributesPanelOperations.IAttributesPanel.Fill(
            AttributeRealizationInfo[] attributeRealizations)
        {
            bool shouldNotify = mIsApplyingAttribute;
            mIsApplyingAttribute = false;

            ClearAttributePanels();

            mbIsEmptyStateMessageVisible = attributeRealizations.Length == 0;

            foreach (AttributeRealizationInfo attribute in attributeRealizations)
            {
                AttributePanel attributePanel = new AttributePanel(
                    mRepSpec,
                    attribute,
                    mProgressControls,
                    this,
                    mWorkspaceWindow,
                    mWindow);

                mAttributePanels.Add(attributePanel);
            }

            if (shouldNotify)
                PropertiesRefreshNotifier.Notify();

            mRepaint();
        }

        void AttributesPanelOperations.IAttributesPanel.EnableApplyAttributesButton()
        {
        }

        void AttributesPanelOperations.IAttributesPanel.DisableApplyAttributesButton()
        {
        }

        void AttributePanel.IAttributesPanel.RemovePanel(AttributePanel attributePanel)
        {
            attributePanel.Dispose();
            mAttributePanels.Remove(attributePanel);

            if (mAttributePanels.Count > 0)
                return;

            mbIsEmptyStateMessageVisible = true;
        }

        void ClearAttributePanels()
        {
            foreach (AttributePanel attributePanel in mAttributePanels)
                attributePanel.Dispose();

            mAttributePanels.Clear();

            mbIsEmptyStateMessageVisible = false;
            mLastDesiredHeight = 0;
        }

        static void DrawEmptyState(bool bIsMessageVisible)
        {
            GUILayout.Label(
                bIsMessageVisible ?
                    PlasticLocalization.Name.EmptyAttributes.GetString() :
                    string.Empty,
                UnityStyles.AttributesPanel.EmptyState,
                GUILayout.MinHeight(EMPTY_STATE_HEIGHT));
        }

        float mLastDesiredHeight;
        float mLastValidAvailableWidth;
        Vector2 mScrollPosition;

        RepositorySpec mRepSpec;
        long mObjId;
        bool mbOpenApplyAttributeDialog;
        bool mIsApplyingAttribute;
        bool mbIsEmptyStateMessageVisible;
        readonly IProgressControls mProgressControls;
        readonly List<AttributePanel> mAttributePanels = new List<AttributePanel>();

        readonly Action mRepaint;
        readonly IWorkspaceWindow mWorkspaceWindow;
        readonly EditorWindow mWindow;

        const int HORIZONTAL_MARGIN = 2;
        const float MAX_HEIGHT = 90f;
        const float EMPTY_STATE_HEIGHT = 28f;
        const float ADD_BUTTON_MIN_HEIGHT = 24f;
    }
}
