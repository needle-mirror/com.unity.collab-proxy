using System;
using System.Collections.Generic;

using PlasticGui;
using Unity.PlasticSCM.Editor.UI;

using PlasticTableCell = Unity.PlasticSCM.Editor.UI.UIElements.DataGrid.PlasticTableCell;

namespace Unity.PlasticSCM.Editor.Views.PendingChanges.PendingMergeLinks
{
    internal static class PendingMergeLinksTableDefinition
    {
        internal const string DESCRIPTION_COLUMN_NAME = "description";

        internal static PlasticTableColumn[] BuildColumns()
        {
            return new PlasticTableColumn[]
            {
                new PlasticTableColumn(
                    PlasticLocalization.Name.MergeLinkDescriptionColumn.GetString(),
                    DESCRIPTION_COLUMN_NAME,
                    PlasticTableColumn.COLUMN_WIDTH_STAR,
                    PlasticTableColumn.Render.IconAndText)
            };
        }

        internal static Func<string, string, PlasticTableCell> BuildCellRenderFunction()
        {
            return (string columnName, string mergeLinkText) =>
            {
                return new PlasticTableCell()
                {
                    MainText = mergeLinkText,
                    Icon = Images.GetMergeLinkIcon()
                };
            };
        }

        internal static Dictionary<string, IComparer<string>> BuildColumnComparers()
        {
            return new Dictionary<string, IComparer<string>>()
            {
                {
                    DESCRIPTION_COLUMN_NAME,
                    BuildPlasticTableComparer<string>.Build(
                        PlasticTableColumn.Type.String, mergeLinkText => mergeLinkText)
                }
            };
        }
    }
}
