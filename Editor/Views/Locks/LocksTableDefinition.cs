using System;
using System.Collections.Generic;
using System.IO;

using UnityEngine;

using Codice.Client.Common;
using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow.Locks;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.Avatar;

using PlasticTableCell = Unity.PlasticSCM.Editor.UI.UIElements.DataGrid.PlasticTableCell;
using Time = Codice.Client.Common.Time;

namespace Unity.PlasticSCM.Editor.Views.Locks
{
    internal static class LocksTableDefinition
    {
        internal const string ITEM_COLUMN_NAME = "item";
        internal const string OWNER_COLUMN_NAME = "owner";
        internal const string STATUS_COLUMN_NAME = "status";
        internal const string DATE_MODIFIED_COLUMN_NAME = "datemodified";
        internal const string BRANCH_COLUMN_NAME = "branch";
        internal const string DESTINATION_BRANCH_COLUMN_NAME = "destinationbranch";

        internal static PlasticTableColumn[] BuildColumns()
        {
            return new PlasticTableColumn[]
            {
                BuildColumn(
                    ITEM_COLUMN_NAME,
                    UnityConstants.LocksColumns.PATH_WIDTH,
                    UnityConstants.LocksColumns.PATH_MIN_WIDTH,
                    PlasticTableColumn.Render.IconAndText),
                BuildColumn(
                    OWNER_COLUMN_NAME,
                    UnityConstants.LocksColumns.OWNER_WIDTH,
                    UnityConstants.LocksColumns.OWNER_MIN_WIDTH,
                    PlasticTableColumn.Render.IconAndText),
                BuildColumn(
                    STATUS_COLUMN_NAME,
                    UnityConstants.LocksColumns.LOCK_TYPE_WIDTH,
                    UnityConstants.LocksColumns.LOCK_TYPE_MIN_WIDTH,
                    PlasticTableColumn.Render.IconAndText),
                BuildColumn(
                    DATE_MODIFIED_COLUMN_NAME,
                    UnityConstants.LocksColumns.MODIFICATION_DATE_WIDTH,
                    UnityConstants.LocksColumns.MODIFICATION_DATE_MIN_WIDTH,
                    PlasticTableColumn.Render.Text),
                BuildColumn(
                    BRANCH_COLUMN_NAME,
                    UnityConstants.LocksColumns.BRANCH_NAME_WIDTH,
                    UnityConstants.LocksColumns.BRANCH_NAME_MIN_WIDTH,
                    PlasticTableColumn.Render.Text),
                BuildColumn(
                    DESTINATION_BRANCH_COLUMN_NAME,
                    UnityConstants.LocksColumns.DESTINATION_BRANCH_NAME_WIDTH,
                    UnityConstants.LocksColumns.DESTINATION_BRANCH_NAME_MIN_WIDTH,
                    PlasticTableColumn.Render.Text)
            };
        }

        internal static IList<string> BuildLegacyColumnNamesByIndex()
        {
            return new string[]
            {
                ITEM_COLUMN_NAME,
                OWNER_COLUMN_NAME,
                STATUS_COLUMN_NAME,
                DATE_MODIFIED_COLUMN_NAME,
                BRANCH_COLUMN_NAME,
                DESTINATION_BRANCH_COLUMN_NAME
            };
        }

        internal static Dictionary<string, IComparer<LockInfo>> BuildColumnComparers(
            RepositorySpec repSpec)
        {
            Dictionary<string, IComparer<LockInfo>> result =
                new Dictionary<string, IComparer<LockInfo>>();

            foreach (PlasticTableColumn column in BuildColumns())
            {
                result.Add(
                    column.NameKey,
                    new LocksViewComparer(repSpec, column.Name));
            }

            return result;
        }

        internal static Func<string, LockInfo, PlasticTableCell> BuildCellRenderFunction(
            string wkPath,
            RepositorySpec repSpec,
            Action avatarLoadedAction)
        {
            return (string columnName, LockInfo lockInfo) =>
            {
                string columnText = LockInfoView.GetColumnText(
                    repSpec, lockInfo, GetLocalizedColumnName(columnName));

                switch (columnName)
                {
                    case ITEM_COLUMN_NAME:
                        return new PlasticTableCell()
                        {
                            MainText = columnText,
                            MainStyle = PlasticTableCell.StyleType.Normal,
                            MainColor = PlasticTableCell.ColorType.Regular,
                            Icon = GetItemIcon(wkPath, lockInfo.CmPath),
                            Trimming = PlasticTableCell.TextTrimming.Path
                        };
                    case OWNER_COLUMN_NAME:
                        return new PlasticTableCell()
                        {
                            MainText = columnText,
                            MainStyle = PlasticTableCell.StyleType.Normal,
                            MainColor = PlasticTableCell.ColorType.Regular,
                            Icon = GetAvatar.ForEmail(columnText, avatarLoadedAction)
                        };
                    case STATUS_COLUMN_NAME:
                        return new PlasticTableCell()
                        {
                            MainText = columnText,
                            MainStyle = PlasticTableCell.StyleType.Normal,
                            MainColor = PlasticTableCell.ColorType.Regular,
                            Icon = lockInfo.Status == LockInfo.LockStatus.Locked ?
                                Images.GetLockIcon() :
                                Images.GetLockRetainedIcon()
                        };
                    case DATE_MODIFIED_COLUMN_NAME:
                        return BuildDateModifiedCell(lockInfo.UtcTicks);
                    case BRANCH_COLUMN_NAME:
                        return new PlasticTableCell()
                        {
                            MainText = columnText,
                            MainStyle = PlasticTableCell.StyleType.Normal,
                            MainColor = PlasticTableCell.ColorType.Regular,
                            Trimming = PlasticTableCell.TextTrimming.Path
                        };
                    default:
                        return new PlasticTableCell()
                        {
                            MainText = columnText,
                            MainStyle = PlasticTableCell.StyleType.Normal,
                            MainColor = PlasticTableCell.ColorType.Regular
                        };
                }
            };
        }

        internal static Func<string, IList<LockInfo>, IList<LockInfo>> BuildFilterFunction(
            RepositorySpec repSpec)
        {
            return new TableFilter<LockInfo>(
                PlasticTableColumn.GetColumnNames(BuildColumns()),
                (columnTitle, row) => LockInfoView.GetColumnText(repSpec, row, columnTitle))
                .Filter;
        }

        internal static string GetRowKey(LockInfo row)
        {
            return string.Concat(row.RepId, ":", row.ItemGuid);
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

        static PlasticTableCell BuildDateModifiedCell(long utcTicks)
        {
            if (utcTicks <= 0)
            {
                return new PlasticTableCell()
                {
                    MainText = string.Empty,
                    MainStyle = PlasticTableCell.StyleType.Normal,
                    MainColor = PlasticTableCell.ColorType.Regular
                };
            }

            string dateFormat = ClientConfig.Get().GetClientConfigData().FindOutputDateFormat;
            DateTime localDateTime = new DateTime(utcTicks, DateTimeKind.Utc).ToLocalTime();

            return new PlasticTableCell()
            {
                MainText = Time.GetLongTimeAgoString(localDateTime),
                MainStyle = PlasticTableCell.StyleType.Normal,
                MainColor = PlasticTableCell.ColorType.Regular,
                Tooltip = string.Format(string.Format("{{0:{0}}}", dateFormat), localDateTime)
            };
        }

        static Texture GetItemIcon(string wkPath, string cmPath)
        {
            string fullPath = WorkspacePath.GetWorkspacePathFromCmPath(
                wkPath, cmPath, Path.DirectorySeparatorChar);

            return Images.GetFileIcon(fullPath);
        }

        static string GetLocalizedColumnName(string columnName)
        {
            switch (columnName)
            {
                case ITEM_COLUMN_NAME:
                    return PlasticLocalization.Name.ItemColumn.GetString();
                case OWNER_COLUMN_NAME:
                    return PlasticLocalization.Name.OwnerColumn.GetString();
                case STATUS_COLUMN_NAME:
                    return PlasticLocalization.Name.StatusColumn.GetString();
                case DATE_MODIFIED_COLUMN_NAME:
                    return PlasticLocalization.Name.DateModifiedColumn.GetString();
                case BRANCH_COLUMN_NAME:
                    return PlasticLocalization.Name.BranchColumn.GetString();
                case DESTINATION_BRANCH_COLUMN_NAME:
                    return PlasticLocalization.Name.DestinationBranchColumn.GetString();
                default:
                    return string.Empty;
            }
        }
    }
}
