using System;
using System.Collections.Generic;

using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow.History;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.Avatar;

using PlasticTableCell = Unity.PlasticSCM.Editor.UI.UIElements.DataGrid.PlasticTableCell;
using Time = Codice.Client.Common.Time;

namespace Unity.PlasticSCM.Editor.Views.History
{
    internal static class HistoryTableDefinition
    {
        internal const string COMMENT_COLUMN_NAME = "comment";
        internal const string CREATION_DATE_COLUMN_NAME = "creationdate";
        internal const string TYPE_COLUMN_NAME = "type";
        internal const string CREATED_BY_COLUMN_NAME = "createdby";
        internal const string CHANGESET_COLUMN_NAME = "changeset";
        internal const string BRANCH_COLUMN_NAME = "branch";

        internal static PlasticTableColumn[] BuildColumns()
        {
            return new PlasticTableColumn[]
            {
                BuildColumn(
                    COMMENT_COLUMN_NAME,
                    COMMENT_WIDTH,
                    COMMENT_MIN_WIDTH,
                    PlasticTableColumn.Render.IconAndText),
                BuildColumn(
                    CREATION_DATE_COLUMN_NAME,
                    CREATION_DATE_WIDTH,
                    CREATION_DATE_MIN_WIDTH,
                    PlasticTableColumn.Render.Text),
                BuildColumn(
                    TYPE_COLUMN_NAME,
                    TYPE_WIDTH,
                    TYPE_MIN_WIDTH,
                    PlasticTableColumn.Render.Text),
                BuildColumn(
                    CREATED_BY_COLUMN_NAME,
                    CREATED_BY_WIDTH,
                    CREATED_BY_MIN_WIDTH,
                    PlasticTableColumn.Render.Text),
                BuildColumn(
                    CHANGESET_COLUMN_NAME,
                    CHANGESET_WIDTH,
                    CHANGESET_MIN_WIDTH,
                    PlasticTableColumn.Render.Text),
                BuildColumn(
                    BRANCH_COLUMN_NAME,
                    BRANCH_WIDTH,
                    BRANCH_MIN_WIDTH,
                    PlasticTableColumn.Render.Text)
            };
        }

        internal static IList<string> BuildLegacyColumnNamesByIndex()
        {
            return new string[]
            {
                COMMENT_COLUMN_NAME,
                CREATION_DATE_COLUMN_NAME,
                TYPE_COLUMN_NAME,
                CREATED_BY_COLUMN_NAME,
                CHANGESET_COLUMN_NAME,
                BRANCH_COLUMN_NAME
            };
        }

        internal static Dictionary<string, IComparer<RepObjectInfo>> BuildColumnComparers(
            string wkPath,
            Func<RepositorySpec> getRepSpec)
        {
            Dictionary<string, IComparer<RepObjectInfo>> result =
                new Dictionary<string, IComparer<RepObjectInfo>>();

            foreach (PlasticTableColumn column in BuildColumns())
            {
                if (column.NameKey == TYPE_COLUMN_NAME)
                {
                    result.Add(
                        column.NameKey,
                        BuildPlasticTableComparer<RepObjectInfo>.Build(
                            PlasticTableColumn.Type.String, row => GetTypeText(row)));
                    continue;
                }

                result.Add(
                    column.NameKey,
                    new RepSpecLazyComparer(wkPath, getRepSpec, column.Name));
            }

            return result;
        }

        internal static Func<string, RepObjectInfo, PlasticTableCell> BuildCellRenderFunction(
            string wkPath,
            Func<RepositorySpec> getRepSpec,
            Func<long> getLoadedRevisionId,
            Action avatarLoadedAction)
        {
            return (string columnName, RepObjectInfo revision) =>
            {
                RepositorySpec repSpec = getRepSpec();

                string columnText = HistoryInfoView.GetColumnText(
                    wkPath, repSpec, revision, GetLocalizedColumnName(columnName));

                bool bIsLoaded = revision.Id == getLoadedRevisionId();

                bool bIsPurged = IsPurged(revision);

                PlasticTableCell.StyleType style = bIsLoaded ?
                    PlasticTableCell.StyleType.Bold :
                    PlasticTableCell.StyleType.Normal;

                PlasticTableCell.StyleType secondaryStyle = bIsLoaded ?
                    PlasticTableCell.StyleType.Bold :
                    PlasticTableCell.StyleType.Lighter;

                PlasticTableCell.ColorType color = bIsPurged ?
                    PlasticTableCell.ColorType.Disabled :
                    PlasticTableCell.ColorType.Regular;

                switch (columnName)
                {
                    case COMMENT_COLUMN_NAME:
                        string userName = PlasticGui.Plastic.API.GetUserName(
                            repSpec.Server, revision.Owner);

                        return new PlasticTableCell()
                        {
                            MainText = columnText,
                            MainStyle = style,
                            MainColor = color,
                            Icon = GetAvatar.ForEmail(userName, avatarLoadedAction),
                            OverlayIcon = bIsPurged ? Images.GetDeletedLocalOverlayIcon() : null,
                            IconTooltip = bIsPurged ?
                                PlasticLocalization.Name.PurgedRevision.GetString() :
                                userName
                        };
                    case CREATION_DATE_COLUMN_NAME:
                        return new PlasticTableCell()
                        {
                            MainText = Time.GetLongTimeAgoString(revision.LocalTimeStamp),
                            MainStyle = style,
                            MainColor = color,
                            Tooltip = columnText
                        };
                    case TYPE_COLUMN_NAME:
                        return new PlasticTableCell()
                        {
                            MainText = GetTypeText(revision),
                            MainStyle = style,
                            MainColor = color
                        };
                    case BRANCH_COLUMN_NAME:
                        return new PlasticTableCell()
                        {
                            MainText = columnText,
                            MainStyle = secondaryStyle,
                            MainColor = color
                        };
                    default:
                        return new PlasticTableCell()
                        {
                            MainText = columnText,
                            MainStyle = style,
                            MainColor = color
                        };
                }
            };
        }

        internal static Func<string, IList<RepObjectInfo>, IList<RepObjectInfo>>
            BuildFilterFunction(
            string wkPath,
            Func<RepositorySpec> getRepSpec)
        {
            return new TableFilter<RepObjectInfo>(
                PlasticTableColumn.GetColumnNames(BuildColumns()),
                (columnTitle, row) => HistoryInfoView.GetColumnText(
                    wkPath, getRepSpec(), row, columnTitle))
                .Filter;
        }

        internal static string GetRowKey(RepObjectInfo row)
        {
            return row.GUID.ToString();
        }

        static PlasticTableColumn BuildColumn(
            string columnName,
            int width,
            int minWidth,
            PlasticTableColumn.Render render)
        {
            return new PlasticTableColumn(
                GetLocalizedColumnName(columnName),
                columnName,
                width,
                render)
            {
                MinWidth = minWidth
            };
        }

        static bool IsPurged(RepObjectInfo revision)
        {
            return revision is HistoryRevision &&
                ((HistoryRevision)revision).DataStatus ==
                HistoryRevision.DataAvailability.Purged;
        }

        static string GetTypeText(RepObjectInfo revision)
        {
            if (revision is MoveRealizationInfo)
                return PlasticLocalization.Name.MovedDiffCategory.GetString();

            if (revision is RemovedRealizationInfo)
                return PlasticLocalization.Name.DeletedDiffCategory.GetString();

            if (((HistoryRevision)revision).ParentRevisionId == -1)
                return PlasticLocalization.Name.AddedDiffCategory.GetString();

            return PlasticLocalization.Name.ChangedDiffCategory.GetString();
        }

        static string GetLocalizedColumnName(string columnName)
        {
            switch (columnName)
            {
                case COMMENT_COLUMN_NAME:
                    return PlasticLocalization.Name.CommentColumn.GetString();
                case CREATION_DATE_COLUMN_NAME:
                    return PlasticLocalization.Name.CreationDateColumn.GetString();
                case TYPE_COLUMN_NAME:
                    return PlasticLocalization.Name.TypeColumn.GetString();
                case CREATED_BY_COLUMN_NAME:
                    return PlasticLocalization.Name.CreatedByColumn.GetString();
                case CHANGESET_COLUMN_NAME:
                    return PlasticLocalization.Name.ChangesetColumn.GetString();
                case BRANCH_COLUMN_NAME:
                    return PlasticLocalization.Name.BranchColumn.GetString();
                default:
                    return string.Empty;
            }
        }

        sealed class RepSpecLazyComparer : IComparer<RepObjectInfo>
        {
            internal RepSpecLazyComparer(
                string wkPath,
                Func<RepositorySpec> getRepSpec,
                string localizedColumnName)
            {
                mWkPath = wkPath;
                mGetRepSpec = getRepSpec;
                mLocalizedColumnName = localizedColumnName;
            }

            public int Compare(RepObjectInfo x, RepObjectInfo y)
            {
                RepositorySpec repSpec = mGetRepSpec();

                if (mComparer == null || !object.Equals(mComparerRepSpec, repSpec))
                {
                    mComparer = new HistoryViewComparer(
                        mWkPath, repSpec, mLocalizedColumnName);
                    mComparerRepSpec = repSpec;
                }

                return mComparer.Compare(x, y);
            }

            HistoryViewComparer mComparer;
            RepositorySpec mComparerRepSpec;

            readonly string mWkPath;
            readonly Func<RepositorySpec> mGetRepSpec;
            readonly string mLocalizedColumnName;
        }

        const int COMMENT_WIDTH = 400;
        const int COMMENT_MIN_WIDTH = 100;
        const int CREATION_DATE_WIDTH = 250;
        const int CREATION_DATE_MIN_WIDTH = 100;
        const int TYPE_WIDTH = 120;
        const int TYPE_MIN_WIDTH = 50;
        const int CREATED_BY_WIDTH = 250;
        const int CREATED_BY_MIN_WIDTH = 100;
        const int CHANGESET_WIDTH = 100;
        const int CHANGESET_MIN_WIDTH = 50;
        const int BRANCH_WIDTH = 200;
        const int BRANCH_MIN_WIDTH = 100;
    }
}
