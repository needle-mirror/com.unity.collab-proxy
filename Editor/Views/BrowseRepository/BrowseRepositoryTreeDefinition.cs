using System;

using UnityEngine;

using PlasticGui;
using PlasticGui.WorkspaceWindow.BrowseRepository;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.Avatar;

using PlasticTableCell = Unity.PlasticSCM.Editor.UI.UIElements.DataGrid.PlasticTableCell;

namespace Unity.PlasticSCM.Editor.Views.BrowseRepository
{
    internal static class BrowseRepositoryTreeDefinition
    {
        internal static PlasticTableColumn[] BuildColumns()
        {
            return new PlasticTableColumn[]
            {
                BuildColumn(
                    ITEM_COLUMN_NAME,
                    UnityConstants.BrowseRepositoryColumns.ITEM_WIDTH,
                    UnityConstants.BrowseRepositoryColumns.ITEM_MIN_WIDTH,
                    PlasticTableColumn.Render.IconAndText),
                BuildColumn(
                    SIZE_COLUMN_NAME,
                    UnityConstants.BrowseRepositoryColumns.SIZE_WIDTH,
                    UnityConstants.BrowseRepositoryColumns.SIZE_MIN_WIDTH,
                    PlasticTableColumn.Render.Text),
                BuildColumn(
                    TYPE_COLUMN_NAME,
                    UnityConstants.BrowseRepositoryColumns.TYPE_WIDTH,
                    UnityConstants.BrowseRepositoryColumns.TYPE_MIN_WIDTH,
                    PlasticTableColumn.Render.Text),
                BuildColumn(
                    BRANCH_COLUMN_NAME,
                    UnityConstants.BrowseRepositoryColumns.BRANCH_NAME_WIDTH,
                    UnityConstants.BrowseRepositoryColumns.BRANCH_NAME_MIN_WIDTH,
                    PlasticTableColumn.Render.Text),
                BuildColumn(
                    CHANGESET_COLUMN_NAME,
                    UnityConstants.BrowseRepositoryColumns.CHANGESET_NUMBER_WIDTH,
                    UnityConstants.BrowseRepositoryColumns.CHANGESET_NUMBER_MIN_WIDTH,
                    PlasticTableColumn.Render.Text),
                BuildColumn(
                    CREATED_BY_COLUMN_NAME,
                    UnityConstants.BrowseRepositoryColumns.CREATEDBY_WIDTH,
                    UnityConstants.BrowseRepositoryColumns.CREATEDBY_MIN_WIDTH,
                    PlasticTableColumn.Render.IconAndText),
                BuildColumn(
                    DATE_MODIFIED_COLUMN_NAME,
                    UnityConstants.BrowseRepositoryColumns.MODIFICATION_DATE_WIDTH,
                    UnityConstants.BrowseRepositoryColumns.MODIFICATION_DATE_MIN_WIDTH,
                    PlasticTableColumn.Render.Text),
                BuildColumn(
                    REPOSITORY_COLUMN_NAME,
                    UnityConstants.BrowseRepositoryColumns.REPOSITORY_WIDTH,
                    UnityConstants.BrowseRepositoryColumns.REPOSITORY_MIN_WIDTH,
                    PlasticTableColumn.Render.Text)
            };
        }

        internal static string GetLocalizedColumnName(string columnName)
        {
            switch (columnName)
            {
                case ITEM_COLUMN_NAME:
                    return PlasticLocalization.Name.ItemColumn.GetString();
                case SIZE_COLUMN_NAME:
                    return PlasticLocalization.Name.SizeColumn.GetString();
                case TYPE_COLUMN_NAME:
                    return PlasticLocalization.Name.TypeColumn.GetString();
                case BRANCH_COLUMN_NAME:
                    return PlasticLocalization.Name.BranchColumn.GetString();
                case CHANGESET_COLUMN_NAME:
                    return PlasticLocalization.Name.ChangesetColumn.GetString();
                case CREATED_BY_COLUMN_NAME:
                    return PlasticLocalization.Name.CreatedByColumn.GetString();
                case DATE_MODIFIED_COLUMN_NAME:
                    return PlasticLocalization.Name.DateModifiedColumn.GetString();
                case REPOSITORY_COLUMN_NAME:
                    return PlasticLocalization.Name.RepositoryColumn.GetString();
                default:
                    return null;
            }
        }

        internal static Func<string, IPlasticTreeNode, PlasticTableCell> BuildCellRenderFunction(
            Action avatarLoadedAction)
        {
            return (string columnName, IPlasticTreeNode node) =>
            {
                BrowseRepositoryTreeNode browseNode = (BrowseRepositoryTreeNode)node;

                string columnText = BrowseRepositoryInfoView.GetColumnText(
                    browseNode.Node,
                    browseNode.RepSpec,
                    GetLocalizedColumnName(columnName));

                switch (columnName)
                {
                    case ITEM_COLUMN_NAME:
                        return new PlasticTableCell()
                        {
                            MainText = columnText,
                            Icon = GetItemIcon(browseNode)
                        };
                    case SIZE_COLUMN_NAME:
                        return new PlasticTableCell()
                        {
                            MainText = columnText,
                            TextAlignment = PlasticTableCell.Alignment.Right
                        };
                    case CREATED_BY_COLUMN_NAME:
                        return new PlasticTableCell()
                        {
                            MainText = columnText,
                            Icon = GetAvatar.ForEmail(columnText, avatarLoadedAction)
                        };
                    case BRANCH_COLUMN_NAME:
                        return new PlasticTableCell()
                        {
                            MainText = columnText,
                            MainStyle = PlasticTableCell.StyleType.Lighter,
                            Trimming = PlasticTableCell.TextTrimming.Path
                        };
                    case REPOSITORY_COLUMN_NAME:
                        return new PlasticTableCell()
                        {
                            MainText = columnText,
                            MainStyle = PlasticTableCell.StyleType.Lighter
                        };
                    default:
                        return new PlasticTableCell()
                        {
                            MainText = columnText
                        };
                }
            };
        }

        internal static Func<IPlasticTree, IPlasticTreeNode, bool> BuildExpandRootFunction(
            ExpandedPathsCache expandedPathsCache)
        {
            return (IPlasticTree tree, IPlasticTreeNode node) =>
            {
                if (node == ((BrowseRepositoryTree)tree).GetRootNode())
                    return true;

                return expandedPathsCache.GetExpandedPaths().Contains(
                    ((BrowseRepositoryTreeNode)node).RelativePath);
            };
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

        static Texture GetItemIcon(BrowseRepositoryTreeNode node)
        {
            if (BrowseRepositoryInfoView.IsDirectory(node.Node))
                return Images.GetFolderIcon();

            return Images.GetFileIcon();
        }

        internal const string ITEM_COLUMN_NAME = "item";
        internal const string SIZE_COLUMN_NAME = "size";
        internal const string TYPE_COLUMN_NAME = "type";
        internal const string BRANCH_COLUMN_NAME = "branch";
        internal const string CHANGESET_COLUMN_NAME = "changeset";
        internal const string CREATED_BY_COLUMN_NAME = "createdBy";
        internal const string DATE_MODIFIED_COLUMN_NAME = "dateModified";
        internal const string REPOSITORY_COLUMN_NAME = "repository";

        internal static readonly string[] LEGACY_COLUMN_NAMES_BY_INDEX = new string[]
        {
            ITEM_COLUMN_NAME,
            SIZE_COLUMN_NAME,
            TYPE_COLUMN_NAME,
            BRANCH_COLUMN_NAME,
            CHANGESET_COLUMN_NAME,
            CREATED_BY_COLUMN_NAME,
            DATE_MODIFIED_COLUMN_NAME,
            REPOSITORY_COLUMN_NAME
        };
    }
}
