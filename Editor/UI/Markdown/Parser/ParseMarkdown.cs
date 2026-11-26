using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Unity.PlasticSCM.Editor.UI.Markdown.Parser
{
    internal static class ParseMarkdown
    {
        internal static List<MarkdownBlock> Blocks(string value)
        {
            List<MarkdownBlock> result = new List<MarkdownBlock>();

            if (string.IsNullOrEmpty(value))
                return result;

            string[] lines = value.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');

            int index = 0;
            while (index < lines.Length)
                index = AddBlockAt(lines, index, result);

            return result;
        }

        static int AddBlockAt(string[] lines, int index, List<MarkdownBlock> blocks)
        {
            string line = lines[index];

            if (string.IsNullOrWhiteSpace(line))
                return index + 1;

            if (mIndentedCodeRegex.IsMatch(line) && !ParseMarkdownList.IsInsideItem(lines, index))
                return AddIndentedCodeBlock(lines, index, blocks);

            if (ParseMarkdownLine.IsFence(line))
                return AddCodeBlock(lines, index + 1, blocks);

            if (ParseMarkdownLine.IsRule(line))
            {
                blocks.Add(new MarkdownBlock(ParseMarkdownLine.GetRuleType(line)));
                return index + 1;
            }

            Match heading = ParseMarkdownLine.MatchHeading(line);
            if (heading.Success)
            {
                blocks.Add(new MarkdownBlock(
                    MarkdownBlock.BlockType.Heading,
                    heading.Groups[1].Value.Length,
                    0,
                    0,
                    ParseMarkdownText.Inlines(heading.Groups[2].Value.Trim())));
                return index + 1;
            }

            if (ParseMarkdownLine.StartsListItem(line))
                return ParseMarkdownList.AddBlocks(lines, index, blocks);

            if (ParseMarkdownLine.MatchQuote(line).Success)
                return AddQuote(lines, index, blocks);

            if (ParseMarkdownTable.Starts(lines, index))
                return ParseMarkdownTable.AddBlock(lines, index, blocks);

            return AddParagraph(lines, index, blocks);
        }

        static int AddCodeBlock(string[] lines, int index, List<MarkdownBlock> blocks)
        {
            List<string> codeLines = new List<string>();

            while (index < lines.Length && !ParseMarkdownLine.IsFence(lines[index]))
            {
                codeLines.Add(lines[index]);
                index++;
            }

            blocks.Add(new MarkdownBlock(
                MarkdownBlock.BlockType.Code,
                0,
                0,
                0,
                BuildTextInlines(string.Join("\n", codeLines))));

            return index + 1;
        }

        static int AddIndentedCodeBlock(string[] lines, int index, List<MarkdownBlock> blocks)
        {
            List<string> codeLines = new List<string>();

            while (index < lines.Length)
            {
                if (string.IsNullOrWhiteSpace(lines[index]))
                {
                    codeLines.Add(string.Empty);
                    index++;
                    continue;
                }

                Match code = mIndentedCodeRegex.Match(lines[index]);
                if (!code.Success)
                    break;

                codeLines.Add(code.Groups[1].Value);
                index++;
            }

            while (codeLines[codeLines.Count - 1].Length == 0)
                codeLines.RemoveAt(codeLines.Count - 1);

            blocks.Add(new MarkdownBlock(
                MarkdownBlock.BlockType.Code,
                0,
                0,
                0,
                BuildTextInlines(string.Join("\n", codeLines))));

            return index;
        }

        static int AddQuote(string[] lines, int index, List<MarkdownBlock> blocks)
        {
            List<string> texts = new List<string>();

            while (index < lines.Length)
            {
                Match quote = ParseMarkdownLine.MatchQuote(lines[index]);
                if (!quote.Success)
                    break;

                string text = quote.Groups[1].Value;
                if (!string.IsNullOrWhiteSpace(text))
                    texts.Add(text);

                index++;
            }

            blocks.Add(new MarkdownBlock(
                MarkdownBlock.BlockType.Quote,
                0,
                0,
                0,
                ParseMarkdownText.Inlines(ParseMarkdownLine.Join(texts))));

            return index;
        }

        static int AddParagraph(string[] lines, int index, List<MarkdownBlock> blocks)
        {
            List<string> texts = new List<string>();

            while (index < lines.Length
                && ParseMarkdownLine.IsParagraph(lines[index])
                && !ParseMarkdownTable.Starts(lines, index))
            {
                texts.Add(lines[index]);
                index++;

                int headingLevel;
                if (index < lines.Length
                    && TryGetSetextHeadingLevel(lines[index], out headingLevel))
                {
                    // As in Desktop, only the line above the underline is the heading.
                    string headingText = texts[texts.Count - 1];
                    texts.RemoveAt(texts.Count - 1);

                    if (texts.Count > 0)
                        blocks.Add(BuildParagraph(texts));

                    blocks.Add(new MarkdownBlock(
                        MarkdownBlock.BlockType.Heading,
                        headingLevel,
                        0,
                        0,
                        ParseMarkdownText.Inlines(headingText.Trim())));
                    return index + 1;
                }
            }

            blocks.Add(BuildParagraph(texts));

            return index;
        }

        static MarkdownBlock BuildParagraph(List<string> texts)
        {
            return new MarkdownBlock(
                MarkdownBlock.BlockType.Paragraph,
                0,
                0,
                0,
                ParseMarkdownText.Inlines(ParseMarkdownLine.Join(texts)));
        }

        static bool TryGetSetextHeadingLevel(string line, out int level)
        {
            level = 0;

            Match underline = mSetextUnderlineRegex.Match(line);
            if (!underline.Success)
                return false;

            level = underline.Groups[1].Value[0] == '=' ? 1 : 2;
            return true;
        }

        static List<MarkdownInline> BuildTextInlines(string text)
        {
            List<MarkdownInline> result = new List<MarkdownInline>();
            result.Add(new MarkdownInline(MarkdownInline.InlineType.Text, text, null));
            return result;
        }

        static readonly Regex mIndentedCodeRegex = new Regex(
            @"^(?: {4}|\t)(.*)$", RegexOptions.Compiled);
        static readonly Regex mSetextUnderlineRegex = new Regex(
            @"^(=+|-+)[ \t]*$", RegexOptions.Compiled);
    }
}
