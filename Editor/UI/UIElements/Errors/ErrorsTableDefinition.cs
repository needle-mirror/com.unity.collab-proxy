using System;
using System.Collections.Generic;

using Codice.CM.Common;
using PlasticGui;

using PlasticTableCell = Unity.PlasticSCM.Editor.UI.UIElements.DataGrid.PlasticTableCell;

namespace Unity.PlasticSCM.Editor.UI.UIElements.Errors
{
    internal static class ErrorsTableDefinition
    {
        internal const string PATH_COLUMN_NAME = "path";
        internal const string REASON_COLUMN_NAME = "reason";

        internal static PlasticTableColumn[] BuildColumns()
        {
            return new PlasticTableColumn[]
            {
                new PlasticTableColumn(
                    PlasticLocalization.Name.PathColumn.GetString(),
                    PATH_COLUMN_NAME,
                    PATH_COLUMN_WIDTH,
                    PlasticTableColumn.Render.Text)
                {
                    MinWidth = COLUMN_MIN_WIDTH
                },
                new PlasticTableColumn(
                    PlasticLocalization.Name.Reason.GetString(),
                    REASON_COLUMN_NAME,
                    REASON_COLUMN_WIDTH,
                    PlasticTableColumn.Render.Text)
                {
                    MinWidth = COLUMN_MIN_WIDTH
                }
            };
        }

        internal static IList<string> BuildLegacyColumnNamesByIndex()
        {
            return new string[]
            {
                PATH_COLUMN_NAME,
                REASON_COLUMN_NAME
            };
        }

        internal static Func<string, ErrorMessage, PlasticTableCell> BuildCellRenderFunction()
        {
            return (string columnName, ErrorMessage errorMessage) =>
            {
                return new PlasticTableCell()
                {
                    MainText = GetColumnText(columnName, errorMessage),
                    MainStyle = columnName == PATH_COLUMN_NAME ?
                        PlasticTableCell.StyleType.Normal :
                        PlasticTableCell.StyleType.Lighter
                };
            };
        }

        internal static string GetRowKey(ErrorMessage errorMessage)
        {
            return string.Concat(errorMessage.Path, ROW_KEY_SEPARATOR, errorMessage.Error);
        }

        static string GetColumnText(string columnName, ErrorMessage errorMessage)
        {
            if (columnName == PATH_COLUMN_NAME)
                return errorMessage.Path;

            return errorMessage.Error;
        }

        const int PATH_COLUMN_WIDTH = 300;
        const int REASON_COLUMN_WIDTH = 600;
        const int COLUMN_MIN_WIDTH = 200;
        const string ROW_KEY_SEPARATOR = "\n";
    }
}
