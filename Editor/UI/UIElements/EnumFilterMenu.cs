using System;

using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Unity.PlasticSCM.Editor.UI.UIElements
{
    internal class EnumFilterMenu<E> where E : struct, Enum
    {
        internal ToolbarMenu Menu { get { return mMenu; } }
        internal E SelectedValue { get { return mSelectedValue; } }

        internal EnumFilterMenu(
            string settingName,
            E defaultValue,
            Action<E> onSelectedAction,
            Func<E, string> getText,
            bool bSaveSelectedValue)
        {
            mSettingName = settingName;
            mOnSelectedAction = onSelectedAction;
            mGetText = getText ?? GetNicifiedText;
            mbSaveSelectedValue = bSaveSelectedValue;

            mSelectedValue = EnumPopupSetting<E>.Load(settingName, defaultValue);

            BuildComponents();
        }

        internal void SetSelectedValue(E value)
        {
            mSelectedValue = value;
            mMenu.text = mGetText(value);

            if (!mbSaveSelectedValue)
                return;

            EnumPopupSetting<E>.Save(value, mSettingName);
        }

        void OnValueSelected(E value)
        {
            SetSelectedValue(value);

            mOnSelectedAction(value);
        }

        DropdownMenuAction.Status GetStatus(E value)
        {
            return value.Equals(mSelectedValue) ?
                DropdownMenuAction.Status.Checked :
                DropdownMenuAction.Status.Normal;
        }

        static string GetNicifiedText(E value)
        {
            return ObjectNames.NicifyVariableName(value.ToString());
        }

        void BuildComponents()
        {
            mMenu = new ToolbarMenu();
            mMenu.text = mGetText(mSelectedValue);

            foreach (E value in Enum.GetValues(typeof(E)))
            {
                mMenu.menu.AppendAction(
                    mGetText(value),
                    action => OnValueSelected(value),
                    action => GetStatus(value));
            }
        }

        E mSelectedValue;
        ToolbarMenu mMenu;

        readonly bool mbSaveSelectedValue;
        readonly string mSettingName;
        readonly Action<E> mOnSelectedAction;
        readonly Func<E, string> mGetText;
    }
}
