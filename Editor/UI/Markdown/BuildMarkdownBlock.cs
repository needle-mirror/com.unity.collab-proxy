using System.Collections.Generic;
using System.Text;

using UnityEngine;
using UnityEngine.UIElements;

namespace Unity.PlasticSCM.Editor.UI.Markdown
{
    internal static class BuildMarkdownBlock
    {
        internal static VisualElement Element(MarkdownBlock block, List<string> linkUrls)
        {
            switch (block.Type)
            {
                case MarkdownBlock.BlockType.Heading:
                    return BuildHeading(block, linkUrls);
                case MarkdownBlock.BlockType.BulletItem:
                case MarkdownBlock.BlockType.NumberedItem:
                    return BuildListItem(block, linkUrls);
                case MarkdownBlock.BlockType.ItemParagraph:
                    return BuildItemParagraph(block, linkUrls);
                case MarkdownBlock.BlockType.Quote:
                    return BuildQuote(block, linkUrls);
                case MarkdownBlock.BlockType.Code:
                    return BuildCodeBlock(block);
                case MarkdownBlock.BlockType.Rule:
                    return BuildRule(block.Rule);
                case MarkdownBlock.BlockType.Table:
                    return BuildTable(block.Table, linkUrls);
                default:
                    return BuildLabel(
                        RichText(block.Inlines, linkUrls), bIsRichText: true, BODY_FONT_SIZE);
            }
        }

        static int GetFontSize(MarkdownBlock block)
        {
            if (block.Type != MarkdownBlock.BlockType.Heading)
                return BODY_FONT_SIZE;

            return HEADING_FONT_SIZES[block.HeadingLevel - 1];
        }

        static float GetListIndent(MarkdownBlock block)
        {
            return LIST_INDENT + block.NestLevel * LIST_MARKER_WIDTH;
        }

        static bool IsBold(MarkdownBlock block)
        {
            return block.Type == MarkdownBlock.BlockType.Heading
                && block.HeadingLevel >= FIRST_BOLD_HEADING_LEVEL;
        }

        static string RichText(IList<MarkdownInline> inlines, List<string> linkUrls)
        {
            StringBuilder result = new StringBuilder();

            foreach (MarkdownInline inline in inlines)
                AppendInline(inline, linkUrls, result);

            return result.ToString();
        }

        static string GetMarker(MarkdownBlock block)
        {
            if (block.Type == MarkdownBlock.BlockType.NumberedItem)
                return block.Number + ".";

            return BULLET_MARKER;
        }

        static VisualElement BuildHeading(MarkdownBlock block, List<string> linkUrls)
        {
            Label result = BuildLabel(
                RichText(block.Inlines, linkUrls), bIsRichText: true, GetFontSize(block));

            if (IsBold(block))
                result.style.unityFontStyleAndWeight = FontStyle.Bold;

            if (block.HeadingLevel >= FIRST_SECONDARY_HEADING_LEVEL)
                result.style.color = UnityStyles.Colors.SecondaryLabel;

            return result;
        }

        static VisualElement BuildListItem(MarkdownBlock block, List<string> linkUrls)
        {
            Label marker = BuildLabel(GetMarker(block), bIsRichText: false, BODY_FONT_SIZE);
            marker.style.minWidth = LIST_MARKER_WIDTH;
            marker.style.flexShrink = 0;

            Label text = BuildLabel(
                RichText(block.Inlines, linkUrls), bIsRichText: true, BODY_FONT_SIZE);
            text.style.flexGrow = 1;
            text.style.flexShrink = 1;

            VisualElement result = new VisualElement();
            result.style.flexDirection = FlexDirection.Row;
            result.style.paddingLeft = GetListIndent(block);
            result.Add(marker);
            result.Add(text);
            return result;
        }

        static VisualElement BuildItemParagraph(MarkdownBlock block, List<string> linkUrls)
        {
            Label result = BuildLabel(
                RichText(block.Inlines, linkUrls), bIsRichText: true, BODY_FONT_SIZE);
            result.style.paddingLeft = GetListIndent(block) + LIST_MARKER_WIDTH;
            return result;
        }

        static VisualElement BuildQuote(MarkdownBlock block, List<string> linkUrls)
        {
            VisualElement result = new VisualElement();
            result.style.borderLeftWidth = QUOTE_BAR_WIDTH;
            result.style.borderLeftColor = UnityStyles.Colors.SecondaryLabel;
            result.style.paddingLeft = QUOTE_PADDING;
            result.Add(BuildLabel(
                RichText(block.Inlines, linkUrls), bIsRichText: true, BODY_FONT_SIZE));
            return result;
        }

        static VisualElement BuildCodeBlock(MarkdownBlock block)
        {
            Label label = BuildLabel(block.Inlines[0].Text, bIsRichText: false, BODY_FONT_SIZE);
            label.style.whiteSpace = WhiteSpace.PreWrap;

            Font codeFont = Fonts.GetCascadiaFont();
            if (codeFont != null)
                label.style.unityFontDefinition = FontDefinition.FromFont(codeFont);

            VisualElement result = new VisualElement();
            result.style.backgroundColor = UnityStyles.Colors.TreeViewBackground;
            result.style.borderLeftWidth = CODE_BORDER_WIDTH;
            result.style.borderRightWidth = CODE_BORDER_WIDTH;
            result.style.borderTopWidth = CODE_BORDER_WIDTH;
            result.style.borderBottomWidth = CODE_BORDER_WIDTH;
            result.style.borderLeftColor = UnityStyles.Colors.BarBorder;
            result.style.borderRightColor = UnityStyles.Colors.BarBorder;
            result.style.borderTopColor = UnityStyles.Colors.BarBorder;
            result.style.borderBottomColor = UnityStyles.Colors.BarBorder;
            result.style.borderTopLeftRadius = CODE_CORNER_RADIUS;
            result.style.borderTopRightRadius = CODE_CORNER_RADIUS;
            result.style.borderBottomLeftRadius = CODE_CORNER_RADIUS;
            result.style.borderBottomRightRadius = CODE_CORNER_RADIUS;
            result.style.paddingLeft = CODE_HORIZONTAL_PADDING;
            result.style.paddingRight = CODE_HORIZONTAL_PADDING;
            result.style.paddingTop = CODE_VERTICAL_PADDING;
            result.style.paddingBottom = CODE_VERTICAL_PADDING;
            result.Add(label);
            return result;
        }

        static VisualElement BuildRule(MarkdownBlock.RuleType ruleType)
        {
            VisualElement result = new VisualElement();
            result.style.minWidth = MIN_RULE_WIDTH;

            switch (ruleType)
            {
                case MarkdownBlock.RuleType.TwoLines:
                    result.Add(BuildRuleLine(RULE_THICKNESS, 0));
                    result.Add(BuildRuleLine(RULE_THICKNESS, RULE_LINE_GAP));
                    break;
                case MarkdownBlock.RuleType.Bold:
                    result.Add(BuildRuleLine(BOLD_RULE_THICKNESS, 0));
                    break;
                case MarkdownBlock.RuleType.BoldWithSingle:
                    result.Add(BuildRuleLine(BOLD_RULE_THICKNESS, 0));
                    result.Add(BuildRuleLine(RULE_THICKNESS, RULE_LINE_GAP));
                    break;
                default:
                    result.Add(BuildRuleLine(RULE_THICKNESS, 0));
                    break;
            }

            return result;
        }

        static VisualElement BuildRuleLine(float thickness, float marginTop)
        {
            VisualElement result = new VisualElement();
            result.style.height = thickness;
            result.style.marginTop = marginTop;
            result.style.backgroundColor = UnityStyles.Colors.BarBorder;
            return result;
        }

        static VisualElement BuildTable(MarkdownTable table, List<string> linkUrls)
        {
            VisualElement result = new VisualElement();
            result.style.alignSelf = Align.FlexStart;
            result.style.maxWidth = Length.Percent(100);
            result.style.borderRightWidth = TABLE_BORDER_WIDTH;
            result.style.borderBottomWidth = TABLE_BORDER_WIDTH;
            result.style.borderRightColor = UnityStyles.Colors.BarBorder;
            result.style.borderBottomColor = UnityStyles.Colors.BarBorder;

            for (int row = 0; row < table.RowCount; row++)
            {
                VisualElement rowElement = new VisualElement();
                rowElement.style.flexDirection = FlexDirection.Row;

                for (int column = 0; column < table.ColumnCount; column++)
                {
                    rowElement.Add(BuildTableCell(table, row, column, linkUrls));
                }

                result.Add(rowElement);
            }

            // The text of a cell can only be measured with its resolved font, once laid out.
            result.RegisterCallback<GeometryChangedEvent>(OnTableGeometryChanged);
            result.RegisterCallback<DetachFromPanelEvent>(OnTableDetachFromPanel);
            return result;
        }

        static void OnTableDetachFromPanel(DetachFromPanelEvent evt)
        {
            VisualElement table = (VisualElement)evt.target;
            table.UnregisterCallback<GeometryChangedEvent>(OnTableGeometryChanged);
            table.UnregisterCallback<GeometryChangedEvent>(OnFittedTableGeometryChanged);
            table.UnregisterCallback<DetachFromPanelEvent>(OnTableDetachFromPanel);
        }

        static void OnTableGeometryChanged(GeometryChangedEvent evt)
        {
            VisualElement table = (VisualElement)evt.target;
            table.UnregisterCallback<GeometryChangedEvent>(OnTableGeometryChanged);

            FitTableColumns(table);

            table.RegisterCallback<GeometryChangedEvent>(OnFittedTableGeometryChanged);
        }

        static void OnFittedTableGeometryChanged(GeometryChangedEvent evt)
        {
            VisualElement table = (VisualElement)evt.target;

            // The share of each column depends on the width the table gets, which changes
            // when its container is resized.
            if (evt.newRect.width != evt.oldRect.width)
                FitTableColumns(table);

            SetTableTextHeights(table);
        }

        static void FitTableColumns(VisualElement table)
        {
            float[] cellWidths = GetTableCellWidths(table);

            float tableWidth = Sum(cellWidths) + TABLE_BORDER_WIDTH;
            if (table.style.width != tableWidth)
                table.style.width = tableWidth;

            float[] columnWidths = ShareTableWidth(
                cellWidths, table.parent.contentRect.width - TABLE_BORDER_WIDTH);
            float rowWidth = Sum(columnWidths);

            // A percent width wraps the text at the final cell width, so the row grows to fit it.
            foreach (VisualElement row in table.Children())
            {
                for (int column = 0; column < row.childCount; column++)
                {
                    Length cellWidth = Length.Percent(100 * columnWidths[column] / rowWidth);
                    if (row[column].style.width != cellWidth)
                        row[column].style.width = cellWidth;

                    // A column that keeps its text width does not wrap: the text can render a
                    // pixel wider than measured (display scaling) and would wrap its last word.
                    WhiteSpace whiteSpace = columnWidths[column] < cellWidths[column] ?
                        WhiteSpace.Normal : WhiteSpace.NoWrap;

                    Label label = row[column].Q<Label>();
                    if (label.style.whiteSpace != whiteSpace)
                        label.style.whiteSpace = whiteSpace;
                }
            }
        }

        static float[] ShareTableWidth(float[] cellWidths, float availableWidth)
        {
            float[] result = (float[])cellWidths.Clone();

            if (Sum(cellWidths) <= availableWidth)
                return result;

            // A column narrower than an equal share keeps its width and the wider columns
            // share the rest equally, so that a long column does not squeeze the short ones.
            bool[] bIsShared = new bool[cellWidths.Length];
            for (int column = 0; column < cellWidths.Length; column++)
                bIsShared[column] = true;

            while (true)
            {
                float sharedWidth = availableWidth;
                int sharedCount = 0;

                for (int column = 0; column < cellWidths.Length; column++)
                {
                    if (bIsShared[column])
                        sharedCount++;
                    else
                        sharedWidth -= cellWidths[column];
                }

                float share = sharedWidth / sharedCount;
                bool bHasNarrowColumn = false;

                for (int column = 0; column < cellWidths.Length; column++)
                {
                    if (!bIsShared[column] || cellWidths[column] > share)
                        continue;

                    bIsShared[column] = false;
                    bHasNarrowColumn = true;
                }

                if (bHasNarrowColumn)
                    continue;

                for (int column = 0; column < cellWidths.Length; column++)
                {
                    if (bIsShared[column])
                        result[column] = share;
                }

                return result;
            }
        }

        static float Sum(float[] values)
        {
            float result = 0;
            foreach (float value in values)
                result += value;
            return result;
        }

        static void SetTableTextHeights(VisualElement table)
        {
            // The layout measures the rows at the unclamped table width, so a row whose cells
            // wrap at the final width would end up shorter than its text.
            foreach (Label label in table.Query<Label>().Build())
            {
                float height = label.MeasureTextSize(
                    label.text,
                    label.layout.width, VisualElement.MeasureMode.Exactly,
                    0, VisualElement.MeasureMode.Undefined).y;

                if (label.style.minHeight != height)
                    label.style.minHeight = height;
            }
        }

        static float[] GetTableCellWidths(VisualElement table)
        {
            float[] result = new float[table[0].childCount];

            foreach (VisualElement row in table.Children())
            {
                for (int column = 0; column < row.childCount; column++)
                {
                    Label label = row[column].Q<Label>();

                    // Rounded up so that a percent width does not end a fraction of a pixel
                    // short of the text and wrap it.
                    float cellWidth = Mathf.Ceil(label.MeasureTextSize(
                            label.text,
                            0, VisualElement.MeasureMode.Undefined,
                            0, VisualElement.MeasureMode.Undefined).x)
                        + TABLE_BORDER_WIDTH
                        + 2 * TABLE_CELL_PADDING;

                    result[column] = Mathf.Max(result[column], cellWidth);
                }
            }

            return result;
        }

        static VisualElement BuildTableCell(
            MarkdownTable table, int row, int column, List<string> linkUrls)
        {
            Label label = BuildLabel(
                RichText(table.GetCell(row, column), linkUrls), bIsRichText: true, BODY_FONT_SIZE);
            label.style.unityTextAlign = GetTextAlign(table.GetAlignment(column));

            VisualElement result = new VisualElement();
            result.style.flexGrow = 0;
            result.style.flexShrink = 0;
            result.style.borderLeftWidth = TABLE_BORDER_WIDTH;
            result.style.borderTopWidth = TABLE_BORDER_WIDTH;
            result.style.borderLeftColor = UnityStyles.Colors.BarBorder;
            result.style.borderTopColor = UnityStyles.Colors.BarBorder;
            result.style.paddingLeft = TABLE_CELL_PADDING;
            result.style.paddingRight = TABLE_CELL_PADDING;
            result.style.paddingTop = TABLE_CELL_PADDING;
            result.style.paddingBottom = TABLE_CELL_PADDING;

            if (row == MarkdownTable.HEADER_ROW)
            {
                label.style.unityFontStyleAndWeight = FontStyle.Bold;
                result.style.backgroundColor = UnityStyles.Colors.TreeViewBackground;
            }

            result.Add(label);
            return result;
        }

        static TextAnchor GetTextAlign(MarkdownTable.ColumnAlignment alignment)
        {
            switch (alignment)
            {
                case MarkdownTable.ColumnAlignment.Center:
                    return TextAnchor.UpperCenter;
                case MarkdownTable.ColumnAlignment.Right:
                    return TextAnchor.UpperRight;
                default:
                    return TextAnchor.UpperLeft;
            }
        }

        static Label BuildLabel(string text, bool bIsRichText, int fontSize)
        {
            Label result = new Label(text);
            result.enableRichText = bIsRichText;
            result.style.whiteSpace = WhiteSpace.Normal;
            result.style.fontSize = fontSize;
            result.style.marginLeft = 0;
            result.style.marginRight = 0;
            result.style.marginTop = 0;
            result.style.marginBottom = 0;
            result.style.paddingLeft = 0;
            result.style.paddingRight = 0;
            result.style.paddingTop = 0;
            result.style.paddingBottom = 0;
            return result;
        }

        static void AppendInline(
            MarkdownInline inline, List<string> linkUrls, StringBuilder result)
        {
            string text = EscapeRichText.Tags(inline.Text).Replace("\n", LINE_BREAK_TAG);

            switch (inline.Type)
            {
                case MarkdownInline.InlineType.Bold:
                    AppendTagged(result, "<b>", text, "</b>");
                    return;
                case MarkdownInline.InlineType.Italic:
                    AppendTagged(result, "<i>", text, "</i>");
                    return;
                case MarkdownInline.InlineType.BoldItalic:
                    AppendTagged(result, "<b><i>", text, "</i></b>");
                    return;
                case MarkdownInline.InlineType.Strikethrough:
                    AppendTagged(result, "<s>", text, "</s>");
                    return;
                case MarkdownInline.InlineType.Code:
                    AppendTagged(
                        result,
                        "<mark=#" + ColorUtility.ToHtmlStringRGBA(GetInlineCodeColor()) + ">",
                        text,
                        "</mark>");
                    return;
                case MarkdownInline.InlineType.Link:
                    AppendTagged(
                        result,
                        "<link=" + linkUrls.Count + "><color=#" +
                            ColorUtility.ToHtmlStringRGB(UnityStyles.Colors.Link) + "><u>",
                        text,
                        "</u></color></link>");
                    linkUrls.Add(inline.Url);
                    return;
                default:
                    result.Append(text);
                    return;
            }
        }

        static void AppendTagged(StringBuilder result, string open, string text, string close)
        {
            result.Append(open);
            result.Append(text);
            result.Append(close);
        }

        static Color GetInlineCodeColor()
        {
            Color result = UnityStyles.Colors.SecondaryLabel;
            result.a = INLINE_CODE_ALPHA;
            return result;
        }

        internal const float LIST_MARKER_WIDTH = 20;
        internal const float RULE_THICKNESS = 1;
        internal const float BOLD_RULE_THICKNESS = 2;
        internal const float RULE_LINE_GAP = 1;

        const int BODY_FONT_SIZE = 13;
        const float QUOTE_BAR_WIDTH = 3;
        const float QUOTE_PADDING = 8;
        const float CODE_BORDER_WIDTH = 1;
        const float CODE_HORIZONTAL_PADDING = 8;
        const float CODE_VERTICAL_PADDING = 6;
        const float MIN_RULE_WIDTH = 100;
        const float TABLE_BORDER_WIDTH = 1;
        const float TABLE_CELL_PADDING = 2;
        const float LIST_INDENT = 8;
        const int FIRST_BOLD_HEADING_LEVEL = 3;
        const int FIRST_SECONDARY_HEADING_LEVEL = 5;
        const float CODE_CORNER_RADIUS = 3;
        const float INLINE_CODE_ALPHA = 0.25f;
        const string BULLET_MARKER = "\u2022";
        const string LINE_BREAK_TAG = "<br>";

        static readonly int[] HEADING_FONT_SIZES = { 20, 17, 15, 13, 12, 12 };
    }
}
