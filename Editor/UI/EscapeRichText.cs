namespace Unity.PlasticSCM.Editor.UI
{
    internal static class EscapeRichText
    {
        internal static string Tags(string text)
        {
            if (text == null)
                return string.Empty;

            return text.Replace("<", "<\u200B");
        }
    }
}
