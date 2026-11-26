using System;
using System.Collections.Generic;
using System.IO;

using UnityEngine;

using Codice.Client.BaseCommands.Merge;
using Codice.Client.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow.Merge;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.Avatar;
using Unity.PlasticSCM.Editor.UI.Tree;

using PlasticTableCell = Unity.PlasticSCM.Editor.UI.UIElements.DataGrid.PlasticTableCell;

namespace Unity.PlasticSCM.Editor.Views.Merge.Developer
{
    internal static class MergeTreeDefinition
    {
        internal static PlasticTableColumn[] BuildColumns(bool enableFiltering)
        {
            List<PlasticTableColumn> result = new List<PlasticTableColumn>();

            result.Add(new PlasticTableColumn(
                GetLocalizedColumnName(PATH_COLUMN_NAME),
                PATH_COLUMN_NAME, 450,
                enableFiltering ?
                    PlasticTableColumn.Render.CheckBoxIconAndText :
                    PlasticTableColumn.Render.IconAndText)
            {
                MinWidth = 200
            });

            result.Add(new PlasticTableColumn(
                GetLocalizedColumnName(SIZE_COLUMN_NAME),
                SIZE_COLUMN_NAME, 150,
                PlasticTableColumn.Render.Text)
            {
                MinWidth = 45
            });

            result.Add(new PlasticTableColumn(
                GetLocalizedColumnName(AUTHOR_COLUMN_NAME),
                AUTHOR_COLUMN_NAME, 150,
                PlasticTableColumn.Render.IconAndText)
            {
                MinWidth = 80
            });

            result.Add(new PlasticTableColumn(
                GetLocalizedColumnName(DETAILS_COLUMN_NAME),
                DETAILS_COLUMN_NAME, 200,
                PlasticTableColumn.Render.Text)
            {
                MinWidth = 100,
                IsVisible = false
            });

            result.Add(new PlasticTableColumn(
                GetLocalizedColumnName(RESOLUTION_COLUMN_NAME),
                RESOLUTION_COLUMN_NAME, 250,
                PlasticTableColumn.Render.Text)
            {
                MinWidth = 120
            });

            result.Add(new PlasticTableColumn(
                GetLocalizedColumnName(DATE_MODIFIED_COLUMN_NAME),
                DATE_MODIFIED_COLUMN_NAME, 330,
                PlasticTableColumn.Render.Text)
            {
                MinWidth = 100
            });

            result.Add(new PlasticTableColumn(
                GetLocalizedColumnName(COMMENT_COLUMN_NAME),
                COMMENT_COLUMN_NAME, 400,
                PlasticTableColumn.Render.Text)
            {
                MinWidth = 100
            });

            return result.ToArray();
        }

        internal static string GetLocalizedColumnName(string columnName)
        {
            switch (columnName)
            {
                case PATH_COLUMN_NAME:
                    return PlasticLocalization.Name.PathColumn.GetString();
                case SIZE_COLUMN_NAME:
                    return PlasticLocalization.Name.SizeColumn.GetString();
                case AUTHOR_COLUMN_NAME:
                    return PlasticLocalization.Name.AuthorColumn.GetString();
                case DETAILS_COLUMN_NAME:
                    return PlasticLocalization.Name.DetailsColumn.GetString();
                case RESOLUTION_COLUMN_NAME:
                    return PlasticLocalization.Name.ResolutionMethodColumn.GetString();
                case DATE_MODIFIED_COLUMN_NAME:
                    return PlasticLocalization.Name.DateModifiedColumn.GetString();
                case COMMENT_COLUMN_NAME:
                    return PlasticLocalization.Name.CommentColumn.GetString();
                default:
                    return null;
            }
        }

        internal static Func<string, IPlasticTreeNode, PlasticTableCell> BuildCellRenderFunction(
            string wkPath,
            Func<UnityMergeTree> mergeTreeFunc,
            Func<MergeSolvedFileConflicts> solvedFileConflictsFunc,
            Action avatarLoadedAction)
        {
            return (string columnName, IPlasticTreeNode node) =>
            {
                MergeChangesCategory category = node as MergeChangesCategory;

                if (category != null)
                {
                    return BuildCategoryCell(
                        category, solvedFileConflictsFunc(), columnName);
                }

                return BuildChangeCell(
                    wkPath,
                    mergeTreeFunc(),
                    solvedFileConflictsFunc(),
                    (MergeChangeInfo)node,
                    columnName,
                    avatarLoadedAction);
            };
        }

        internal static Func<IPlasticTreeNode, bool> BuildDefaultSelectionFunction(
            bool enableFiltering)
        {
            return (IPlasticTreeNode node) =>
            {
                MergeChangeInfo changeInfo = node as MergeChangeInfo;

                if (changeInfo == null || changeInfo.DirectoryConflict == null)
                    return false;

                if (enableFiltering &&
                    ((ICheckablePlasticTreeNode)changeInfo).IsChecked() == false)
                    return false;

                return !changeInfo.DirectoryConflict.IsResolved();
            };
        }

        internal static Func<IPlasticTree, IPlasticTreeNode, bool> BuildExpandFunction()
        {
            return (IPlasticTree tree, IPlasticTreeNode node) =>
            {
                MergeChangesCategory category = node as MergeChangesCategory;

                if (category == null)
                    return false;

                if (tree.GetNodesCount() == 1)
                    return true;

                if (category.CategoryType == MergeChangesCategory.Type.FileConflicts)
                    return true;

                return category.GetChildrenCount() <= NODES_TO_EXPAND_CATEGORY;
            };
        }

        static PlasticTableCell BuildCategoryCell(
            MergeChangesCategory category,
            MergeSolvedFileConflicts solvedFileConflicts,
            string columnName)
        {
            if (columnName != PATH_COLUMN_NAME)
                return new PlasticTableCell() { MainText = string.Empty };

            return new PlasticTableCell()
            {
                MainText = category.GetCategoryName(),
                MainColor = GetCategoryColor(category, solvedFileConflicts),
                SecondaryText = category.GetChildrenCountText(),
                SecondaryStyle = PlasticTableCell.StyleType.Description
            };
        }

        static PlasticTableCell BuildChangeCell(
            string wkPath,
            UnityMergeTree mergeTree,
            MergeSolvedFileConflicts solvedFileConflicts,
            MergeChangeInfo changeInfo,
            string columnName,
            Action avatarLoadedAction)
        {
            MergeChangeInfo metaChangeInfo = mergeTree.GetMetaChange(changeInfo);

            string text = changeInfo.GetColumnText(GetLocalizedColumnName(columnName));

            bool bIsCurrentConflict = IsCurrent.Conflict(
                changeInfo, metaChangeInfo, solvedFileConflicts);

            PlasticTableCell.StyleType mainStyle = bIsCurrentConflict ?
                PlasticTableCell.StyleType.Bold :
                PlasticTableCell.StyleType.Normal;

            PlasticTableCell.StyleType secondaryStyle = bIsCurrentConflict ?
                PlasticTableCell.StyleType.Bold :
                PlasticTableCell.StyleType.Lighter;

            switch (columnName)
            {
                case PATH_COLUMN_NAME:
                    return new PlasticTableCell()
                    {
                        MainText = metaChangeInfo != null ?
                            string.Concat(text, UnityConstants.TREEVIEW_META_LABEL) :
                            text,
                        Icon = GetIcon(wkPath, changeInfo),
                        OverlayIcon = GetChangesOverlayIcon.ForPlasticMergeChange(
                            changeInfo,
                            IsSolved.Conflict(changeInfo, metaChangeInfo, solvedFileConflicts)),
                        Trimming = PlasticTableCell.TextTrimming.Path,
                        MainStyle = mainStyle
                    };
                case AUTHOR_COLUMN_NAME:
                    return new PlasticTableCell()
                    {
                        MainText = text,
                        Icon = GetAvatar.ForEmail(text, avatarLoadedAction),
                        MainStyle = mainStyle
                    };
                case SIZE_COLUMN_NAME:
                    return new PlasticTableCell()
                    {
                        MainText = GetSizeText(text, changeInfo, metaChangeInfo),
                        TextAlignment = PlasticTableCell.Alignment.Right,
                        MainStyle = secondaryStyle
                    };
                default:
                    return new PlasticTableCell()
                    {
                        MainText = text,
                        MainStyle = secondaryStyle
                    };
            }
        }

        static PlasticTableCell.ColorType GetCategoryColor(
            MergeChangesCategory category,
            MergeSolvedFileConflicts solvedFileConflicts)
        {
            if (category.CategoryType == MergeChangesCategory.Type.DirectoryConflicts)
            {
                return GetConflictsColor(
                    category,
                    MergeChangesTree.GetSolvedDirectoryConflictsCount(category));
            }

            if (category.CategoryType == MergeChangesCategory.Type.FileConflicts)
            {
                return GetConflictsColor(
                    category,
                    solvedFileConflicts == null ? 0 : solvedFileConflicts.GetCount());
            }

            return PlasticTableCell.ColorType.Regular;
        }

        static PlasticTableCell.ColorType GetConflictsColor(
            MergeChangesCategory category,
            int solvedChildrenCount)
        {
            return category.GetChildrenCount() > solvedChildrenCount ?
                PlasticTableCell.ColorType.Red :
                PlasticTableCell.ColorType.Green;
        }

        static string GetSizeText(
            string text,
            MergeChangeInfo changeInfo,
            MergeChangeInfo metaChangeInfo)
        {
            if (metaChangeInfo == null)
                return text;

            return SizeConverter.ConvertToSizeString(
                changeInfo.GetSize() + metaChangeInfo.GetSize());
        }

        static Texture GetIcon(string wkPath, MergeChangeInfo changeInfo)
        {
            if (changeInfo.IsDirectory())
                return Images.GetFolderIcon();

            return Images.GetFileIcon(WorkspacePath.GetWorkspacePathFromCmPath(
                wkPath, changeInfo.GetPath(), Path.DirectorySeparatorChar));
        }

        internal const string PATH_COLUMN_NAME = "path";
        internal const string SIZE_COLUMN_NAME = "size";
        internal const string AUTHOR_COLUMN_NAME = "author";
        internal const string DETAILS_COLUMN_NAME = "details";
        internal const string RESOLUTION_COLUMN_NAME = "resolution";
        internal const string DATE_MODIFIED_COLUMN_NAME = "dateModified";
        internal const string COMMENT_COLUMN_NAME = "comment";

        internal static readonly string[] LEGACY_COLUMN_NAMES_BY_INDEX = new string[]
        {
            PATH_COLUMN_NAME,
            SIZE_COLUMN_NAME,
            AUTHOR_COLUMN_NAME,
            DETAILS_COLUMN_NAME,
            RESOLUTION_COLUMN_NAME,
            DATE_MODIFIED_COLUMN_NAME,
            COMMENT_COLUMN_NAME
        };

        const int NODES_TO_EXPAND_CATEGORY = 10;
    }
}
