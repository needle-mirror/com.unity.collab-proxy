using System;

using Codice.Client.Commands;
using Codice.Client.Common;
using Codice.CM.Common;
using PlasticGui;

using PlasticTableCell = Unity.PlasticSCM.Editor.UI.UIElements.DataGrid.PlasticTableCell;

namespace Unity.PlasticSCM.Editor.Developer.UpdateReport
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

        internal static Func<string, ReportLine, PlasticTableCell> BuildCellRenderFunction(
            WorkspaceInfo wkInfo)
        {
            return (string columnName, ReportLine reportLine) =>
            {
                return new PlasticTableCell()
                {
                    MainText = WorkspacePath.GetWorkspaceRelativePath(
                        wkInfo.ClientPath, reportLine.ItemPath)
                };
            };
        }

        internal static string GetRowKey(ReportLine reportLine)
        {
            return reportLine.ItemPath;
        }

        const int PATH_COLUMN_WIDTH = 605;
        const int PATH_COLUMN_MIN_WIDTH = 200;
    }
}
