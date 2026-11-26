using UnityEngine.UIElements;

using PlasticGui;

namespace Unity.PlasticSCM.Editor.UI.UIElements.DataGrid
{
    internal static class PlasticTableColumnBuilder
    {
        internal static Column Build(
            PlasticTableColumn column,
            bool bIsOptional,
            bool bIsSortable)
        {
            Column result = new Column()
            {
                name = column.NameKey,
                title = column.Content as string ?? column.Name,
                visible = column.IsVisible,
                sortable = bIsSortable,
                optional = bIsOptional
            };

            if (column.DefaultWidth == PlasticTableColumn.COLUMN_WIDTH_STAR)
                result.stretchable = true;
            else
                result.width = column.DefaultWidth;

            if (column.MinWidth > 0)
                result.minWidth = column.MinWidth;

            return result;
        }
    }
}
