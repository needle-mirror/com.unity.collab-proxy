using System.Collections.Generic;

using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow.Attributes;
using Unity.PlasticSCM.Editor.UI.Progress;
using Unity.PlasticSCM.Editor.UI.UIElements;
using Unity.PlasticSCM.Editor.Views.Attributes;
using Unity.PlasticSCM.Editor.Views.Properties;

namespace Unity.PlasticSCM.Editor.Inspector.Properties.Attributes
{
    internal class RepObjectAttributesList :
        VisualElement,
        AttributesPanelOperations.IAttributesPanel,
        AttributePanel.IAttributesPanel
    {
        internal long ObjId { get { return mObjId; } }
        internal ScrollView ScrollView { get { return mScrollView; } }

        internal RepObjectAttributesList(
            Button addButton,
            VisualElement emptyStateRow,
            UnityEngine.UIElements.Label emptyStateMessage,
            IProgressControls progressControls,
            IWorkspaceWindow workspaceWindow,
            EditorWindow window)
        {
            mAddButton = addButton;
            mEmptyStateRow = emptyStateRow;
            mEmptyStateMessage = emptyStateMessage;
            mProgressControls = progressControls;
            mWorkspaceWindow = workspaceWindow;
            mWindow = window;

            BuildComponents();
        }

        internal void OnEnable()
        {
            mbIsEnabled = true;

            foreach (AttributePanel attributePanel in mAttributePanels)
                attributePanel.OnEnable();
        }

        internal void OnDisable()
        {
            mbIsEnabled = false;

            foreach (AttributePanel attributePanel in mAttributePanels)
                attributePanel.OnDisable();
        }

        internal void UpdateRepositorySpec(RepositorySpec repSpec)
        {
            mRepSpec = repSpec;
        }

        internal void UpdateInfo(long objId)
        {
            if (objId == -1)
            {
                ClearInfo();
                return;
            }

            if (mObjId == objId)
                return;

            mObjId = objId;

            ClearAttributePanels();
            AttributesPanelOperations.Refresh(
                mRepSpec, mObjId, mProgressControls, this);
        }

        internal void ClearInfo()
        {
            mObjId = -1;

            ClearAttributePanels();
        }

        internal void Refresh()
        {
            if (mObjId == -1 || mRepSpec == null)
                return;

            mbIsApplyingAttribute = false;
            AttributesPanelOperations.Refresh(
                mRepSpec, mObjId, mProgressControls, this);
        }

        internal void AddAttribute()
        {
            ApplyAttributeData applyAttributeData = AttributeDataDialog.BuildForApplyAttribute(
                mRepSpec, mWorkspaceWindow, mWindow);

            mbIsApplyingAttribute = true;
            AttributesPanelOperations.ApplyAttribute(
                mRepSpec, mObjId, applyAttributeData, mProgressControls, this);
        }

        void AttributesPanelOperations.IAttributesPanel.Fill(
            AttributeRealizationInfo[] attributeRealizations)
        {
            bool bShouldNotify = mbIsApplyingAttribute;
            mbIsApplyingAttribute = false;

            ClearAttributePanels();

            foreach (AttributeRealizationInfo attribute in attributeRealizations)
            {
                AttributePanel attributePanel = new AttributePanel(
                    mRepSpec,
                    attribute,
                    mProgressControls,
                    this,
                    mWorkspaceWindow,
                    mWindow);

                if (!mbIsEnabled)
                    attributePanel.OnDisable();

                mAttributePanels.Add(attributePanel);
                mScrollView.Add(attributePanel);
            }

            bool bIsEmpty = attributeRealizations.Length == 0;
            SetEmptyState(bIsRowVisible: bIsEmpty, bIsMessageVisible: bIsEmpty);

            if (bShouldNotify)
                PropertiesRefreshNotifier.Notify();
        }

        void AttributesPanelOperations.IAttributesPanel.EnableApplyAttributesButton()
        {
            mAddButton.SetEnabled(true);
        }

        void AttributesPanelOperations.IAttributesPanel.DisableApplyAttributesButton()
        {
            mAddButton.SetEnabled(false);
        }

        void AttributePanel.IAttributesPanel.RemovePanel(AttributePanel attributePanel)
        {
            attributePanel.Dispose();
            attributePanel.RemoveFromHierarchy();
            mAttributePanels.Remove(attributePanel);

            if (mAttributePanels.Count > 0)
                return;

            SetEmptyState(bIsRowVisible: true, bIsMessageVisible: true);
        }

        void ClearAttributePanels()
        {
            foreach (AttributePanel attributePanel in mAttributePanels)
            {
                attributePanel.Dispose();
                attributePanel.RemoveFromHierarchy();
            }

            mAttributePanels.Clear();

            mScrollView.scrollOffset = Vector2.zero;

            SetEmptyState(bIsRowVisible: true, bIsMessageVisible: false);
        }

        void SetEmptyState(bool bIsRowVisible, bool bIsMessageVisible)
        {
            mEmptyStateRow.SetVisible(bIsRowVisible);
            mEmptyStateMessage.SetVisible(bIsMessageVisible);
        }

        void BuildComponents()
        {
            mScrollView = new ScrollView(ScrollViewMode.Vertical);
            mScrollView.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            mScrollView.verticalScrollerVisibility = ScrollerVisibility.Auto;
            mScrollView.style.maxHeight = MAX_HEIGHT;
            mScrollView.style.flexShrink = 0;
            mScrollView.style.marginLeft = HORIZONTAL_MARGIN;
            mScrollView.style.marginRight = HORIZONTAL_MARGIN;
            mScrollView.contentContainer.style.flexDirection = FlexDirection.Row;
            mScrollView.contentContainer.style.flexWrap = Wrap.Wrap;

            Add(mScrollView);
        }

        RepositorySpec mRepSpec;
        long mObjId = -1;
        bool mbIsApplyingAttribute;
        bool mbIsEnabled = true;
        ScrollView mScrollView;

        readonly List<AttributePanel> mAttributePanels = new List<AttributePanel>();

        readonly Button mAddButton;
        readonly VisualElement mEmptyStateRow;
        readonly UnityEngine.UIElements.Label mEmptyStateMessage;
        readonly IProgressControls mProgressControls;
        readonly IWorkspaceWindow mWorkspaceWindow;
        readonly EditorWindow mWindow;

        internal const float MAX_HEIGHT = 90;
        internal const float HORIZONTAL_MARGIN = 2;
    }
}
