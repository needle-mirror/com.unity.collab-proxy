using System;
using System.Collections.Generic;

using Codice.CM.Common;
using PlasticGui;
using Unity.PlasticSCM.Editor.UI.Avatar;

using PlasticTableCell = Unity.PlasticSCM.Editor.UI.UIElements.DataGrid.PlasticTableCell;

namespace Unity.PlasticSCM.Editor.Inspector.Properties.Branch
{
    internal static class ChangesetTableDefinition
    {
        internal const string COMMENT_COLUMN_NAME = "comment";

        internal static PlasticTableColumn[] BuildColumns()
        {
            return new PlasticTableColumn[]
            {
                new PlasticTableColumn(
                    PlasticLocalization.Name.CommentColumn.GetString(),
                    COMMENT_COLUMN_NAME,
                    PlasticTableColumn.COLUMN_WIDTH_STAR,
                    PlasticTableColumn.Render.IconAndText)
            };
        }

        internal static Func<string, ChangesetInfo, PlasticTableCell> BuildCellRenderFunction(
            Func<SEID, string> resolveUserName,
            Action avatarLoadedAction)
        {
            return (string columnName, ChangesetInfo changeset) =>
            {
                string userName = resolveUserName(changeset.Owner);

                return new PlasticTableCell()
                {
                    MainText = CommentFormatter.GetFormattedComment(changeset.Comment),
                    Icon = GetAvatar.ForEmail(userName, avatarLoadedAction),
                    IconTooltip = userName
                };
            };
        }

        internal static Func<string, IList<ChangesetInfo>, IList<ChangesetInfo>>
            BuildFilterFunction()
        {
            return new TableFilter<ChangesetInfo>(
                PlasticTableColumn.GetColumnNames(BuildColumns()),
                (columnName, changeset) => CommentFormatter.GetFormattedComment(changeset.Comment))
                .Filter;
        }

        internal static string GetRowKey(ChangesetInfo changeset)
        {
            return changeset.GUID.ToString();
        }
    }
}
