using System;
using System.Collections.Generic;

using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

using Codice.Client.Common.Threading;
using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow.Security;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.Avatar;
using Unity.PlasticSCM.Editor.UI.UIElements;

namespace Unity.PlasticSCM.Editor.Views.Branches.Dialogs.Reviewers
{
    internal class SelectUserGroupPopup : VisualElement
    {
        internal interface IListener
        {
            void OnUserToggled(SEID user, bool isSelected);
        }

        internal ToolbarSearchField SearchField { get { return mSearchField; } }
        internal ListView List { get { return mList; } }
        internal Label StateLabel { get { return mStateLabel; } }

        internal SelectUserGroupPopup(
            string server,
            IListener listener,
            Action sizeChangedAction)
        {
            mServer = server;
            mListener = listener;
            mSizeChangedAction = sizeChangedAction;

            BuildComponents(out mSearchField, out mList, out mStateLabel);

            RegisterEvents();
        }

        internal void OnPopupOpened(IEnumerable<SEID> reviewers)
        {
            mSearchField.RegisterCallback<GeometryChangedEvent>(
                SearchField_FirstGeometryChanged);

            if (!mbMembersLoaded && !mbMembersLoading)
                LoadMembers();

            SetSelectedReviewers(reviewers);
        }

        internal Vector2 GetPreferredSize()
        {
            float contentHeight = mbIsListVisible ?
                Mathf.Min(GetVisibleRows().Count * ROW_HEIGHT, LIST_MAX_HEIGHT) :
                STATE_AREA_HEIGHT;

            return new Vector2(POPUP_WIDTH, SEARCH_AREA_HEIGHT + contentHeight);
        }

        internal void SetSelectedReviewers(IEnumerable<SEID> reviewers)
        {
            mSelectedMembers.Clear();
            foreach (SEID reviewer in reviewers)
                mSelectedMembers.Add(new SecurityMember(reviewer.Data, reviewer.IsGroup));

            mList.RefreshItems();
        }

        internal void OnDisable()
        {
            UnRegisterEvents();
        }

        void RegisterEvents()
        {
            mSearchField.RegisterValueChangedCallback(SearchField_ValueChanged);
            mSearchField.RegisterCallback<KeyDownEvent>(
                SearchField_KeyDown, TrickleDown.TrickleDown);
            mList.RegisterCallback<KeyDownEvent>(List_KeyDown);
        }

        void UnRegisterEvents()
        {
            mSearchField.UnregisterValueChangedCallback(SearchField_ValueChanged);
            mSearchField.UnregisterCallback<GeometryChangedEvent>(
                SearchField_FirstGeometryChanged);
            mSearchField.UnregisterCallback<KeyDownEvent>(
                SearchField_KeyDown, TrickleDown.TrickleDown);
            mList.UnregisterCallback<KeyDownEvent>(List_KeyDown);
        }

        void SearchField_FirstGeometryChanged(GeometryChangedEvent e)
        {
            mSearchField.UnregisterCallback<GeometryChangedEvent>(
                SearchField_FirstGeometryChanged);

            mSearchField.Q<TextField>().Focus();
        }

        void SearchField_ValueChanged(ChangeEvent<string> e)
        {
            ApplyFilter(new Filter(e.newValue));
        }

        void SearchField_KeyDown(KeyDownEvent e)
        {
            if (e.keyCode != KeyCode.DownArrow)
                return;

            int firstMemberIndex = FindNextMemberIndex(-1, 1);
            if (firstMemberIndex == -1)
                return;

            mList.Focus();
            mList.SetSelection(firstMemberIndex);
            mList.ScrollToItem(firstMemberIndex);
            e.StopPropagation();
        }

        void List_KeyDown(KeyDownEvent e)
        {
            if (e.keyCode == KeyCode.UpArrow && mList.selectedIndex <= FindNextMemberIndex(-1, 1))
            {
                mSearchField.Focus();
                e.StopPropagation();
                return;
            }

            if (e.keyCode != KeyCode.Space &&
                e.keyCode != KeyCode.Return &&
                e.keyCode != KeyCode.KeypadEnter)
                return;

            SecurityMember member = mList.selectedItem as SecurityMember;
            if (member == null)
                return;

            ToggleMember(member, !mSelectedMembers.Contains(member));
            mList.RefreshItem(mList.selectedIndex);
            e.StopPropagation();
        }

        void Row_Clicked(ClickEvent e)
        {
            VisualElement row = (VisualElement)e.currentTarget;
            Toggle toggle = row.Q<Toggle>(ROW_TOGGLE_NAME);

            if (toggle.userData == null)
                return;

            VisualElement target = e.target as VisualElement;
            if (target != null && (target == toggle || toggle.Contains(target)))
                return;

            toggle.value = !toggle.value;
        }

        void RowToggle_ValueChanged(ChangeEvent<bool> e)
        {
            Toggle toggle = (Toggle)e.currentTarget;
            SecurityMember member = toggle.userData as SecurityMember;

            if (member == null)
                return;

            ToggleMember(member, e.newValue);
        }

        void ToggleMember(SecurityMember member, bool isSelected)
        {
            if (isSelected)
                mSelectedMembers.Add(member);
            else
                mSelectedMembers.Remove(member);

            mListener.OnUserToggled(new SEID(member.Name, member.IsGroup), isSelected);
        }

        void LoadMembers()
        {
            mbMembersLoading = true;
            ShowState(PlasticLocalization.Name.LoadingMembers.GetString());

            SecurityMember[] members = new SecurityMember[] { };

            IThreadWaiter waiter = ThreadWaiter.GetWaiter(10);
            waiter.Execute(
                /*threadOperationDelegate*/ delegate
                {
                    members = SelectUserGroupDialogOperations.GetSecurityMembers(
                        mServer,
                        EnumSecurityMembers.Both,
                        filter: string.Empty,
                        bFilterOnServer: false);
                },
                /*afterOperationDelegate*/ delegate
                {
                    mbMembersLoading = false;

                    if (waiter.Exception != null)
                    {
                        ShowState(waiter.Exception.Message);
                        return;
                    }

                    mbMembersLoaded = true;
                    mRows = BuildRows(members);

                    RefreshList();
                });
        }

        void ApplyFilter(Filter filter)
        {
            mFilterText = filter.IsEmpty ? string.Empty : filter.FilterString;

            if (filter.IsEmpty)
            {
                mFilteredRows = null;
                RefreshList();
                return;
            }

            mFilteredRows = new List<object>();
            string pendingHeader = null;

            foreach (object row in mRows)
            {
                string header = row as string;
                if (header != null)
                {
                    pendingHeader = header;
                    continue;
                }

                SecurityMember member = (SecurityMember)row;
                if (!filter.MatchFull(member.Name))
                    continue;

                if (pendingHeader != null)
                {
                    mFilteredRows.Add(pendingHeader);
                    pendingHeader = null;
                }

                mFilteredRows.Add(member);
            }

            RefreshList();
        }

        void RefreshList()
        {
            List<object> source = GetVisibleRows();

            if (source.Count == 0)
            {
                ShowState(PlasticLocalization.Name.NoMatchesFound.GetString());
                return;
            }

            mList.itemsSource = source;
            mList.Rebuild();

            mbIsListVisible = true;
            mStateLabel.style.display = DisplayStyle.None;
            mList.style.display = DisplayStyle.Flex;

            mSizeChangedAction();
        }

        void ShowState(string message)
        {
            mStateLabel.text = message;

            mbIsListVisible = false;
            mStateLabel.style.display = DisplayStyle.Flex;
            mList.style.display = DisplayStyle.None;

            mSizeChangedAction();
        }

        List<object> GetVisibleRows()
        {
            return mFilteredRows ?? mRows;
        }

        int FindNextMemberIndex(int fromIndex, int step)
        {
            List<object> source = mFilteredRows ?? mRows;

            for (int i = fromIndex + step; i >= 0 && i < source.Count; i += step)
            {
                if (source[i] is SecurityMember)
                    return i;
            }

            return -1;
        }

        VisualElement MakeRow()
        {
            Label headerLabel = new Label();
            headerLabel.name = ROW_HEADER_NAME;
            headerLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            headerLabel.style.unityTextAlign = TextAnchor.MiddleLeft;
            headerLabel.style.flexGrow = 1;

            Toggle toggle = new Toggle();
            toggle.name = ROW_TOGGLE_NAME;
            toggle.focusable = false;
            toggle.style.marginLeft = 0;
            toggle.RegisterValueChangedCallback(RowToggle_ValueChanged);

            Image avatar = new Image();
            avatar.name = ROW_AVATAR_NAME;
            avatar.style.width = AVATAR_SIZE;
            avatar.style.height = AVATAR_SIZE;
            avatar.style.flexShrink = 0;
            avatar.style.marginLeft = AVATAR_LEFT_MARGIN;
            avatar.scaleMode = ScaleMode.ScaleToFit;

            Label nameLabel = new Label();
            nameLabel.name = ROW_NAME_LABEL_NAME;
            nameLabel.enableRichText = true;
            nameLabel.style.flexGrow = 1;
            nameLabel.style.flexShrink = 1;
            nameLabel.style.overflow = Overflow.Hidden;
            nameLabel.style.textOverflow = TextOverflow.Ellipsis;
            nameLabel.style.unityTextAlign = TextAnchor.MiddleLeft;
            nameLabel.style.marginLeft = ControlBuilder.Margin.DEFAULT;

            VisualElement result = EntriesPacker.CreateHPanel(
                headerLabel, toggle, avatar, nameLabel);
            result.style.alignItems = Align.Center;
            result.style.height = ROW_HEIGHT;
            result.style.paddingLeft = 2 * ControlBuilder.Margin.DEFAULT;
            result.style.paddingRight = 2 * ControlBuilder.Margin.DEFAULT;
            result.RegisterCallback<ClickEvent>(Row_Clicked);
            return result;
        }

        void DestroyRow(VisualElement row)
        {
            row.Q<Toggle>(ROW_TOGGLE_NAME).UnregisterValueChangedCallback(
                RowToggle_ValueChanged);
            row.UnregisterCallback<ClickEvent>(Row_Clicked);
        }

        void BindRow(VisualElement row, int index)
        {
            List<object> source = mFilteredRows ?? mRows;
            object item = source[index];

            Label headerLabel = row.Q<Label>(ROW_HEADER_NAME);
            Toggle toggle = row.Q<Toggle>(ROW_TOGGLE_NAME);
            Image avatar = row.Q<Image>(ROW_AVATAR_NAME);
            Label nameLabel = row.Q<Label>(ROW_NAME_LABEL_NAME);

            SecurityMember member = item as SecurityMember;
            bool bIsHeader = member == null;

            headerLabel.style.display = bIsHeader ? DisplayStyle.Flex : DisplayStyle.None;
            toggle.style.display = bIsHeader ? DisplayStyle.None : DisplayStyle.Flex;
            avatar.style.display = bIsHeader ? DisplayStyle.None : DisplayStyle.Flex;
            nameLabel.style.display = bIsHeader ? DisplayStyle.None : DisplayStyle.Flex;

            if (bIsHeader)
            {
                headerLabel.text = (string)item;
                toggle.userData = null;
                return;
            }

            toggle.userData = member;
            toggle.SetValueWithoutNotify(mSelectedMembers.Contains(member));
            avatar.image = member.IsGroup ?
                Images.GetEmptyGravatar() :
                GetAvatar.ForEmail(member.Name, mList.RefreshItems);
            nameLabel.text = HighlightMatch(member.Name, mFilterText);
            nameLabel.tooltip = member.Name;
        }

        void BuildComponents(
            out ToolbarSearchField searchField,
            out ListView list,
            out Label stateLabel)
        {
            searchField = new ToolbarSearchField();
            searchField.style.width = StyleKeyword.Auto;
            searchField.style.marginLeft = ControlBuilder.Margin.DEFAULT;
            searchField.style.marginRight = ControlBuilder.Margin.DEFAULT;
            searchField.style.marginTop = ControlBuilder.Margin.DEFAULT;
            searchField.style.marginBottom = ControlBuilder.Margin.DEFAULT;
            searchField.Q<TextField>().textEdition.placeholder =
                PlasticLocalization.Name.SearchUsersPlaceholder.GetString();

            list = new ListView();
            list.fixedItemHeight = ROW_HEIGHT;
            list.makeItem = MakeRow;
            list.bindItem = BindRow;
            list.destroyItem = DestroyRow;
            list.selectionType = SelectionType.Single;
            list.style.flexGrow = 1;
            list.style.flexBasis = 0;
            list.style.display = DisplayStyle.None;

            stateLabel = new Label();
            stateLabel.style.color = UnityStyles.Colors.SecondaryLabel;
            stateLabel.style.whiteSpace = WhiteSpace.Normal;
            stateLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
            stateLabel.style.flexGrow = 1;
            stateLabel.style.marginLeft = STATE_LABEL_HORIZONTAL_MARGIN;
            stateLabel.style.marginRight = STATE_LABEL_HORIZONTAL_MARGIN;

            style.flexGrow = 1;
            Add(searchField);
            Add(list);
            Add(stateLabel);
        }

        static List<object> BuildRows(IEnumerable<SecurityMember> members)
        {
            List<SecurityMember> groups = new List<SecurityMember>();
            List<SecurityMember> users = new List<SecurityMember>();

            foreach (SecurityMember member in members)
            {
                if (member.IsGroup)
                    groups.Add(member);
                else
                    users.Add(member);
            }

            groups.Sort(SecurityMemberByNameComparer);
            users.Sort(SecurityMemberByNameComparer);

            List<object> result = new List<object>();

            if (groups.Count > 0)
            {
                result.Add(PlasticLocalization.Name.Groups.GetString());
                foreach (SecurityMember group in groups)
                    result.Add(group);
            }

            if (users.Count > 0)
            {
                result.Add(PlasticLocalization.Name.Users.GetString());
                foreach (SecurityMember user in users)
                    result.Add(user);
            }

            return result;
        }

        static string HighlightMatch(string text, string filterText)
        {
            if (string.IsNullOrEmpty(filterText))
                return text;

            int index = text.IndexOf(filterText, StringComparison.CurrentCultureIgnoreCase);
            if (index < 0)
                return text;

            return string.Concat(
                text.Substring(0, index),
                "<b>", text.Substring(index, filterText.Length), "</b>",
                text.Substring(index + filterText.Length));
        }

        static int SecurityMemberByNameComparer(SecurityMember left, SecurityMember right)
        {
            return string.Compare(
                left.Name,
                right.Name,
                StringComparison.CurrentCultureIgnoreCase);
        }

        bool mbMembersLoaded;
        bool mbMembersLoading;
        bool mbIsListVisible;
        string mFilterText = string.Empty;

        List<object> mRows = new List<object>();
        List<object> mFilteredRows;

        readonly ToolbarSearchField mSearchField;
        readonly ListView mList;
        readonly Label mStateLabel;

        readonly string mServer;
        readonly IListener mListener;
        readonly Action mSizeChangedAction;
        readonly HashSet<SecurityMember> mSelectedMembers = new HashSet<SecurityMember>();

        const int ROW_HEIGHT = 28;
        const int AVATAR_SIZE = 18;
        const int AVATAR_LEFT_MARGIN = 6;
        const float POPUP_WIDTH = 320;
        const float SEARCH_AREA_HEIGHT = 30;
        const float STATE_AREA_HEIGHT = 60;
        const float STATE_LABEL_HORIZONTAL_MARGIN = 12;
        const float LIST_MAX_HEIGHT = 320;
        const string ROW_HEADER_NAME = "header";
        const string ROW_TOGGLE_NAME = "toggle";
        const string ROW_AVATAR_NAME = "avatar";
        const string ROW_NAME_LABEL_NAME = "name";
    }
}
