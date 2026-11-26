using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

using UnityEditor;
using UnityEngine;

using Codice.LogWrapper;

namespace Unity.PlasticSCM.Editor.Diff.Asset.Common.UnityObject
{
    internal enum SerializedFileKind
    {
        UnityObject,
        Meta,
        ScriptableSingleton
    }

    internal static class SerializedFileType
    {
        internal static SerializedFileKind GetKind(string file, out string singletonClassName)
        {
            singletonClassName = null;

            if (MetaPath.IsMetaPath(file))
                return SerializedFileKind.Meta;

            if (TryGetScriptableSingletonClassName(file, out singletonClassName))
                return SerializedFileKind.ScriptableSingleton;

            return SerializedFileKind.UnityObject;
        }

        internal static bool TryGetScriptableSingletonClassName(string file, out string className)
        {
            className = null;

            if (!TryReadRootScriptId(file, out string scriptId))
                return false;

            if (mScriptableSingletonClassNamesByScriptId == null)
            {
                mScriptableSingletonClassNamesByScriptId =
                    BuildScriptableSingletonClassNamesByScriptId();
            }

            return mScriptableSingletonClassNamesByScriptId.TryGetValue(scriptId, out className);
        }

        static bool TryReadRootScriptId(string file, out string scriptId)
        {
            scriptId = null;

            if (!File.Exists(file))
                return false;

            try
            {
                using (StreamReader reader = new StreamReader(file))
                {
                    string line = reader.ReadLine();

                    if (line == null || !line.StartsWith(YAML_HEADER, StringComparison.Ordinal))
                        return false;

                    bool bIsInRootObject = false;

                    while ((line = reader.ReadLine()) != null)
                    {
                        if (line.StartsWith(DOCUMENT_START, StringComparison.Ordinal))
                        {
                            if (bIsInRootObject)
                                return false;

                            if (!line.StartsWith(
                                    MONO_BEHAVIOUR_DOCUMENT, StringComparison.Ordinal))
                                return false;

                            bIsInRootObject = true;
                            continue;
                        }

                        if (!bIsInRootObject)
                            continue;

                        if (TryParseScriptId(line, out scriptId))
                            return true;
                    }
                }
            }
            catch (Exception ex)
            {
                mLog.ErrorFormat(
                    "Error reading the script reference from '{0}': {1}",
                    file, ex.Message);
                mLog.DebugFormat(
                    "Stack trace:{0}{1}",
                    Environment.NewLine, ex.StackTrace);
            }

            return false;
        }

        static bool TryParseScriptId(string line, out string scriptId)
        {
            scriptId = null;

            if (!line.StartsWith(SCRIPT_REFERENCE_START, StringComparison.Ordinal))
                return false;

            int fileIdEnd = line.IndexOf(',', SCRIPT_REFERENCE_START.Length);
            if (fileIdEnd < 0)
                return false;

            string fileIdText = line.Substring(
                SCRIPT_REFERENCE_START.Length, fileIdEnd - SCRIPT_REFERENCE_START.Length);

            if (!long.TryParse(
                    fileIdText,
                    NumberStyles.AllowLeadingSign,
                    CultureInfo.InvariantCulture,
                    out long fileId))
                return false;

            if (string.CompareOrdinal(
                    line, fileIdEnd, GUID_SEPARATOR, 0, GUID_SEPARATOR.Length) != 0)
                return false;

            int guidStart = fileIdEnd + GUID_SEPARATOR.Length;
            if (guidStart + GUID_LENGTH > line.Length)
                return false;

            scriptId = BuildScriptId(line.Substring(guidStart, GUID_LENGTH), fileId);
            return true;
        }

        static Dictionary<string, string> BuildScriptableSingletonClassNamesByScriptId()
        {
            Dictionary<string, string> result = new Dictionary<string, string>();

            foreach (MonoScript script in Resources.FindObjectsOfTypeAll<MonoScript>())
            {
                Type scriptClass = script.GetClass();

                if (!IsScriptableSingletonClass(scriptClass))
                    continue;

                if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(
                        script, out string guid, out long fileId))
                    continue;

                result[BuildScriptId(guid, fileId)] = scriptClass.Name;
            }

            return result;
        }

        static bool IsScriptableSingletonClass(Type scriptClass)
        {
            for (Type current = scriptClass; current != null; current = current.BaseType)
            {
                if (current.IsGenericType &&
                    current.GetGenericTypeDefinition() == typeof(ScriptableSingleton<>))
                    return true;
            }

            return false;
        }

        static string BuildScriptId(string guid, long fileId)
        {
            return guid + ":" + fileId.ToString(CultureInfo.InvariantCulture);
        }

        const string YAML_HEADER = "%YAML";
        const string DOCUMENT_START = "---";
        const string MONO_BEHAVIOUR_DOCUMENT = "--- !u!114 ";
        const string SCRIPT_REFERENCE_START = "  m_Script: {fileID: ";
        const string GUID_SEPARATOR = ", guid: ";
        const int GUID_LENGTH = 32;

        static Dictionary<string, string> mScriptableSingletonClassNamesByScriptId;

        static readonly ILog mLog = PlasticApp.GetLogger("SerializedFileType");
    }
}
