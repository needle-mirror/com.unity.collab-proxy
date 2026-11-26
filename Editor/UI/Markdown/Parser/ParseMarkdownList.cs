using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Unity.PlasticSCM.Editor.UI.Markdown.Parser
{
    internal static class ParseMarkdownList
    {
        internal static int AddBlocks(string[] lines, int index, List<MarkdownBlock> blocks)
        {
            List<int> indents = new List<int>();

            while (index < lines.Length)
            {
                if (string.IsNullOrWhiteSpace(lines[index]))
                {
                    int next = GetNextNonBlankLine(lines, index);
                    if (next == lines.Length)
                        return index;

                    if (IsItem(lines[next]))
                    {
                        index = next;
                        continue;
                    }

                    if (!ParseMarkdownLine.IsParagraph(lines[next]))
                        return index;

                    // After a blank line, an indented paragraph stays in the item it is
                    // indented under, as in Desktop.
                    int paragraphNestLevel = GetParagraphNestLevel(indents, lines[next]);
                    if (paragraphNestLevel < 0)
                        return index;

                    index = AddItemParagraph(lines, next, paragraphNestLevel, blocks);
                    continue;
                }

                if (ParseMarkdownLine.IsRule(lines[index]))
                    return index;

                Match item = ParseMarkdownLine.MatchListItem(lines[index]);
                if (!item.Success)
                    return index;

                index++;

                int indent = ParseMarkdownLine.GetIndentWidth(item.Groups["indent"].Value);

                List<string> texts = new List<string>();
                texts.Add(item.Groups["text"].Value);

                while (index < lines.Length && IsItemContinuation(lines[index]))
                {
                    texts.Add(lines[index]);
                    index++;
                }

                blocks.Add(BuildItem(item, GetNestLevel(indents, indent), texts));
            }

            return index;
        }

        internal static bool IsInsideItem(string[] lines, int index)
        {
            for (int i = index - 1; i >= 0; i--)
            {
                string line = lines[i];

                if (string.IsNullOrWhiteSpace(line))
                    continue;

                string indent = line.Substring(0, line.Length - line.TrimStart().Length);

                if (ParseMarkdownLine.GetIndentWidth(indent) < MIN_NEST_INDENT)
                    return IsItem(line);
            }

            return false;
        }

        static MarkdownBlock BuildItem(Match item, int nestLevel, List<string> texts)
        {
            Group number = item.Groups["number"];

            return new MarkdownBlock(
                number.Success
                    ? MarkdownBlock.BlockType.NumberedItem
                    : MarkdownBlock.BlockType.BulletItem,
                0,
                number.Success ? int.Parse(number.Value) : 0,
                nestLevel,
                ParseMarkdownText.Inlines(ParseMarkdownLine.Join(texts)));
        }

        static int AddItemParagraph(
            string[] lines,
            int index,
            int nestLevel,
            List<MarkdownBlock> blocks)
        {
            List<string> texts = new List<string>();
            texts.Add(lines[index]);
            index++;

            while (index < lines.Length && IsItemContinuation(lines[index]))
            {
                texts.Add(lines[index]);
                index++;
            }

            blocks.Add(new MarkdownBlock(
                MarkdownBlock.BlockType.ItemParagraph,
                0,
                0,
                nestLevel,
                ParseMarkdownText.Inlines(ParseMarkdownLine.Join(texts))));

            return index;
        }

        static int GetParagraphNestLevel(List<int> indents, string line)
        {
            string indent = line.Substring(0, line.Length - line.TrimStart().Length);
            int indentWidth = ParseMarkdownLine.GetIndentWidth(indent);

            for (int nestLevel = indents.Count - 1; nestLevel >= 0; nestLevel--)
            {
                if (indentWidth >= indents[nestLevel] + MIN_NEST_INDENT)
                    return nestLevel;
            }

            return -1;
        }

        static bool IsItemContinuation(string line)
        {
            return !IsItem(line) && ParseMarkdownLine.IsParagraph(line);
        }

        static int GetNestLevel(List<int> indents, int indent)
        {
            while (indents.Count > 0 && indent < indents[indents.Count - 1])
                indents.RemoveAt(indents.Count - 1);

            if (indents.Count == 0 || indent >= indents[indents.Count - 1] + MIN_NEST_INDENT)
                indents.Add(indent);

            return indents.Count - 1;
        }

        static int GetNextNonBlankLine(string[] lines, int index)
        {
            while (index < lines.Length && string.IsNullOrWhiteSpace(lines[index]))
                index++;

            return index;
        }

        static bool IsItem(string line)
        {
            return ParseMarkdownLine.MatchListItem(line).Success;
        }

        const int MIN_NEST_INDENT = 2;
    }
}
