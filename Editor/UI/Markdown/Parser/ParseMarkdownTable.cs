using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace Unity.PlasticSCM.Editor.UI.Markdown.Parser
{
    internal static class ParseMarkdownTable
    {
        internal static int AddBlock(string[] lines, int index, List<MarkdownBlock> blocks)
        {
            List<MarkdownTable.ColumnAlignment> alignments =
                new List<MarkdownTable.ColumnAlignment>();

            foreach (string delimiter in SplitRow(lines[index + 1]))
                alignments.Add(GetColumnAlignment(delimiter));

            List<IList<IList<MarkdownInline>>> rows = new List<IList<IList<MarkdownInline>>>();
            rows.Add(ParseCells(lines[index], alignments.Count));
            index += 2;

            while (index < lines.Length && IsBodyRow(lines[index]))
            {
                rows.Add(ParseCells(lines[index], alignments.Count));
                index++;
            }

            blocks.Add(new MarkdownBlock(new MarkdownTable(alignments, rows)));
            return index;
        }

        internal static bool Starts(string[] lines, int index)
        {
            // As in Desktop, a table needs at least one body row.
            if (index + 2 >= lines.Length)
                return false;

            string header = lines[index];
            string delimiter = lines[index + 1];

            return IsRow(header)
                && delimiter.Contains(CELL_SEPARATOR)
                && mDelimiterRegex.IsMatch(delimiter)
                && SplitRow(header).Count == SplitRow(delimiter).Count
                && IsBodyRow(lines[index + 2]);
        }

        static bool IsRow(string line)
        {
            return !string.IsNullOrWhiteSpace(line) && line.Contains(CELL_SEPARATOR);
        }

        static bool IsBodyRow(string line)
        {
            return ParseMarkdownLine.IsParagraph(line) && line.Contains(CELL_SEPARATOR);
        }

        static List<IList<MarkdownInline>> ParseCells(string line, int columnCount)
        {
            List<string> cells = SplitRow(line);

            List<IList<MarkdownInline>> result = new List<IList<MarkdownInline>>();

            for (int column = 0; column < columnCount; column++)
            {
                result.Add(column < cells.Count
                    ? ParseMarkdownText.Inlines(cells[column])
                    : new List<MarkdownInline>());
            }

            return result;
        }

        static List<string> SplitRow(string line)
        {
            string row = line.Trim();

            if (row.StartsWith(CELL_SEPARATOR))
                row = row.Substring(CELL_SEPARATOR.Length);

            if (row.EndsWith(CELL_SEPARATOR) && !row.EndsWith(ESCAPED_CELL_SEPARATOR))
                row = row.Substring(0, row.Length - CELL_SEPARATOR.Length);

            List<string> result = new List<string>();
            StringBuilder cell = new StringBuilder();

            int index = 0;
            while (index < row.Length)
            {
                if (IsAt(row, index, ESCAPED_CELL_SEPARATOR))
                {
                    cell.Append(CELL_SEPARATOR);
                    index += ESCAPED_CELL_SEPARATOR.Length;
                    continue;
                }

                if (IsAt(row, index, CELL_SEPARATOR))
                {
                    result.Add(cell.ToString().Trim());
                    cell.Clear();
                    index += CELL_SEPARATOR.Length;
                    continue;
                }

                cell.Append(row[index]);
                index++;
            }

            result.Add(cell.ToString().Trim());
            return result;
        }

        static bool IsAt(string text, int index, string value)
        {
            return string.CompareOrdinal(text, index, value, 0, value.Length) == 0;
        }

        static MarkdownTable.ColumnAlignment GetColumnAlignment(string delimiter)
        {
            bool bIsLeft = delimiter.StartsWith(":");
            bool bIsRight = delimiter.EndsWith(":");

            if (bIsLeft && bIsRight)
                return MarkdownTable.ColumnAlignment.Center;

            if (bIsLeft)
                return MarkdownTable.ColumnAlignment.Left;

            if (bIsRight)
                return MarkdownTable.ColumnAlignment.Right;

            return MarkdownTable.ColumnAlignment.None;
        }

        const string CELL_SEPARATOR = "|";
        const string ESCAPED_CELL_SEPARATOR = "\\|";

        static readonly Regex mDelimiterRegex = new Regex(
            @"^\s{0,3}\|?\s*:?-+:?\s*(\|\s*:?-+:?\s*)*\|?\s*$", RegexOptions.Compiled);
    }
}
