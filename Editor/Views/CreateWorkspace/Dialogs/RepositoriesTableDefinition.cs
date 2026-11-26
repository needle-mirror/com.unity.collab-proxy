using System;
using System.Collections.Generic;

using Codice.Client.Common;
using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow.Home.Repositories;
using Unity.PlasticSCM.Editor.UI;

using PlasticGuiRepositoriesTableDefinition =
    PlasticGui.WorkspaceWindow.Home.Repositories.RepositoriesTableDefinition;
using PlasticTableCell = Unity.PlasticSCM.Editor.UI.UIElements.DataGrid.PlasticTableCell;

namespace Unity.PlasticSCM.Editor.Views.CreateWorkspace.Dialogs
{
    internal static class RepositoriesTableDefinition
    {
        internal const string NAME_COLUMN_NAME = "name";
        internal const string SERVER_COLUMN_NAME = "server";

        internal static PlasticTableColumn[] BuildColumns()
        {
            return new PlasticTableColumn[]
            {
                new PlasticTableColumn(
                    GetLocalizedColumnName(NAME_COLUMN_NAME),
                    NAME_COLUMN_NAME,
                    NAME_COLUMN_WIDTH,
                    PlasticTableColumn.Render.IconAndText)
                {
                    MinWidth = COLUMN_MIN_WIDTH
                },
                new PlasticTableColumn(
                    GetLocalizedColumnName(SERVER_COLUMN_NAME),
                    SERVER_COLUMN_NAME,
                    SERVER_COLUMN_WIDTH,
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
                NAME_COLUMN_NAME,
                SERVER_COLUMN_NAME
            };
        }

        internal static Func<string, RepositoryInfo, PlasticTableCell> BuildCellRenderFunction()
        {
            return (string columnName, RepositoryInfo repInfo) =>
            {
                string columnText = RepositoryInfoView.GetColumnText(
                    GetLocalizedColumnName(columnName), repInfo);

                if (columnName == NAME_COLUMN_NAME)
                {
                    return new PlasticTableCell()
                    {
                        MainText = columnText,
                        Icon = Images.GetRepositoryIcon(),
                        Trimming = PlasticTableCell.TextTrimming.Path
                    };
                }

                return new PlasticTableCell()
                {
                    MainText = columnText,
                    MainStyle = PlasticTableCell.StyleType.Lighter,
                    Trimming = PlasticTableCell.TextTrimming.Path
                };
            };
        }

        internal static Dictionary<string, IComparer<RepositoryInfo>> BuildColumnComparers()
        {
            Dictionary<string, IComparer<RepositoryInfo>> comparersByColumnTitle =
                PlasticGuiRepositoriesTableDefinition.BuildColumnComparers();

            Dictionary<string, IComparer<RepositoryInfo>> result =
                new Dictionary<string, IComparer<RepositoryInfo>>();

            foreach (PlasticTableColumn column in BuildColumns())
                result.Add(column.NameKey, comparersByColumnTitle[column.Name]);

            return result;
        }

        internal static Func<string, IList<RepositoryInfo>, IList<RepositoryInfo>>
            BuildFilterFunction()
        {
            return PlasticGuiRepositoriesTableDefinition.TableFilter.Filter;
        }

        internal static string GetRowKey(RepositoryInfo repInfo)
        {
            return repInfo.GetRepSpec().ToDisplayString();
        }

        static string GetLocalizedColumnName(string columnName)
        {
            if (columnName == NAME_COLUMN_NAME)
                return PlasticLocalization.Name.NameColumn.GetString();

            return PlasticLocalization.Name.ServerColumn.GetString();
        }

        const int NAME_COLUMN_WIDTH = 320;
        const int SERVER_COLUMN_WIDTH = 200;
        const int COLUMN_MIN_WIDTH = 200;
    }
}
