using System;

using Codice.Client.Common;
using Codice.CM.Client.Differences;
using Codice.CM.Client.Differences.Merge;
using PlasticGui;

namespace Unity.PlasticSCM.Editor.Settings
{
    internal static class DiffAndMergeSettings
    {
        internal static DiffAndMergeSettingsData Load(string[] encodingValues)
        {
            PlasticGuiConfigData data = PlasticGuiConfig.Get().Configuration;

            return new DiffAndMergeSettingsData(
                GetComparisonMethod(data.ComparisonMethod),
                GetEncoding(encodingValues, data.Encoding),
                GetEncoding(encodingValues, data.ResultEncoding),
                GetConflictResolution(data.MergeResolutionType),
                data.CloseMergeAndOpenPendingChanges,
                ClientConfig.Get().MergeWithPendingChanges());
        }

        internal static void Save(DiffAndMergeSettingsData settings)
        {
            ClientConfigData configData = ClientConfig.Get().GetClientConfigData();
            configData.SetMergeWithPendingChanges(settings.MergeWithPendingChanges);
            ClientConfig.Get().Save(configData);

            PlasticGuiConfig plasticGuiConfig = PlasticGuiConfig.Get();
            PlasticGuiConfigData guiConfigData = plasticGuiConfig.Configuration;
            guiConfigData.ComparisonMethod = settings.ComparisonMethod.ToString();
            guiConfigData.Encoding = settings.DefaultEncoding;
            guiConfigData.ResultEncoding = settings.ResultEncoding;
            guiConfigData.MergeResolutionType = settings.ConflictResolution.ToString();
            guiConfigData.CloseMergeAndOpenPendingChanges = settings.CloseMergeView;
            plasticGuiConfig.Save();
        }

        static ComparisonMethodTypes GetComparisonMethod(string comparisonMethod)
        {
            ComparisonMethodTypes result;
            ComparisonMethod.TryGetTypeFromString(comparisonMethod, out result);
            return result;
        }

        static string GetEncoding(string[] encodingValues, string encoding)
        {
            if (Array.IndexOf(encodingValues, encoding) == -1)
                return encodingValues[0];

            return encoding;
        }

        static MergeResolutionType GetConflictResolution(string mergeResolutionType)
        {
            if (mergeResolutionType == MergeResolutionType.OnlyOne.ToString())
                return MergeResolutionType.OnlyOne;

            return MergeResolutionType.Forced;
        }
    }
}
