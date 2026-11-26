using System.Collections.Generic;

namespace Unity.PlasticSCM.Editor.UI.Markdown
{
    internal class MarkdownBlock
    {
        internal enum BlockType
        {
            Heading,
            Paragraph,
            BulletItem,
            NumberedItem,
            ItemParagraph,
            Quote,
            Code,
            Rule,
            Table
        }

        internal enum RuleType
        {
            Single,
            TwoLines,
            Bold,
            BoldWithSingle
        }

        internal BlockType Type { get; }
        internal int HeadingLevel { get; }
        internal int Number { get; }
        internal int NestLevel { get; }
        internal IList<MarkdownInline> Inlines { get; }
        internal MarkdownTable Table { get; }
        internal RuleType Rule { get; }

        internal MarkdownBlock(
            BlockType type,
            int headingLevel,
            int number,
            int nestLevel,
            IList<MarkdownInline> inlines)
        {
            Type = type;
            HeadingLevel = headingLevel;
            Number = number;
            NestLevel = nestLevel;
            Inlines = inlines;
        }

        internal MarkdownBlock(MarkdownTable table)
            : this(BlockType.Table, 0, 0, 0, new List<MarkdownInline>())
        {
            Table = table;
        }

        internal MarkdownBlock(RuleType rule)
            : this(BlockType.Rule, 0, 0, 0, new List<MarkdownInline>())
        {
            Rule = rule;
        }
    }
}
