namespace Unity.PlasticSCM.Editor.UI
{
    internal static class SvgImages
    {
        internal enum Name
        {
            IconMergeRequestDraft,
            IconMergeRequestOpen,
            IconMergeRequestClosed,
            IconMergeRequestMerged,
        }

        internal static string GetFileName(Name image)
        {
            return image.ToString().ToLower() + ".svg";
        }
    }
}
