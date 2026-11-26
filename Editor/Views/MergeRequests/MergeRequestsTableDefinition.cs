using System;
using System.Collections.Generic;

using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow.QueryViews;
using PlasticGui.WorkspaceWindow.QueryViews.MergeRequests;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.Avatar;

using PlasticTableCell = Unity.PlasticSCM.Editor.UI.UIElements.DataGrid.PlasticTableCell;
using Time = Codice.Client.Common.Time;

namespace Unity.PlasticSCM.Editor.Views.MergeRequests
{
    internal static class MergeRequestsTableDefinition
    {
        internal const string TITLE_COLUMN_NAME = "title";
        internal const string MERGE_REQUEST_STATUS_COLUMN_NAME = "mergerequeststatus";
        internal const string REVIEW_STATUS_COLUMN_NAME = "reviewstatus";
        internal const string LAST_ACTIVITY_COLUMN_NAME = "lastactivity";
        internal const string CREATED_BY_COLUMN_NAME = "createdby";

        internal static PlasticTableColumn[] BuildColumns()
        {
            return new PlasticTableColumn[]
            {
                BuildColumn(
                    TITLE_COLUMN_NAME,
                    UnityConstants.MergeRequestsColumns.TITLE_WIDTH,
                    UnityConstants.MergeRequestsColumns.TITLE_MIN_WIDTH,
                    PlasticTableColumn.Render.IconAndText),
                BuildColumn(
                    MERGE_REQUEST_STATUS_COLUMN_NAME,
                    UnityConstants.MergeRequestsColumns.MERGE_REQUEST_STATUS_WIDTH,
                    UnityConstants.MergeRequestsColumns.MERGE_REQUEST_STATUS_MIN_WIDTH,
                    PlasticTableColumn.Render.Text),
                BuildColumn(
                    REVIEW_STATUS_COLUMN_NAME,
                    UnityConstants.MergeRequestsColumns.REVIEW_STATUS_WIDTH,
                    UnityConstants.MergeRequestsColumns.REVIEW_STATUS_MIN_WIDTH,
                    PlasticTableColumn.Render.IconAndText),
                BuildColumn(
                    LAST_ACTIVITY_COLUMN_NAME,
                    UnityConstants.MergeRequestsColumns.LAST_ACTIVITY_WIDTH,
                    UnityConstants.MergeRequestsColumns.LAST_ACTIVITY_MIN_WIDTH,
                    PlasticTableColumn.Render.Text),
                BuildColumn(
                    CREATED_BY_COLUMN_NAME,
                    UnityConstants.MergeRequestsColumns.CREATED_BY_WIDTH,
                    UnityConstants.MergeRequestsColumns.CREATED_BY_MIN_WIDTH,
                    PlasticTableColumn.Render.IconAndText)
            };
        }

        internal static Func<string, object, PlasticTableCell> BuildCellRenderFunction(
            IGetRepositorySpec getRepositorySpec,
            Action avatarLoadedAction)
        {
            return (string columnName, object row) =>
            {
                ReviewInfo reviewInfo = GetReviewInfo(row);

                string columnText = GetColumnText(
                    GetLocalizedColumnName(columnName), row, getRepositorySpec);

                switch (columnName)
                {
                    case TITLE_COLUMN_NAME:
                        return new PlasticTableCell()
                        {
                            MainText = columnText,
                            Icon = MergeRequestStatusVisuals.GetIcon(reviewInfo)
                        };
                    case REVIEW_STATUS_COLUMN_NAME:
                        return new PlasticTableCell()
                        {
                            MainText = columnText,
                            Icon = CodeReviewStatusVisuals.GetIcon(
                                (CodeReviewStatus)reviewInfo.StatusId),
                            MainStyle = PlasticTableCell.StyleType.Lighter
                        };
                    case LAST_ACTIVITY_COLUMN_NAME:
                        return new PlasticTableCell()
                        {
                            MainText = Time.GetLongTimeAgoString(
                                reviewInfo.LocalModifiedTimeStamp),
                            Tooltip = columnText,
                            MainStyle = PlasticTableCell.StyleType.Lighter
                        };
                    case CREATED_BY_COLUMN_NAME:
                        return new PlasticTableCell()
                        {
                            MainText = columnText,
                            Icon = GetAvatar.ForEmail(columnText, avatarLoadedAction),
                            MainStyle = PlasticTableCell.StyleType.Lighter
                        };
                    default:
                        return new PlasticTableCell()
                        {
                            MainText = columnText,
                            MainStyle = PlasticTableCell.StyleType.Lighter
                        };
                }
            };
        }

        internal static Dictionary<string, IComparer<object>> BuildColumnComparers(
            IGetRepositorySpec getRepositorySpec)
        {
            Dictionary<string, IComparer<object>> comparersByColumnTitle =
                MergeRequestsColumnComparers.Build(getRepositorySpec);

            Dictionary<string, IComparer<object>> result =
                new Dictionary<string, IComparer<object>>();

            foreach (PlasticTableColumn column in BuildColumns())
                result.Add(
                    column.NameKey,
                    comparersByColumnTitle[GetRepObjectInfoColumnName(column.Name)]);

            return result;
        }

        internal static Func<string, IList<object>, IList<object>> BuildFilterFunction(
            IGetRepositorySpec getRepositorySpec)
        {
            return new TableFilter<object>(
                PlasticTableColumn.GetColumnNames(BuildColumns()),
                (columnTitle, row) => GetColumnText(columnTitle, row, getRepositorySpec))
                .Filter;
        }

        internal static string GetRowKey(object row)
        {
            return RepObjectInfoView.GetRepObjectInfo(row).GUID.ToString();
        }

        internal static ReviewInfo GetReviewInfo(object row)
        {
            return (ReviewInfo)RepObjectInfoView.GetRepObjectInfo(row);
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

        static PlasticTableColumn BuildColumn(
            string columnName,
            float width,
            float minWidth,
            PlasticTableColumn.Render render)
        {
            return new PlasticTableColumn(
                GetLocalizedColumnName(columnName),
                columnName,
                (int)width,
                render)
            {
                MinWidth = (int)minWidth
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
                GetRepObjectInfoColumnName(localizedColumnName));
        }

        static string GetRepObjectInfoColumnName(string localizedColumnName)
        {
            if (localizedColumnName == PlasticLocalization.Name.StatusColumn.GetString())
                return PlasticLocalization.Name.MergeRequestStatusColumn.GetString();

            if (localizedColumnName == PlasticLocalization.Name.CodeReviewStatusColumn.GetString())
                return PlasticLocalization.Name.ReviewStatusColumn.GetString();

            return localizedColumnName;
        }

        static string GetLocalizedColumnName(string columnName)
        {
            switch (columnName)
            {
                case TITLE_COLUMN_NAME:
                    return PlasticLocalization.Name.ReviewTitleColumn.GetString();
                case MERGE_REQUEST_STATUS_COLUMN_NAME:
                    return PlasticLocalization.Name.StatusColumn.GetString();
                case REVIEW_STATUS_COLUMN_NAME:
                    return PlasticLocalization.Name.CodeReviewStatusColumn.GetString();
                case LAST_ACTIVITY_COLUMN_NAME:
                    return PlasticLocalization.Name.LastActivityColumn.GetString();
                case CREATED_BY_COLUMN_NAME:
                    return PlasticLocalization.Name.CreatedByColumn.GetString();
                default:
                    return null;
            }
        }
    }
}
