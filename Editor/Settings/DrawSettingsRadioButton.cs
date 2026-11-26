using System;

using UnityEditor;
using UnityEngine;

namespace Unity.PlasticSCM.Editor.Settings
{
    internal static class DrawSettingsRadioButton
    {
        internal static T For<T>(GUIContent content, T option, T selectedOption)
            where T : struct, Enum
        {
            bool isSelected = EditorGUILayout.Toggle(
                content,
                option.Equals(selectedOption),
                new GUIStyle(EditorStyles.radioButton));

            return isSelected ? option : selectedOption;
        }
    }
}
