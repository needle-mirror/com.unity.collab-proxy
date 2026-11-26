using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace Unity.PlasticSCM.Editor.UI.Markdown.Parser
{
    internal static class ParseMarkdownLine
    {
        internal static bool IsParagraph(string line)
        {
            return !string.IsNullOrWhiteSpace(line)
                && !IsFence(line)
                && !IsRule(line)
                && !mHeadingRegex.IsMatch(line)
                && !StartsListItem(line)
                && !mQuoteRegex.IsMatch(line);
        }

        internal static bool IsFence(string line)
        {
            return mFenceRegex.IsMatch(line);
        }

        internal static bool IsRule(string line)
        {
            return mRuleRegex.IsMatch(line);
        }

        internal static MarkdownBlock.RuleType GetRuleType(string line)
        {
            switch (mRuleRegex.Match(line).Groups[1].Value[0])
            {
                case '=':
                    return MarkdownBlock.RuleType.TwoLines;
                case '*':
                    return MarkdownBlock.RuleType.Bold;
                case '_':
                    return MarkdownBlock.RuleType.BoldWithSingle;
                default:
                    return MarkdownBlock.RuleType.Single;
            }
        }

        internal static Match MatchHeading(string line)
        {
            return mHeadingRegex.Match(line);
        }

        internal static Match MatchQuote(string line)
        {
            return mQuoteRegex.Match(line);
        }

        internal static bool StartsListItem(string line)
        {
            Match item = MatchListItem(line);

            return item.Success
                && GetIndentWidth(item.Groups["indent"].Value) <= MAX_BLOCK_INDENT;
        }

        internal static Match MatchListItem(string line)
        {
            Match bullet = mBulletItemRegex.Match(line);
            if (bullet.Success)
                return bullet;

            return mNumberedItemRegex.Match(line);
        }

        internal static int GetIndentWidth(string indent)
        {
            return indent.Replace("\t", TAB_AS_SPACES).Length;
        }

        internal static string Join(List<string> lines)
        {
            StringBuilder result = new StringBuilder();

            for (int i = 0; i < lines.Count; i++)
            {
                if (i > 0)
                    result.Append(lines[i - 1].EndsWith(HARD_BREAK_MARKER) ? '\n' : ' ');

                result.Append(lines[i].Trim());
            }

            return result.ToString();
        }

        const string HARD_BREAK_MARKER = "  ";
        const string TAB_AS_SPACES = "    ";
        const int MAX_BLOCK_INDENT = 3;

        static readonly Regex mFenceRegex = new Regex(
            @"^\s{0,3}```", RegexOptions.Compiled);
        static readonly Regex mRuleRegex = new Regex(
            @"^ {0,3}([\-\*_=])( {0,2}\1){2,} *$", RegexOptions.Compiled);
        static readonly Regex mHeadingRegex = new Regex(
            @"^\s{0,3}(#{1,6})\s+(.*)$", RegexOptions.Compiled);
        static readonly Regex mBulletItemRegex = new Regex(
            @"^(?<indent>[ \t]*)[\*\-\+]\s+(?<text>.*)$", RegexOptions.Compiled);
        static readonly Regex mNumberedItemRegex = new Regex(
            @"^(?<indent>[ \t]*)(?<number>[0-9]{1,9})\.\s+(?<text>.*)$", RegexOptions.Compiled);
        static readonly Regex mQuoteRegex = new Regex(
            @"^\s{0,3}>\s?(.*)$", RegexOptions.Compiled);
    }
}
