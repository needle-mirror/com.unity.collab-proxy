using Codice.CM.Common;
using Unity.PlasticSCM.Editor.Diff;
using Unity.PlasticSCM.Editor.Headless;
using Unity.PlasticSCM.Editor.Inspector.Properties.Branch;
using Unity.PlasticSCM.Editor.Inspector.Properties.Changeset;
using Unity.PlasticSCM.Editor.Inspector.Properties.Label;
using Unity.PlasticSCM.Editor.Inspector.Properties.MergeRequest;
using Unity.PlasticSCM.Editor.Tool;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

using EditorWindowInternal = Unity.PlasticSCM.Editor.UnityInternals.UnityEditor.EditorWindow;

namespace Unity.PlasticSCM.Editor.Inspector.Properties
{
    [CustomEditor(typeof(SelectedRepObjectInfoData))]
    internal class PropertiesViewer : UnityEditor.Editor
    {
        internal BranchPropertiesPanel BranchPropertiesPanel => mBranchPropertiesPanel;
        internal ChangesetPropertiesPanel ChangesetPropertiesPanel => mChangesetPropertiesPanel;
        internal LabelPropertiesPanel LabelPropertiesPanel => mLabelPropertiesPanel;
        internal MergeRequestPropertiesPanel MergeRequestPropertiesPanel =>
            mMergeRequestPropertiesPanel;
        internal IMGUIContainer MergeRequestPropertiesContainer =>
            mMergeRequestPropertiesContainer;

        public override bool UseDefaultMargins()
        {
            return false;
        }

        public override VisualElement CreateInspectorGUI()
        {
            if (target == null)
                return null;

            if (mSelectedRepObjectInfoData == target)
                return mRootContainer;

            mRootContainer = new VisualElement();

            mRootContainer.RegisterCallback<AttachToPanelEvent>(OnAttatchToPanel);
            mRootContainer.RegisterCallback<DetachFromPanelEvent>(OnDetachFromPanel);

            SetSelectedObject(target as SelectedRepObjectInfoData);

            return mRootContainer;
        }

        internal void DisposeForTesting()
        {
            EditorApplication.update -= OnEditorUpdate;

            if (mBranchPropertiesPanel != null)
                mBranchPropertiesPanel.ResetForTesting();

            if (mChangesetPropertiesPanel != null)
                mChangesetPropertiesPanel.ResetForTesting();

            if (mLabelPropertiesPanel != null)
                mLabelPropertiesPanel.ResetForTesting();

            if (mMergeRequestPropertiesPanel != null)
                mMergeRequestPropertiesPanel.ResetForTesting();

            DestroyImmediate(this);
        }

        void OnAttatchToPanel(AttachToPanelEvent evt)
        {
            ScrollView parentScrollView = mRootContainer.GetFirstAncestorOfType<ScrollView>();

            if (parentScrollView == null)
                return;

            UpdateRootContainerHeight(parentScrollView.contentRect.height);
            parentScrollView.RegisterCallback<GeometryChangedEvent>(OnScrollGeometryChanged);
        }

        void OnDetachFromPanel(DetachFromPanelEvent evt)
        {
            EditorApplication.delayCall += ClearDiffWindowIfNoLivePropertiesViewer;
        }

        void OnScrollGeometryChanged(GeometryChangedEvent evt)
        {
            UpdateRootContainerHeight(evt.newRect.height);
        }

        void UpdateRootContainerHeight(float parentScrollViewHeight)
        {
            // 7px is the magic number that makes our view to fit
            // the Inspector's scrollviewer viewport size
            // we need it to avoid the vertical scrollbar to appear
            mRootContainer.style.height = parentScrollViewHeight - 7;
        }

        void OnEnable()
        {
            if (mBranchPropertiesPanel != null)
                mBranchPropertiesPanel.OnEnable();

            if (mChangesetPropertiesPanel != null)
                mChangesetPropertiesPanel.OnEnable();

            if (mLabelPropertiesPanel != null)
                mLabelPropertiesPanel.OnEnable();

            EditorApplication.update += OnEditorUpdate;
        }

        void OnDestroy()
        {
            if (mRootContainer == null)
                return;

            mRootContainer.UnregisterCallback<AttachToPanelEvent>(OnAttatchToPanel);

            ScrollView parentScrollView = mRootContainer.GetFirstAncestorOfType<ScrollView>();
            parentScrollView?.UnregisterCallback<GeometryChangedEvent>(OnScrollGeometryChanged);

            if (target != null && !IsTargetUsedByOtherPropertiesViewer())
                DestroyImmediate(target);

            if (mBranchPropertiesPanel != null)
                mBranchPropertiesPanel.ClearInfo();

            if (mLabelPropertiesPanel != null)
                mLabelPropertiesPanel.ClearInfo();

            if (mChangesetPropertiesPanel != null)
                mChangesetPropertiesPanel.ClearInfo();

            if (mMergeRequestPropertiesPanel != null)
                mMergeRequestPropertiesPanel.ClearInfo();

            ClearDiffWindow();
        }

        void OnDisable()
        {
            if (mBranchPropertiesPanel != null)
                mBranchPropertiesPanel.OnDisable();

            if (mChangesetPropertiesPanel != null)
                mChangesetPropertiesPanel.OnDisable();

            if (mLabelPropertiesPanel != null)
                mLabelPropertiesPanel.OnDisable();

            EditorApplication.update -= OnEditorUpdate;
        }

        void SetSelectedObject(SelectedRepObjectInfoData selectedRepObjectInfoData)
        {
            ClearDiffWindowCache();

            mSelectedRepObjectInfoData = selectedRepObjectInfoData;

            object objectInfo = selectedRepObjectInfoData?.ObjectInfo;
            mLastObjectInfo = objectInfo;
            if (objectInfo == null)
                return;

            if (objectInfo is BranchInfo)
            {
                BranchPropertiesPanel branchPropertiesPanel = GetOrCreateBranchPropertiesPanel();
                branchPropertiesPanel.SetSelectedObject(selectedRepObjectInfoData);
                mRootContainer.ReplaceView(branchPropertiesPanel);

                if (mLabelPropertiesPanel != null)
                    mLabelPropertiesPanel.ClearInfo();

                if (mChangesetPropertiesPanel != null)
                    mChangesetPropertiesPanel.ClearInfo();

                if (mMergeRequestPropertiesPanel != null)
                    mMergeRequestPropertiesPanel.ClearInfo();
            }
            else if (objectInfo is MarkerInfo)
            {
                LabelPropertiesPanel labelPropertiesPanel = GetOrCreateLabelPropertiesPanel();
                labelPropertiesPanel.SetSelectedObject(selectedRepObjectInfoData);
                mRootContainer.ReplaceView(labelPropertiesPanel);

                if (mBranchPropertiesPanel != null)
                    mBranchPropertiesPanel.ClearInfo();

                if (mChangesetPropertiesPanel != null)
                    mChangesetPropertiesPanel.ClearInfo();

                if (mMergeRequestPropertiesPanel != null)
                    mMergeRequestPropertiesPanel.ClearInfo();
            }
            else if (objectInfo is ChangesetInfo)
            {
                ChangesetPropertiesPanel changesetPropertiesPanel =
                    GetOrCreateChangesetPropertiesPanel();
                changesetPropertiesPanel.SetSelectedObject(selectedRepObjectInfoData);
                mRootContainer.ReplaceView(changesetPropertiesPanel);

                if (mBranchPropertiesPanel != null)
                    mBranchPropertiesPanel.ClearInfo();

                if (mLabelPropertiesPanel != null)
                    mLabelPropertiesPanel.ClearInfo();

                if (mMergeRequestPropertiesPanel != null)
                    mMergeRequestPropertiesPanel.ClearInfo();
            }
            else if (objectInfo is ReviewInfo)
            {
                GetOrCreateMergeRequestPropertiesPanel().SetSelectedObject(
                    selectedRepObjectInfoData);
                mRootContainer.ReplaceView(mMergeRequestPropertiesContainer);

                if (mBranchPropertiesPanel != null)
                    mBranchPropertiesPanel.ClearInfo();

                if (mLabelPropertiesPanel != null)
                    mLabelPropertiesPanel.ClearInfo();

                if (mChangesetPropertiesPanel != null)
                    mChangesetPropertiesPanel.ClearInfo();
            }
        }

        void DoMergeRequestPropertiesGUI()
        {
            mMergeRequestPropertiesPanel.OnHeaderGUI();
            mMergeRequestPropertiesPanel.OnInspectorGUI();
        }

        void OnEditorUpdate()
        {
            if (mLastObjectInfo == null)
                return;

            if (mLastObjectInfo is BranchInfo)
                GetOrCreateBranchPropertiesPanel().Update();
            else if (mLastObjectInfo is MarkerInfo)
                GetOrCreateLabelPropertiesPanel().Update();
            else if (mLastObjectInfo is ChangesetInfo)
                GetOrCreateChangesetPropertiesPanel().Update();
            else if (mLastObjectInfo is ReviewInfo)
                GetOrCreateMergeRequestPropertiesPanel().Update();
        }

        BranchPropertiesPanel GetOrCreateBranchPropertiesPanel()
        {
            if (mBranchPropertiesPanel == null)
            {
                EditorWindow inspectorWindow = EditorWindowInternal.GetInspectorWindow();

                mBranchPropertiesPanel = new BranchPropertiesPanel(
                    Repaint,
                    GetWorkspaceInfo(),
                    new HeadlessWorkspaceWindow(() => { }, info => { }),
                    new HeadlessViewSwitcher(),
                    new HeadlessHistoryViewLauncher(UVCSPlugin.Instance),
                    new HeadlessRefreshView(),
                    UVCSPlugin.Instance.AssetStatusCache,
                    mShowDownloadPlasticExeWindow,
                    mProcessExecutor,
                    UVCSPlugin.Instance.PendingChangesUpdater,
                    UVCSPlugin.Instance.DeveloperIncomingChangesUpdater,
                    UVCSPlugin.Instance.GluonIncomingChangesUpdater,
                    UVCSPlugin.Instance.MergeRequestLoader,
                    inspectorWindow,
                    PlasticGui.Plastic.API.IsGluonWorkspace(mWkInfo));
            }

            return mBranchPropertiesPanel;
        }

        LabelPropertiesPanel GetOrCreateLabelPropertiesPanel()
        {
            if (mLabelPropertiesPanel == null)
            {
                EditorWindow inspectorWindow = EditorWindowInternal.GetInspectorWindow();

                mLabelPropertiesPanel = new LabelPropertiesPanel(
                    Repaint,
                    GetWorkspaceInfo(),
                    new HeadlessWorkspaceWindow(() => { }, info => { }),
                    inspectorWindow);
            }

            return mLabelPropertiesPanel;
        }

        ChangesetPropertiesPanel GetOrCreateChangesetPropertiesPanel()
        {
            if (mChangesetPropertiesPanel == null)
            {
                EditorWindow inspectorWindow = EditorWindowInternal.GetInspectorWindow();

                mChangesetPropertiesPanel = new ChangesetPropertiesPanel(
                    Repaint,
                    GetWorkspaceInfo(),
                    new HeadlessWorkspaceWindow(() => { }, info => { }),
                    new HeadlessViewSwitcher(),
                    new HeadlessHistoryViewLauncher(UVCSPlugin.Instance),
                    new HeadlessRefreshView(),
                    UVCSPlugin.Instance.AssetStatusCache,
                    mShowDownloadPlasticExeWindow,
                    mProcessExecutor,
                    UVCSPlugin.Instance.PendingChangesUpdater,
                    UVCSPlugin.Instance.DeveloperIncomingChangesUpdater,
                    UVCSPlugin.Instance.GluonIncomingChangesUpdater,
                    inspectorWindow,
                    PlasticGui.Plastic.API.IsGluonWorkspace(mWkInfo));
            }

            return mChangesetPropertiesPanel;
        }

        MergeRequestPropertiesPanel GetOrCreateMergeRequestPropertiesPanel()
        {
            if (mMergeRequestPropertiesPanel == null)
            {
                EditorWindow inspectorWindow = EditorWindowInternal.GetInspectorWindow();

                mMergeRequestPropertiesPanel = new MergeRequestPropertiesPanel(
                    Repaint,
                    new HeadlessWorkspaceWindow(() => { }, info => { }),
                    inspectorWindow);

                mMergeRequestPropertiesContainer = new IMGUIContainer(
                    DoMergeRequestPropertiesGUI);
                mMergeRequestPropertiesContainer.style.flexGrow = 1;
            }

            return mMergeRequestPropertiesPanel;
        }

        WorkspaceInfo GetWorkspaceInfo()
        {
            if (mWkInfo == null)
            {
                mWkInfo = FindWorkspace.InfoForApplicationPath(
                    ApplicationDataPath.Get(), PlasticGui.Plastic.API);
            }

            return mWkInfo;
        }

        bool IsTargetUsedByOtherPropertiesViewer()
        {
            // check if the current target is displayed in other inspector
            PropertiesViewer[] allViewers =
                Resources.FindObjectsOfTypeAll<PropertiesViewer>();

            foreach (PropertiesViewer viewer in allViewers)
            {
                if (viewer == this)
                    continue;

                if (viewer.target == target)
                    return true;
            }

            return false;
        }

        static void ClearDiffWindowCache()
        {
            IUnityDiffWindow diffWindow = GetWindowIfOpened.Diff();
            diffWindow?.ClearDiffViewerCache();
        }

        static void ClearDiffWindow()
        {
            IUnityDiffWindow diffWindow = GetWindowIfOpened.Diff();
            if (diffWindow == null)
                return;

            diffWindow.ClearDiffViewerCache();
            diffWindow.ClearIfShownFrom(DiffSource.DiffPanel);
        }

        static void ClearDiffWindowIfNoLivePropertiesViewer()
        {
            PropertiesViewer[] allViewers =
                Resources.FindObjectsOfTypeAll<PropertiesViewer>();

            foreach (PropertiesViewer viewer in allViewers)
            {
                if (viewer.mRootContainer != null && viewer.mRootContainer.panel != null)
                    return;
            }

            ClearDiffWindow();
        }

        protected override void OnHeaderGUI() { }

        public override void OnInspectorGUI() { }

        VisualElement mRootContainer;
        object mLastObjectInfo;

        WorkspaceInfo mWkInfo;
        SelectedRepObjectInfoData mSelectedRepObjectInfoData;

        BranchPropertiesPanel mBranchPropertiesPanel;
        LabelPropertiesPanel mLabelPropertiesPanel;
        ChangesetPropertiesPanel mChangesetPropertiesPanel;
        MergeRequestPropertiesPanel mMergeRequestPropertiesPanel;
        IMGUIContainer mMergeRequestPropertiesContainer;

        LaunchTool.IShowDownloadPlasticExeWindow mShowDownloadPlasticExeWindow =
            new LaunchTool.ShowDownloadPlasticExeWindow();
        LaunchTool.IProcessExecutor mProcessExecutor =
            new LaunchTool.ProcessExecutor();
    }
}
