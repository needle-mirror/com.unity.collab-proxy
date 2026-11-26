using System;
using System.Collections.Generic;

using UnityEngine.UIElements;

using PlasticGui;
using Unity.PlasticSCM.Editor.UI.Tree;

namespace Unity.PlasticSCM.Editor.UI.UIElements.DataGrid
{
    internal static class PlasticTableColumnSettings
    {
        internal static Dictionary<string, float> Load(
            string configFile,
            string serializationName,
            PlasticTableColumn[] columns,
            Columns uiColumns,
            SortColumnDescriptions sortColumnDescriptions,
            string legacySettingsName,
            IList<string> legacyColumnNamesByIndex,
            string defaultSortColumnName,
            bool bDefaultAscendingSort)
        {
            List<string> columnNames = GetColumnNameKeys(columns);
            IList<string> legacyColumnNames = legacyColumnNamesByIndex ?? new string[0];

            RestoreColumnVisibilities(
                uiColumns,
                configFile,
                serializationName,
                columnNames,
                legacySettingsName,
                legacyColumnNames);

            RestoreSortColumn(
                uiColumns,
                sortColumnDescriptions,
                configFile,
                serializationName,
                columnNames,
                legacySettingsName,
                legacyColumnNames,
                defaultSortColumnName,
                bDefaultAscendingSort);

            return BuildColumnWeights(
                columns,
                LoadColumnWidths(
                    configFile,
                    serializationName,
                    columnNames,
                    legacySettingsName,
                    legacyColumnNames));
        }

        internal static void Save(
            string configFile,
            string serializationName,
            IReadOnlyDictionary<string, float> columnWeights,
            Columns uiColumns,
            IEnumerable<SortColumnDescription> sortedColumns,
            string defaultSortColumnName)
        {
            if (serializationName == null)
                return;

            bool bSortAscending;
            string sortColumnName = GetSortColumnToSave(
                sortedColumns, defaultSortColumnName, out bSortAscending);

            TreeColumnsSettings.Save(
                configFile,
                serializationName,
                ToSavedColumnWidths(columnWeights),
                GetColumnVisibilities(uiColumns),
                sortColumnName,
                bSortAscending);
        }

        static List<string> GetColumnNameKeys(PlasticTableColumn[] columns)
        {
            List<string> result = new List<string>();

            foreach (PlasticTableColumn column in columns)
                result.Add(column.NameKey);

            return result;
        }

        static void RestoreColumnVisibilities(
            Columns uiColumns,
            string configFile,
            string serializationName,
            List<string> columnNames,
            string legacySettingsName,
            IList<string> legacyColumnNames)
        {
            Dictionary<string, bool> savedVisibilities = serializationName == null ?
                new Dictionary<string, bool>() :
                TreeColumnsSettings.LoadColumnVisibilities(
                    configFile, serializationName, columnNames);

            if (savedVisibilities.Count == 0)
            {
                savedVisibilities = LoadLegacyColumnVisibilities(
                    columnNames, legacySettingsName, legacyColumnNames);
            }

            for (int i = 0; i < uiColumns.Count; i++)
            {
                if (!uiColumns[i].optional)
                    continue;

                bool bIsVisible;

                if (savedVisibilities.TryGetValue(uiColumns[i].name, out bIsVisible))
                    uiColumns[i].visible = bIsVisible;
            }
        }

        static void RestoreSortColumn(
            Columns uiColumns,
            SortColumnDescriptions sortColumnDescriptions,
            string configFile,
            string serializationName,
            List<string> columnNames,
            string legacySettingsName,
            IList<string> legacyColumnNames,
            string defaultSortColumnName,
            bool bDefaultAscendingSort)
        {
            if (defaultSortColumnName == null)
                return;

            string sortColumnName = null;
            bool bSortAscending = bDefaultAscendingSort;

            bool bIsSortColumnLoaded = serializationName != null &&
                TreeColumnsSettings.TryLoadSortColumn(
                configFile,
                serializationName,
                columnNames,
                out sortColumnName,
                out bSortAscending);

            if (!bIsSortColumnLoaded && legacySettingsName != null)
            {
                bIsSortColumnLoaded = TreeHeaderSettings.TryLoadLegacySortColumn(
                    legacySettingsName,
                    legacyColumnNames,
                    out sortColumnName,
                    out bSortAscending);
            }

            if (!bIsSortColumnLoaded || !IsVisibleSortableColumn(uiColumns, sortColumnName))
            {
                sortColumnName = defaultSortColumnName;
                bSortAscending = bDefaultAscendingSort;
            }

            sortColumnDescriptions.Add(new SortColumnDescription()
            {
                columnName = sortColumnName,
                direction = bSortAscending ? SortDirection.Ascending : SortDirection.Descending
            });
        }

        static string GetSortColumnToSave(
            IEnumerable<SortColumnDescription> sortedColumns,
            string defaultSortColumnName,
            out bool bSortAscending)
        {
            bSortAscending = true;

            if (defaultSortColumnName == null)
                return null;

            foreach (SortColumnDescription description in sortedColumns)
            {
                bSortAscending = description.direction == SortDirection.Ascending;
                return description.column.name;
            }

            return null;
        }

        static Dictionary<string, bool> LoadLegacyColumnVisibilities(
            List<string> columnNames,
            string legacySettingsName,
            IList<string> legacyColumnNames)
        {
            Dictionary<string, bool> result = new Dictionary<string, bool>();

            if (legacySettingsName == null)
                return result;

            List<string> legacyVisibleColumns = TreeHeaderSettings.LoadLegacyVisibleColumnNames(
                legacySettingsName, legacyColumnNames);

            if (legacyVisibleColumns == null)
                return result;

            foreach (string columnName in columnNames)
            {
                if (!legacyColumnNames.Contains(columnName))
                    continue;

                result[columnName] = legacyVisibleColumns.Contains(columnName);
            }

            return result;
        }

        static Dictionary<string, float> LoadColumnWidths(
            string configFile,
            string serializationName,
            List<string> columnNames,
            string legacySettingsName,
            IList<string> legacyColumnNames)
        {
            Dictionary<string, int> savedWidths = serializationName == null ?
                new Dictionary<string, int>() :
                TreeColumnsSettings.LoadColumnWidths(configFile, serializationName, columnNames);

            if (savedWidths.Count > 0)
            {
                Dictionary<string, float> result = new Dictionary<string, float>();

                foreach (KeyValuePair<string, int> savedWidth in savedWidths)
                    result[savedWidth.Key] = savedWidth.Value;

                return result;
            }

            if (legacySettingsName == null)
                return null;

            return TreeHeaderSettings.LoadLegacyColumnWidths(
                legacySettingsName, legacyColumnNames);
        }

        static Dictionary<string, float> BuildColumnWeights(
            PlasticTableColumn[] columns,
            Dictionary<string, float> savedColumnWeights)
        {
            Dictionary<string, float> result = new Dictionary<string, float>();

            foreach (PlasticTableColumn column in columns)
            {
                if (column.DefaultWidth == PlasticTableColumn.COLUMN_WIDTH_STAR)
                    continue;

                float savedWeight;

                if (savedColumnWeights != null &&
                    savedColumnWeights.TryGetValue(column.NameKey, out savedWeight) &&
                    savedWeight > 0 &&
                    !float.IsInfinity(savedWeight))
                {
                    result.Add(column.NameKey, savedWeight);
                    continue;
                }

                result.Add(column.NameKey, column.DefaultWidth);
            }

            return result;
        }

        static bool IsVisibleSortableColumn(Columns uiColumns, string columnName)
        {
            Column column = uiColumns[columnName];

            return column != null && column.visible && column.sortable;
        }

        static Dictionary<string, int> ToSavedColumnWidths(
            IReadOnlyDictionary<string, float> weights)
        {
            Dictionary<string, int> result = new Dictionary<string, int>();

            foreach (KeyValuePair<string, float> weight in weights)
                result[weight.Key] = Math.Max(1, (int)Math.Round(weight.Value));

            return result;
        }

        static Dictionary<string, bool> GetColumnVisibilities(Columns uiColumns)
        {
            Dictionary<string, bool> result = new Dictionary<string, bool>();

            foreach (Column column in uiColumns)
            {
                if (!column.optional)
                    continue;

                result[column.name] = column.visible;
            }

            return result;
        }
    }
}
