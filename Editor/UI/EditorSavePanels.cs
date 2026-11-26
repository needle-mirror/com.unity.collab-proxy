using UnityEditor;

namespace Unity.PlasticSCM.Editor.UI
{
    internal class EditorSavePanels : ISavePanels
    {
        string ISavePanels.SaveFolderPanel(string title, string folder, string defaultName)
        {
            return EditorUtility.SaveFolderPanel(title, folder, defaultName);
        }

        string ISavePanels.SaveFilePanel(
            string title, string directory, string defaultName, string extension)
        {
            return EditorUtility.SaveFilePanel(title, directory, defaultName, extension);
        }
    }
}
