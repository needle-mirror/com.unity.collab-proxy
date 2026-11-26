using System;

using Codice.CM.Common.Merge;
using PlasticGui;
using PlasticGui.WorkspaceWindow.Diff;
using Unity.PlasticSCM.Editor.UI;

using PlasticTableCell = Unity.PlasticSCM.Editor.UI.UIElements.DataGrid.PlasticTableCell;

namespace Unity.PlasticSCM.Editor.Views.Diff
{
    internal static class DiffTreeDefinition
    {
        internal static PlasticTableColumn[] BuildColumns()
        {
            return new PlasticTableColumn[]
            {
                new PlasticTableColumn(
                    PlasticLocalization.Name.PathColumn.GetString(),
                    PATH_COLUMN_NAME,
                    PlasticTableColumn.COLUMN_WIDTH_STAR,
                    PlasticTableColumn.Render.IconAndText)
            };
        }

        internal static Func<string, IPlasticTreeNode, PlasticTableCell> BuildCellRenderFunction(
            UnityDiffTree diffTree)
        {
            return (string columnName, IPlasticTreeNode node) =>
            {
                if (node is ClientDiffInfo)
                    return BuildDiffCell(diffTree, (ClientDiffInfo)node);

                if (node is CategoryGroup)
                {
                    CategoryGroup categoryGroup = (CategoryGroup)node;

                    return BuildCategoryCell(
                        categoryGroup.CategoryName, categoryGroup.GetChildrenCount());
                }

                ChangeCategory category = (ChangeCategory)node;

                return BuildCategoryCell(category.CategoryName, category.GetChildrenCount());
            };
        }

        static PlasticTableCell BuildDiffCell(UnityDiffTree diffTree, ClientDiffInfo diff)
        {
            Difference difference = diff.DiffWithMount.Difference;

            string text = ClientDiffView.GetColumnText(
                diff.DiffWithMount.Mount.RepSpec,
                difference,
                PlasticLocalization.Name.PathColumn.GetString());

            if (diffTree.HasMeta(diff))
                text = string.Concat(text, UnityConstants.TREEVIEW_META_LABEL);

            return new PlasticTableCell()
            {
                MainText = text,
                Icon = difference.IsDirectory ?
                    Images.GetFolderIcon() :
                    Images.GetFileIconFromCmPath(difference.Path),
                Trimming = PlasticTableCell.TextTrimming.Path,
                MainStyle = PlasticTableCell.StyleType.Normal
            };
        }

        static PlasticTableCell BuildCategoryCell(string categoryName, int childrenCount)
        {
            return new PlasticTableCell()
            {
                MainText = categoryName,
                SecondaryText = PlasticLocalization.Name.ItemsCount.GetString(childrenCount),
                SecondaryStyle = PlasticTableCell.StyleType.Description,
                Trimming = PlasticTableCell.TextTrimming.None,
                MainStyle = PlasticTableCell.StyleType.Normal
            };
        }

        internal const string PATH_COLUMN_NAME = "path";
    }
}
