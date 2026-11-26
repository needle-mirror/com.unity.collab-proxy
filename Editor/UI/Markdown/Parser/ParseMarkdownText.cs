using System;
using System.Collections.Generic;
using System.Text;

namespace Unity.PlasticSCM.Editor.UI.Markdown.Parser
{
    internal static class ParseMarkdownText
    {
        internal static List<MarkdownInline> Inlines(string text)
        {
            List<MarkdownInline> result = new List<MarkdownInline>();
            StringBuilder pendingText = new StringBuilder();

            int index = 0;
            while (index < text.Length)
            {
                MarkdownInline inline;
                int end;
                if (TryParseInlineAt(text, index, out inline, out end))
                {
                    AddPendingText(pendingText, result);
                    result.Add(inline);
                    index = end;
                    continue;
                }

                pendingText.Append(text[index]);
                index++;
            }

            AddPendingText(pendingText, result);
            return result;
        }

        static bool TryParseInlineAt(string text, int index, out MarkdownInline inline, out int end)
        {
            switch (text[index])
            {
                case '`':
                    return TryParseInlineCode(text, index, out inline, out end);
                case '*':
                case '_':
                    return TryParseEmphasis(text, index, out inline, out end);
                case '~':
                    return TryParseStrikethrough(text, index, out inline, out end);
                case '[':
                    return TryParseLink(text, index, out inline, out end);
                default:
                    inline = null;
                    end = index;
                    return false;
            }
        }

        static bool TryParseInlineCode(
            string text,
            int index,
            out MarkdownInline inline,
            out int end)
        {
            inline = null;
            end = index;

            int close = text.IndexOf('`', index + 1);
            if (close <= index + 1)
                return false;

            // A line ending inside a code span is a space, not a hard break (CommonMark).
            inline = new MarkdownInline(
                MarkdownInline.InlineType.Code,
                text.Substring(index + 1, close - index - 1).Replace('\n', ' '),
                null);
            end = close + 1;
            return true;
        }

        static bool TryParseEmphasis(string text, int index, out MarkdownInline inline, out int end)
        {
            inline = null;
            end = index;

            char marker = text[index];
            bool bIsUnderscore = marker == '_';

            if (bIsUnderscore && index > 0 && char.IsLetterOrDigit(text[index - 1]))
                return false;

            bool bHasThreeMarkers = index + 2 < text.Length
                && text[index + 1] == marker
                && text[index + 2] == marker;

            if (bHasThreeMarkers && TryParseDelimited(
                    text,
                    index,
                    3,
                    MarkdownInline.InlineType.BoldItalic,
                    out inline,
                    out end))
            {
                return true;
            }

            bool bIsBold = index + 1 < text.Length && text[index + 1] == marker;

            return TryParseDelimited(
                text,
                index,
                bIsBold ? 2 : 1,
                bIsBold ? MarkdownInline.InlineType.Bold : MarkdownInline.InlineType.Italic,
                out inline,
                out end);
        }

        static bool TryParseStrikethrough(
            string text,
            int index,
            out MarkdownInline inline,
            out int end)
        {
            inline = null;
            end = index;

            bool bHasTwoMarkers = index + 1 < text.Length && text[index + 1] == '~';
            if (!bHasTwoMarkers)
                return false;

            return TryParseDelimited(
                text,
                index,
                2,
                MarkdownInline.InlineType.Strikethrough,
                out inline,
                out end);
        }

        static bool TryParseDelimited(
            string text,
            int index,
            int markerCount,
            MarkdownInline.InlineType type,
            out MarkdownInline inline,
            out int end)
        {
            inline = null;
            end = index;

            char marker = text[index];
            bool bIsUnderscore = marker == '_';

            string delimiter = new string(marker, markerCount);
            int contentStart = index + delimiter.Length;

            int close = FindEmphasisClose(text, delimiter, contentStart);
            if (close <= contentStart)
                return false;

            string content = text.Substring(contentStart, close - contentStart);
            if (char.IsWhiteSpace(content[0]) || char.IsWhiteSpace(content[content.Length - 1]))
                return false;

            int closeEnd = close + delimiter.Length;
            if (bIsUnderscore && closeEnd < text.Length && char.IsLetterOrDigit(text[closeEnd]))
                return false;

            inline = new MarkdownInline(type, content, null);
            end = closeEnd;
            return true;
        }

        static int FindEmphasisClose(string text, string delimiter, int contentStart)
        {
            int close = text.IndexOf(delimiter, contentStart, StringComparison.Ordinal);

            while (close != -1 && IsInsideInlineCode(text, contentStart, close))
                close = text.IndexOf(delimiter, close + 1, StringComparison.Ordinal);

            return close;
        }

        static bool IsInsideInlineCode(string text, int start, int position)
        {
            int backticks = 0;

            for (int i = start; i < position; i++)
            {
                if (text[i] == '`')
                    backticks++;
            }

            return backticks % 2 == 1 && text.IndexOf('`', position + 1) != -1;
        }

        static bool TryParseLink(string text, int index, out MarkdownInline inline, out int end)
        {
            inline = null;
            end = index;

            int closeBracket = text.IndexOf(']', index + 1);
            if (closeBracket <= index + 1)
                return false;

            int openParen = closeBracket + 1;
            if (openParen >= text.Length || text[openParen] != '(')
                return false;

            int closeParen = text.IndexOf(')', openParen + 1);
            if (closeParen <= openParen + 1)
                return false;

            inline = new MarkdownInline(
                MarkdownInline.InlineType.Link,
                text.Substring(index + 1, closeBracket - index - 1),
                text.Substring(openParen + 1, closeParen - openParen - 1).Trim());
            end = closeParen + 1;
            return true;
        }

        static void AddPendingText(StringBuilder pendingText, List<MarkdownInline> inlines)
        {
            if (pendingText.Length == 0)
                return;

            inlines.Add(new MarkdownInline(
                MarkdownInline.InlineType.Text, pendingText.ToString(), null));
            pendingText.Clear();
        }
    }
}
