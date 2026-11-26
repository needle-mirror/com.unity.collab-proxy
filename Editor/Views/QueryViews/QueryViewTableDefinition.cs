using System;
using System.Collections.Generic;

using UnityEngine.UIElements;

using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow.MergeRequest;
using PlasticGui.WorkspaceWindow.QueryViews;
using PlasticGui.WorkspaceWindow.QueryViews.Branches;
using PlasticGui.WorkspaceWindow.QueryViews.Changesets;
using PlasticGui.WorkspaceWindow.QueryViews.Labels;
using PlasticGui.WorkspaceWindow.QueryViews.Shelves;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.Avatar;
using Unity.PlasticSCM.Editor.UI.UIElements.DataGrid;
using Unity.PlasticSCM.Editor.UI.UIElements.Table;
using Unity.PlasticSCM.Editor.Views.MergeRequests;

using PlasticTableCell = Unity.PlasticSCM.Editor.UI.UIElements.DataGrid.PlasticTableCell;
using Time = Codice.Client.Common.Time;

namespace Unity.PlasticSCM.Editor.Views.QueryViews
{
    internal static class QueryViewTableDefinition
    {
        internal const string NAME_COLUMN_NAME = "name";
        internal const string COMMENT_COLUMN_NAME = "comment";
        internal const string CREATION_DATE_COLUMN_NAME = "creationdate";
        internal const string CREATED_BY_COLUMN_NAME = "createdby";
        internal const string CHANGESET_COLUMN_NAME = "changeset";
        internal const string BRANCH_COLUMN_NAME = "branch";
        internal const string MERGE_REQUEST_STATUS_COLUMN_NAME = "mergerequeststatus";
        internal const string GUID_COLUMN_NAME = "guid";

        internal static PlasticTableColumn[] BuildColumns(ViewType viewType)
        {
            switch (viewType)
            {
                case ViewType.BranchesView:
                    return Branches.BuildColumns(bShowMergeRequestStatusColumn: false);
                case ViewType.ChangesetsView:
                    return Changesets.BuildColumns();
                case ViewType.LabelsView:
                    return Labels.BuildColumns();
                case ViewType.ShelvesView:
                    return Shelves.BuildColumns();
                default:
                    return null;
            }
        }

        internal static IList<string> BuildLegacyColumnNamesByIndex(ViewType viewType)
        {
            switch (viewType)
            {
                case ViewType.BranchesView:
                    return Branches.BuildLegacyColumnNamesByIndex();
                case ViewType.ChangesetsView:
                    return Changesets.BuildLegacyColumnNamesByIndex();
                case ViewType.LabelsView:
                    return Labels.BuildLegacyColumnNamesByIndex();
                case ViewType.ShelvesView:
                    return Shelves.BuildLegacyColumnNamesByIndex();
                default:
                    return null;
            }
        }

        internal static Func<string, object, PlasticTableCell> BuildCellRenderFunction(
            ViewType viewType,
            IGetRepositorySpec getRepositorySpec,
            Action avatarLoadedAction,
            Func<object> getObjectInfoToHighlightFunc = null)
        {
            switch (viewType)
            {
                case ViewType.ChangesetsView:
                    return Changesets.BuildCellRenderFunction(
                        getRepositorySpec,
                        avatarLoadedAction,
                        getObjectInfoToHighlightFunc);
                case ViewType.LabelsView:
                    return Labels.BuildCellRenderFunction(getRepositorySpec, avatarLoadedAction);
                case ViewType.ShelvesView:
                    return Shelves.BuildCellRenderFunction(getRepositorySpec, avatarLoadedAction);
                default:
                    return null;
            }
        }

        internal static Dictionary<string, IComparer<object>> BuildColumnComparers(
            ViewType viewType,
            IGetRepositorySpec getRepositorySpec)
        {
            switch (viewType)
            {
                case ViewType.BranchesView:
                    return BuildComparersByColumnName(
                        Branches.BuildColumns(bShowMergeRequestStatusColumn: false),
                        BranchesColumnComparers.Build(getRepositorySpec));
                case ViewType.ChangesetsView:
                    return BuildComparersByColumnName(
                        Changesets.BuildColumns(),
                        ChangesetsColumnComparers.Build(getRepositorySpec));
                case ViewType.LabelsView:
                    return BuildComparersByColumnName(
                        Labels.BuildColumns(),
                        LabelsColumnComparers.Build(getRepositorySpec));
                case ViewType.ShelvesView:
                    return BuildComparersByColumnName(
                        Shelves.BuildColumns(),
                        ShelvesColumnComparers.Build(getRepositorySpec));
                default:
                    return null;
            }
        }

        internal static Func<string, IList<object>, IList<object>> BuildFilterFunction(
            ViewType viewType,
            IGetRepositorySpec getRepositorySpec)
        {
            return new TableFilter<object>(
                PlasticTableColumn.GetColumnNames(BuildColumns(viewType)),
                (columnTitle, row) => GetColumnText(columnTitle, row, getRepositorySpec))
                .Filter;
        }

        internal static string GetRowKey(object row)
        {
            return RepObjectInfoView.GetRepObjectInfo(row).GUID.ToString();
        }

        internal static RepositorySpec GetRepositorySpec(
            object row,
            IGetRepositorySpec getRepositorySpec)
        {
            ViewQueryResult.ExtendedRepObjectInfo extendedRepObjectInfo =
                row as ViewQueryResult.ExtendedRepObjectInfo;

            if (extendedRepObjectInfo != null)
                return extendedRepObjectInfo.RepSpec;

            return getRepositorySpec.Get();
        }

        static Dictionary<string, IComparer<object>> BuildComparersByColumnName(
            PlasticTableColumn[] columns,
            Dictionary<string, IComparer<object>> comparersByColumnTitle)
        {
            Dictionary<string, IComparer<object>> result =
                new Dictionary<string, IComparer<object>>();

            foreach (PlasticTableColumn column in columns)
                result.Add(column.NameKey, comparersByColumnTitle[column.Name]);

            return result;
        }

        static PlasticTableColumn BuildColumn(
            string columnName,
            float width,
            float minWidth,
            params PlasticTableColumn.Render[] renderTypes)
        {
            return new PlasticTableColumn(
                GetLocalizedColumnName(columnName),
                columnName,
                (int)width,
                renderTypes)
            {
                MinWidth = (int)minWidth
            };
        }

        static PlasticTableColumn BuildHiddenColumn(
            string columnName,
            string headerText,
            float width,
            float minWidth)
        {
            return new PlasticTableColumn(
                GetLocalizedColumnName(columnName),
                columnName,
                (int)width,
                PlasticTableColumn.Alignment.Left,
                headerText,
                PlasticTableColumn.Render.Text)
            {
                MinWidth = (int)minWidth,
                IsVisible = false
            };
        }

        static string GetColumnText(
            string localizedColumnName,
            object row,
            IGetRepositorySpec getRepositorySpec)
        {
            return RepObjectInfoView.GetColumnText(
                GetRepositorySpec(row, getRepositorySpec),
                RepObjectInfoView.GetRepObjectInfo(row),
                localizedColumnName);
        }

        static string GetLocalizedColumnName(string columnName)
        {
            switch (columnName)
            {
                case NAME_COLUMN_NAME:
                    return PlasticLocalization.Name.NameColumn.GetString();
                case COMMENT_COLUMN_NAME:
                    return PlasticLocalization.Name.CommentColumn.GetString();
                case CREATION_DATE_COLUMN_NAME:
                    return PlasticLocalization.Name.CreationDateColumn.GetString();
                case CREATED_BY_COLUMN_NAME:
                    return PlasticLocalization.Name.CreatedByColumn.GetString();
                case CHANGESET_COLUMN_NAME:
                    return PlasticLocalization.Name.ChangesetColumn.GetString();
                case BRANCH_COLUMN_NAME:
                    return PlasticLocalization.Name.BranchColumn.GetString();
                case MERGE_REQUEST_STATUS_COLUMN_NAME:
                    return PlasticLocalization.Name.MergeRequestStatusColumn.GetString();
                case GUID_COLUMN_NAME:
                    return PlasticLocalization.Name.GuidColumn.GetString();
                default:
                    return null;
            }
        }

        internal static class Branches
        {
            internal static PlasticTableColumn[] BuildColumns(bool bShowMergeRequestStatusColumn)
            {
                List<PlasticTableColumn> result = new List<PlasticTableColumn>()
                {
                    BuildColumn(
                        NAME_COLUMN_NAME,
                        UnityConstants.BranchesColumns.BRANCHES_NAME_WIDTH,
                        UnityConstants.BranchesColumns.BRANCHES_NAME_MIN_WIDTH,
                        PlasticTableColumn.Render.IconAndText)
                };

                if (bShowMergeRequestStatusColumn)
                {
                    result.Add(BuildColumn(
                        MERGE_REQUEST_STATUS_COLUMN_NAME,
                        UnityConstants.BranchesColumns.MERGE_REQUEST_STATUS_WIDTH,
                        UnityConstants.BranchesColumns.MERGE_REQUEST_STATUS_MIN_WIDTH,
                        PlasticTableColumn.Render.Badge,
                        PlasticTableColumn.Render.Icon,
                        PlasticTableColumn.Render.Text));
                }

                result.Add(BuildColumn(
                        COMMENT_COLUMN_NAME,
                        UnityConstants.BranchesColumns.COMMENT_WIDTH,
                        UnityConstants.BranchesColumns.COMMENT_MIN_WIDTH,
                    PlasticTableColumn.Render.Text));
                result.Add(BuildColumn(
                        CREATED_BY_COLUMN_NAME,
                        UnityConstants.BranchesColumns.CREATEDBY_WIDTH,
                        UnityConstants.BranchesColumns.CREATEDBY_MIN_WIDTH,
                    PlasticTableColumn.Render.IconAndText));
                result.Add(BuildColumn(
                        CREATION_DATE_COLUMN_NAME,
                        UnityConstants.BranchesColumns.CREATION_DATE_WIDTH,
                        UnityConstants.BranchesColumns.CREATION_DATE_MIN_WIDTH,
                    PlasticTableColumn.Render.Text));

                return result.ToArray();
            }

            internal static IList<string> BuildLegacyColumnNamesByIndex()
            {
                return new string[]
                {
                    NAME_COLUMN_NAME,
                    COMMENT_COLUMN_NAME,
                    CREATED_BY_COLUMN_NAME,
                    CREATION_DATE_COLUMN_NAME
                };
            }

            internal static Func<string, object, PlasticTableCell> BuildCellRenderFunction(
                IGetRepositorySpec getRepositorySpec,
                Action avatarLoadedAction,
                Func<object> getObjectInfoToHighlightFunc,
                Func<bool> isShowingHiddenBranchesFunc,
                AsyncMergeRequestLoader mergeRequestLoader,
                Func<float> getMergeRequestBadgeWidthFunc)
            {
                return (string columnName, object row) =>
                {
                    RepObjectInfo repObjectInfo = RepObjectInfoView.GetRepObjectInfo(row);

                    if (columnName == MERGE_REQUEST_STATUS_COLUMN_NAME)
                    {
                        return BuildMergeRequestStatusCell(
                            BranchMergeRequestCellData.RequestAndResolve(
                                mergeRequestLoader,
                                GetRepositorySpec(row, getRepositorySpec),
                                repObjectInfo.Id),
                            getMergeRequestBadgeWidthFunc());
                    }

                    string columnText = GetColumnText(
                        GetLocalizedColumnName(columnName), row, getRepositorySpec);

                    PlasticTableCell.StyleType style = RepObjectInfoView.IsHighlighted(
                        getObjectInfoToHighlightFunc(), repObjectInfo) ?
                            PlasticTableCell.StyleType.Bold :
                            PlasticTableCell.StyleType.Normal;

                    switch (columnName)
                    {
                        case NAME_COLUMN_NAME:
                            return new PlasticTableCell()
                            {
                                MainText = columnText,
                                MainStyle = style,
                                Icon = isShowingHiddenBranchesFunc() ?
                                    Images.GetHideIcon() :
                                    Images.GetBranchIcon(),
                                Trimming = PlasticTableCell.TextTrimming.Path
                            };
                        case CREATED_BY_COLUMN_NAME:
                            return new PlasticTableCell()
                            {
                                MainText = columnText,
                                MainStyle = style,
                                Icon = GetAvatar.ForEmail(columnText, avatarLoadedAction)
                            };
                        case CREATION_DATE_COLUMN_NAME:
                            return new PlasticTableCell()
                            {
                                MainText = Time.GetLongTimeAgoString(
                                    repObjectInfo.LocalTimeStamp),
                                MainStyle = style,
                                Tooltip = columnText
                            };
                        default:
                            return new PlasticTableCell()
                            {
                                MainText = columnText,
                                MainStyle = style
                            };
                    }
                };
            }

            internal static object GetBadgeCellRow(
                PlasticTable<object> table,
                VisualElement badgeCell)
            {
                return table.GetRow(PlasticTableCellBuilder.GetBadgeCellIndex(badgeCell));
        }

            static PlasticTableCell BuildMergeRequestStatusCell(
                BranchMergeRequestCellData mergeRequestCellData,
                float badgeWidth)
            {
                MergeRequestStatus status = mergeRequestCellData.Status;

                return new PlasticTableCell()
                {
                    BadgeIcon = MergeRequestStatusVisuals.GetStatusIcon(status),
                    BadgeText = MergeRequestStatusText.Get(status),
                    BadgeColor = MergeRequestStatusVisuals.GetColor(status),
                    BadgeWidth = badgeWidth,
                    Icon = MergeRequestStatusVisuals.GetHealthIcon(mergeRequestCellData.Health),
                    IconSize = HEALTH_ICON_SIZE,
                    MainText = MergeRequestStatusText.GetMoreMergeRequests(
                        mergeRequestCellData.AdditionalMergeRequestsCount),
                    MainStyle = PlasticTableCell.StyleType.Lighter
                };
            }

            const float HEALTH_ICON_SIZE = 14;
        }

        static class Changesets
        {
            internal static PlasticTableColumn[] BuildColumns()
            {
                return new PlasticTableColumn[]
                {
                    BuildColumn(
                        COMMENT_COLUMN_NAME,
                        UnityConstants.ChangesetsColumns.COMMENT_WIDTH,
                        UnityConstants.ChangesetsColumns.COMMENT_MIN_WIDTH,
                        PlasticTableColumn.Render.IconAndText),
                    BuildColumn(
                        CREATION_DATE_COLUMN_NAME,
                        UnityConstants.ChangesetsColumns.CREATION_DATE_WIDTH,
                        UnityConstants.ChangesetsColumns.CREATION_DATE_MIN_WIDTH,
                        PlasticTableColumn.Render.Text),
                    BuildColumn(
                        CREATED_BY_COLUMN_NAME,
                        UnityConstants.ChangesetsColumns.CREATED_BY_WIDTH,
                        UnityConstants.ChangesetsColumns.CREATED_BY_MIN_WIDTH,
                        PlasticTableColumn.Render.Text),
                    BuildColumn(
                        BRANCH_COLUMN_NAME,
                        UnityConstants.ChangesetsColumns.BRANCH_WIDTH,
                        UnityConstants.ChangesetsColumns.BRANCH_MIN_WIDTH,
                        PlasticTableColumn.Render.Text),
                    BuildHiddenColumn(
                        NAME_COLUMN_NAME,
                        PlasticLocalization.Name.IdColumn.GetString(),
                        UnityConstants.ChangesetsColumns.CHANGESET_NUMBER_WIDTH,
                        UnityConstants.ChangesetsColumns.CHANGESET_NUMBER_MIN_WIDTH),
                    BuildHiddenColumn(
                        GUID_COLUMN_NAME,
                        PlasticLocalization.Name.GuidColumn.GetString(),
                        UnityConstants.ChangesetsColumns.GUID_WIDTH,
                        UnityConstants.ChangesetsColumns.GUID_MIN_WIDTH)
                };
            }

            internal static IList<string> BuildLegacyColumnNamesByIndex()
            {
                return new string[]
                {
                    COMMENT_COLUMN_NAME,
                    CREATION_DATE_COLUMN_NAME,
                    CREATED_BY_COLUMN_NAME,
                    BRANCH_COLUMN_NAME,
                    NAME_COLUMN_NAME,
                    GUID_COLUMN_NAME
                };
            }

            internal static Func<string, object, PlasticTableCell> BuildCellRenderFunction(
                IGetRepositorySpec getRepositorySpec,
                Action avatarLoadedAction,
                Func<object> getObjectInfoToHighlightFunc)
            {
                return (string columnName, object row) =>
                {
                    RepObjectInfo repObjectInfo = RepObjectInfoView.GetRepObjectInfo(row);

                    string columnText = GetColumnText(
                        GetLocalizedColumnName(columnName), row, getRepositorySpec);

                    bool bIsHighlighted = RepObjectInfoView.IsHighlighted(
                        getObjectInfoToHighlightFunc(), repObjectInfo);

                    PlasticTableCell.StyleType style = bIsHighlighted ?
                        PlasticTableCell.StyleType.Bold :
                        PlasticTableCell.StyleType.Normal;

                    PlasticTableCell.StyleType secondaryStyle = bIsHighlighted ?
                        PlasticTableCell.StyleType.Bold :
                        PlasticTableCell.StyleType.Lighter;

                    switch (columnName)
                    {
                        case COMMENT_COLUMN_NAME:
                            string userName = GetColumnText(
                                GetLocalizedColumnName(CREATED_BY_COLUMN_NAME),
                                row,
                                getRepositorySpec);

                            return new PlasticTableCell()
                            {
                                MainText = columnText,
                                MainStyle = style,
                                Icon = GetAvatar.ForEmail(userName, avatarLoadedAction),
                                IconTooltip = userName
                            };
                        case CREATION_DATE_COLUMN_NAME:
                            return new PlasticTableCell()
                            {
                                MainText = Time.GetLongTimeAgoString(
                                    repObjectInfo.LocalTimeStamp),
                                MainStyle = style,
                                Tooltip = columnText
                            };
                        case BRANCH_COLUMN_NAME:
                            return new PlasticTableCell()
                            {
                                MainText = columnText,
                                MainStyle = secondaryStyle,
                                Trimming = PlasticTableCell.TextTrimming.Path
                            };
                        case GUID_COLUMN_NAME:
                            return new PlasticTableCell()
                            {
                                MainText = columnText,
                                MainStyle = secondaryStyle
                            };
                        default:
                            return new PlasticTableCell()
                            {
                                MainText = columnText,
                                MainStyle = style
                            };
                    }
                };
            }
        }

        static class Labels
        {
            internal static PlasticTableColumn[] BuildColumns()
            {
                return new PlasticTableColumn[]
                {
                    BuildColumn(
                        NAME_COLUMN_NAME,
                        UnityConstants.LabelsColumns.LABELS_NAME_WIDTH,
                        UnityConstants.LabelsColumns.LABELS_NAME_MIN_WIDTH,
                        PlasticTableColumn.Render.IconAndText),
                    BuildColumn(
                        COMMENT_COLUMN_NAME,
                        UnityConstants.LabelsColumns.COMMENT_WIDTH,
                        UnityConstants.LabelsColumns.COMMENT_MIN_WIDTH,
                        PlasticTableColumn.Render.Text),
                    BuildColumn(
                        CREATION_DATE_COLUMN_NAME,
                        UnityConstants.LabelsColumns.CREATION_DATE_WIDTH,
                        UnityConstants.LabelsColumns.CREATION_DATE_MIN_WIDTH,
                        PlasticTableColumn.Render.Text),
                    BuildColumn(
                        CREATED_BY_COLUMN_NAME,
                        UnityConstants.LabelsColumns.CREATEDBY_WIDTH,
                        UnityConstants.LabelsColumns.CREATEDBY_MIN_WIDTH,
                        PlasticTableColumn.Render.IconAndText),
                    BuildColumn(
                        CHANGESET_COLUMN_NAME,
                        UnityConstants.LabelsColumns.CHANGESET_NUMBER_WIDTH,
                        UnityConstants.LabelsColumns.CHANGESET_NUMBER_MIN_WIDTH,
                        PlasticTableColumn.Render.Text),
                    BuildColumn(
                        BRANCH_COLUMN_NAME,
                        UnityConstants.LabelsColumns.BRANCH_WIDTH,
                        UnityConstants.LabelsColumns.BRANCH_MIN_WIDTH,
                        PlasticTableColumn.Render.Text)
                };
            }

            internal static IList<string> BuildLegacyColumnNamesByIndex()
            {
                return new string[]
                {
                    NAME_COLUMN_NAME,
                    COMMENT_COLUMN_NAME,
                    CREATION_DATE_COLUMN_NAME,
                    CREATED_BY_COLUMN_NAME,
                    CHANGESET_COLUMN_NAME,
                    BRANCH_COLUMN_NAME
                };
            }

            internal static Func<string, object, PlasticTableCell> BuildCellRenderFunction(
                IGetRepositorySpec getRepositorySpec,
                Action avatarLoadedAction)
            {
                return (string columnName, object row) =>
                {
                    RepObjectInfo repObjectInfo = RepObjectInfoView.GetRepObjectInfo(row);

                    string columnText = GetColumnText(
                        GetLocalizedColumnName(columnName), row, getRepositorySpec);

                    switch (columnName)
                    {
                        case NAME_COLUMN_NAME:
                            return new PlasticTableCell()
                            {
                                MainText = columnText,
                                Icon = Images.GetLabelIcon()
                            };
                        case CREATED_BY_COLUMN_NAME:
                            return new PlasticTableCell()
                            {
                                MainText = columnText,
                                Icon = GetAvatar.ForEmail(columnText, avatarLoadedAction)
                            };
                        case CREATION_DATE_COLUMN_NAME:
                            return new PlasticTableCell()
                            {
                                MainText = Time.GetLongTimeAgoString(
                                    repObjectInfo.LocalTimeStamp),
                                Tooltip = columnText
                            };
                        case BRANCH_COLUMN_NAME:
                            return new PlasticTableCell()
                            {
                                MainText = columnText,
                                MainStyle = PlasticTableCell.StyleType.Lighter,
                                Trimming = PlasticTableCell.TextTrimming.Path
                            };
                        default:
                            return new PlasticTableCell()
                            {
                                MainText = columnText
                            };
                    }
                };
            }
        }

        static class Shelves
        {
            internal static PlasticTableColumn[] BuildColumns()
            {
                return new PlasticTableColumn[]
                {
                    BuildColumn(
                        COMMENT_COLUMN_NAME,
                        UnityConstants.ShelvesColumns.COMMENT_WIDTH,
                        UnityConstants.ShelvesColumns.COMMENT_MIN_WIDTH,
                        PlasticTableColumn.Render.IconAndText),
                    BuildColumn(
                        CREATION_DATE_COLUMN_NAME,
                        UnityConstants.ShelvesColumns.CREATION_DATE_WIDTH,
                        UnityConstants.ShelvesColumns.CREATION_DATE_MIN_WIDTH,
                        PlasticTableColumn.Render.Text),
                    BuildColumn(
                        CREATED_BY_COLUMN_NAME,
                        UnityConstants.ShelvesColumns.CREATEDBY_WIDTH,
                        UnityConstants.ShelvesColumns.CREATEDBY_MIN_WIDTH,
                        PlasticTableColumn.Render.Text),
                    BuildHiddenColumn(
                        NAME_COLUMN_NAME,
                        PlasticLocalization.Name.IdColumn.GetString(),
                        UnityConstants.ShelvesColumns.SHELVES_NAME_WIDTH,
                        UnityConstants.ShelvesColumns.SHELVES_NAME_MIN_WIDTH)
                };
            }

            internal static IList<string> BuildLegacyColumnNamesByIndex()
            {
                return new string[]
                {
                    COMMENT_COLUMN_NAME,
                    CREATION_DATE_COLUMN_NAME,
                    CREATED_BY_COLUMN_NAME,
                    NAME_COLUMN_NAME
                };
            }

            internal static Func<string, object, PlasticTableCell> BuildCellRenderFunction(
                IGetRepositorySpec getRepositorySpec,
                Action avatarLoadedAction)
            {
                return (string columnName, object row) =>
                {
                    string columnText = GetColumnText(
                        GetLocalizedColumnName(columnName), row, getRepositorySpec);

                    switch (columnName)
                    {
                        case COMMENT_COLUMN_NAME:
                            string userName = GetColumnText(
                                GetLocalizedColumnName(CREATED_BY_COLUMN_NAME),
                                row,
                                getRepositorySpec);

                            return new PlasticTableCell()
                            {
                                MainText = columnText,
                                Icon = GetAvatar.ForEmail(userName, avatarLoadedAction),
                                Tooltip = userName
                            };
                        case CREATION_DATE_COLUMN_NAME:
                            return new PlasticTableCell()
                            {
                                MainText = Time.GetLongTimeAgoString(
                                    RepObjectInfoView.GetRepObjectInfo(row).LocalTimeStamp),
                                Tooltip = columnText
                            };
                        default:
                            return new PlasticTableCell()
                            {
                                MainText = columnText
                            };
                    }
                };
            }
        }
    }
}
