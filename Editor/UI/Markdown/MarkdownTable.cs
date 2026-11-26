using System.Collections.Generic;

namespace Unity.PlasticSCM.Editor.UI.Markdown
{
    internal class MarkdownTable
    {
        internal enum ColumnAlignment
        {
            None,
            Left,
            Center,
            Right
        }

        internal int RowCount => mRows.Count;
        internal int ColumnCount => mAlignments.Count;

        internal MarkdownTable(
            IList<ColumnAlignment> alignments,
            IList<IList<IList<MarkdownInline>>> rows)
        {
            mAlignments = alignments;
            mRows = rows;
        }

        internal IList<MarkdownInline> GetCell(int row, int column)
        {
            return mRows[row][column];
        }

        internal ColumnAlignment GetAlignment(int column)
        {
            return mAlignments[column];
        }

        readonly IList<ColumnAlignment> mAlignments;
        readonly IList<IList<IList<MarkdownInline>>> mRows;

        internal const int HEADER_ROW = 0;
    }
}
