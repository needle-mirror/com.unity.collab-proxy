namespace Unity.PlasticSCM.Editor.UI.Markdown
{
    internal class MarkdownInline
    {
        internal enum InlineType
        {
            Text,
            Bold,
            Italic,
            BoldItalic,
            Strikethrough,
            Code,
            Link
        }

        internal InlineType Type { get; }
        internal string Text { get; }
        internal string Url { get; }

        internal MarkdownInline(InlineType type, string text, string url)
        {
            Type = type;
            Text = text;
            Url = url;
        }
    }
}
