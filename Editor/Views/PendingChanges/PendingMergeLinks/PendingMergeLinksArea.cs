using System.Collections.Generic;

using UnityEngine.UIElements;

using Codice.Client.Common;
using Codice.CM.Common;
using Codice.CM.Common.Merge;
using Codice.CM.Common.Mount;
using PlasticGui;
using PlasticGui.WorkspaceWindow.PendingChanges;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements.Table;

namespace Unity.PlasticSCM.Editor.Views.PendingChanges.PendingMergeLinks
{
    internal class PendingMergeLinksArea : VisualElement
    {
        internal PlasticTable<string> Table { get { return mTable; } }

        internal PendingMergeLinksArea()
        {
            mTable = new PlasticTable<string>(
                PendingMergeLinksTableDefinition.BuildColumns(),
                PendingMergeLinksTableDefinition.BuildCellRenderFunction(),
                mergeLinkText => mergeLinkText,
                PendingMergeLinksTableDefinition.BuildColumnComparers(),
                filterFunc: null,
                selectionType: SelectionType.Single,
                defaultSortColumnName: PendingMergeLinksTableDefinition.DESCRIPTION_COLUMN_NAME,
                bDefaultAscendingSort: true,
                serializationName: UnityConstants.PENDING_MERGE_LINKS_TABLE_NAME,
                legacySettingsName: null);
            mTable.style.flexGrow = 0;
            mTable.ListView.style.flexGrow = 0;

            mScrollView = mTable.ListView.Q<ScrollView>();
            mScrollView.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            mHeader = mTable.ListView.Q(
                className: MultiColumnController.headerContainerUssClassName);

            RegisterAreaEvents();

            style.flexShrink = 0;
            Add(mTable);
        }

        internal void OnEnable()
        {
            mTable.OnEnable();

            RegisterAreaEvents();
        }

        internal void OnDisable()
        {
            mTable.OnDisable();

            UnRegisterAreaEvents();
        }

        internal void Update(IDictionary<MountPoint, IList<PendingMergeLink>> pendingMergeLinks)
        {
            List<string> mergeLinkTexts = BuildMergeLinkTexts(pendingMergeLinks);

            ((IPlasticTable<string>)mTable).FillEntriesAndSelectRows(
                mergeLinkTexts, null, null);

            mRowsCount = mergeLinkTexts.Count;

            FitHeightToRows();
        }

        void RegisterAreaEvents()
        {
            mHeader.RegisterCallback<GeometryChangedEvent>(OnHeaderGeometryChanged);
        }

        void UnRegisterAreaEvents()
        {
            mHeader.UnregisterCallback<GeometryChangedEvent>(OnHeaderGeometryChanged);
        }

        void OnHeaderGeometryChanged(GeometryChangedEvent evt)
        {
            if (evt.oldRect.height == evt.newRect.height)
                return;

            FitHeightToRows();
        }

        void FitHeightToRows()
        {
            float headerHeight = float.IsNaN(mHeader.layout.height) ?
                0 : mHeader.layout.height;

            mScrollView.style.height =
                headerHeight + mTable.ListView.fixedItemHeight * mRowsCount;
        }

        static List<string> BuildMergeLinkTexts(
            IDictionary<MountPoint, IList<PendingMergeLink>> pendingMergeLinks)
        {
            List<string> result = new List<string>();

            if (pendingMergeLinks == null)
                return result;

            foreach (KeyValuePair<MountPoint, IList<PendingMergeLink>> mountLinks
                in pendingMergeLinks)
            {
                RepositoryInfo repInfo = RepositorySpecResolverProvider.Get().
                    GetRepInfo(mountLinks.Key.RepSpec);

                foreach (PendingMergeLink link in mountLinks.Value)
                {
                    result.Add(new MountPendingMergeLink(repInfo.GetRepSpec(), link).
                        GetPendingMergeLinkText());
                }
            }

            return result;
        }

        int mRowsCount;

        readonly PlasticTable<string> mTable;
        readonly ScrollView mScrollView;
        readonly VisualElement mHeader;
    }
}
