using PlasticGui;

namespace Unity.PlasticSCM.Editor.Settings
{
    internal static class OtherSettings
    {
        internal static NewCodeReviewBehavior Load()
        {
            NewCodeReviewBehavior newCodeReviewBehavior =
                PlasticGuiConfig.Get().Configuration.NewCodeReviewBehavior;

            if (newCodeReviewBehavior == NewCodeReviewBehavior.CreateAndOpenInDesktop ||
                newCodeReviewBehavior == NewCodeReviewBehavior.RequestFromUnityCloud)
                return newCodeReviewBehavior;

            return NewCodeReviewBehavior.Ask;
        }

        internal static void Save(NewCodeReviewBehavior newCodeReviewBehavior)
        {
            PlasticGuiConfig plasticGuiConfig = PlasticGuiConfig.Get();
            plasticGuiConfig.Configuration.NewCodeReviewBehavior = newCodeReviewBehavior;
            plasticGuiConfig.Save();
        }
    }
}
