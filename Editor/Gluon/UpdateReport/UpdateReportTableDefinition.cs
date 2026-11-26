using System;

using Codice.Client.Common;
using Codice.CM.Common;
using PlasticGui;

using PlasticTableCell = Unity.PlasticSCM.Editor.UI.UIElements.DataGrid.PlasticTableCell;

namespace Unity.PlasticSCM.Editor.Gluon.UpdateReport
{
    internal static class UpdateReportTableDefinition
    {
        internal const string PATH_COLUMN_NAME = "path";

        internal static PlasticTableColumn[] BuildColumns()
        {
            return new PlasticTableColumn[]
            {
                new PlasticTableColumn(
                    PlasticLocalization.Name.PathColumn.GetString(),
                    PATH_COLUMN_NAME,
                    PATH_COLUMN_WIDTH,
                    PlasticTableColumn.Render.CheckBoxAndText)
                {
                    MinWidth = PATH_COLUMN_MIN_WIDTH
                }
            };
        }

        internal static Func<string, ErrorMessage, PlasticTableCell> BuildCellRenderFunction(
            WorkspaceInfo wkInfo)
        {
            return (string columnName, ErrorMessage errorMessage) =>
            {
                return new PlasticTableCell()
                {
                    MainText = WorkspacePath.ClientToCM(errorMessage.Path, wkInfo.ClientPath)
                };
            };
        }

        const int PATH_COLUMN_WIDTH = 600;
        const int PATH_COLUMN_MIN_WIDTH = 200;
    }
}
