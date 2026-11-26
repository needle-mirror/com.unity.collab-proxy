namespace Unity.PlasticSCM.Editor.UI
{
    internal interface ISavePanels
    {
        string SaveFolderPanel(string title, string folder, string defaultName);

        string SaveFilePanel(
            string title, string directory, string defaultName, string extension);
    }
}
