using UnityEngine;
using UnityEngine.UIElements;

using Codice.Client.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow.Merge;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;

namespace Unity.PlasticSCM.Editor.Views.Merge
{
    internal class SummaryPanel : VisualElement
    {
        internal Label DirectoryConflictsLabel { get { return mDirectoryConflictsLabel; } }
        internal Label FileConflictsLabel { get { return mFileConflictsLabel; } }
        internal Label ChangedFilesLabel { get { return mChangedFilesLabel; } }
        internal Label AddedFilesLabel { get { return mAddedFilesLabel; } }
        internal Label DeletedFilesLabel { get { return mDeletedFilesLabel; } }

        internal Image DirectoryConflictsIcon { get { return mDirectoryConflictsIcon; } }
        internal Image FileConflictsIcon { get { return mFileConflictsIcon; } }
        internal Image ChangedFilesIcon { get { return mChangedFilesIcon; } }
        internal Image AddedFilesIcon { get { return mAddedFilesIcon; } }
        internal Image DeletedFilesIcon { get { return mDeletedFilesIcon; } }

        internal SummaryPanel()
        {
            BuildComponents();
        }

        internal void UpdateData(
            int directoryConflictCount,
            int fileConflictCount,
            MergeViewTexts.ChangesToApplySummary changesSummary)
        {
            bool hasVisibleItem = false;

            hasVisibleItem |= UpdateItem(
                mDirectoryConflictsItem,
                mDirectoryConflictsLabel,
                PlasticLocalization.Name.DirectoryConflictsTitleSingular,
                PlasticLocalization.Name.DirectoryConflictsTitlePlural,
                directoryConflictCount,
                0,
                false,
                hasVisibleItem);

            hasVisibleItem |= UpdateItem(
                mFileConflictsItem,
                mFileConflictsLabel,
                PlasticLocalization.Name.FileConflictsTitleSingular,
                PlasticLocalization.Name.FileConflictsTitlePlural,
                fileConflictCount,
                0,
                false,
                hasVisibleItem);

            hasVisibleItem |= UpdateItem(
                mChangedFilesItem,
                mChangedFilesLabel,
                PlasticLocalization.Name.MergeChangesMadeInSourceOfMergeOverviewSingular,
                PlasticLocalization.Name.MergeChangesMadeInSourceOfMergeOverviewPlural,
                changesSummary.FilesToModify,
                changesSummary.SizeToModify,
                true,
                hasVisibleItem);

            hasVisibleItem |= UpdateItem(
                mAddedFilesItem,
                mAddedFilesLabel,
                PlasticLocalization.Name.MergeNewItemsToDownloadOverviewSingular,
                PlasticLocalization.Name.MergeNewItemsToDownloadOverviewPlural,
                changesSummary.FilesToAdd,
                changesSummary.SizeToAdd,
                true,
                hasVisibleItem);

            UpdateItem(
                mDeletedFilesItem,
                mDeletedFilesLabel,
                PlasticLocalization.Name.MergeDeletesToApplyOverviewSingular,
                PlasticLocalization.Name.MergeDeletesToApplyOverviewPlural,
                changesSummary.FilesToDelete,
                changesSummary.SizeToDelete,
                true,
                hasVisibleItem);
        }

        void BuildComponents()
        {
            style.flexDirection = FlexDirection.Row;
            style.paddingBottom = PANEL_BOTTOM_PADDING;

            mDirectoryConflictsIcon = CreateIcon(Images.GetConflictedIcon());
            mFileConflictsIcon = CreateIcon(Images.GetConflictedIcon());
            mChangedFilesIcon = CreateIcon(Images.GetOutOfSyncIcon());
            mAddedFilesIcon = CreateIcon(Images.GetAddedLocalIcon());
            mDeletedFilesIcon = CreateIcon(Images.GetDeletedRemoteIcon());

            mDirectoryConflictsLabel = CreateLabel();
            mFileConflictsLabel = CreateLabel();
            mChangedFilesLabel = CreateLabel();
            mAddedFilesLabel = CreateLabel();
            mDeletedFilesLabel = CreateLabel();

            mDirectoryConflictsItem = CreateItem(
                mDirectoryConflictsIcon, mDirectoryConflictsLabel);
            mFileConflictsItem = CreateItem(mFileConflictsIcon, mFileConflictsLabel);
            mChangedFilesItem = CreateItem(mChangedFilesIcon, mChangedFilesLabel);
            mAddedFilesItem = CreateItem(mAddedFilesIcon, mAddedFilesLabel);
            mDeletedFilesItem = CreateItem(mDeletedFilesIcon, mDeletedFilesLabel);

            Add(mDirectoryConflictsItem);
            Add(mFileConflictsItem);
            Add(mChangedFilesItem);
            Add(mAddedFilesItem);
            Add(mDeletedFilesItem);
        }

        static bool UpdateItem(
            VisualElement item,
            Label label,
            PlasticLocalization.Name singularLabel,
            PlasticLocalization.Name pluralLabel,
            int count,
            long size,
            bool showSize,
            bool isAfterVisibleItem)
        {
            if (count == 0)
            {
                item.SetVisible(false);
                return false;
            }

            string text = PlasticLocalization.GetString(count > 1 ? pluralLabel : singularLabel);
            if (showSize)
                text = string.Format(text, count, SizeConverter.ConvertToSizeString(size));
            else
                text = string.Format(text, count);

            label.text = text;
            item.style.marginLeft = isAfterVisibleItem ? ITEM_SPACING : 0;
            item.SetVisible(true);
            return true;
        }

        static Image CreateIcon(Texture2D icon)
        {
            Image result = new Image();
            result.image = icon;
            result.scaleMode = ScaleMode.ScaleToFit;
            result.style.width = ICON_SIZE;
            result.style.height = ICON_SIZE;
            result.style.flexShrink = 0;
            result.style.marginLeft = ICON_HORIZONTAL_MARGIN;
            result.style.marginRight = ICON_HORIZONTAL_MARGIN;
            return result;
        }

        static VisualElement CreateItem(Image icon, Label label)
        {
            VisualElement result = EntriesPacker.CreateHPanel(icon, label);
            result.style.alignItems = Align.Center;
            result.style.flexShrink = 0;
            result.SetVisible(false);
            return result;
        }

        static Label CreateLabel()
        {
            Label result = new Label();
            result.style.fontSize = LABEL_FONT_SIZE;
            result.style.unityFontStyleAndWeight = FontStyle.Normal;
            result.style.whiteSpace = WhiteSpace.NoWrap;
            result.style.color = UnityStyles.Colors.SidebarLabel;
            result.style.marginLeft = LABEL_LEFT_MARGIN;
            result.style.marginRight = 0;
            result.style.marginTop = 0;
            result.style.marginBottom = 0;
            result.style.paddingLeft = 0;
            result.style.paddingRight = LABEL_RIGHT_PADDING;
            result.style.paddingTop = LABEL_VERTICAL_PADDING;
            result.style.paddingBottom = LABEL_VERTICAL_PADDING;
            return result;
        }

        VisualElement mDirectoryConflictsItem;
        VisualElement mFileConflictsItem;
        VisualElement mChangedFilesItem;
        VisualElement mAddedFilesItem;
        VisualElement mDeletedFilesItem;

        Image mDirectoryConflictsIcon;
        Image mFileConflictsIcon;
        Image mChangedFilesIcon;
        Image mAddedFilesIcon;
        Image mDeletedFilesIcon;

        Label mDirectoryConflictsLabel;
        Label mFileConflictsLabel;
        Label mChangedFilesLabel;
        Label mAddedFilesLabel;
        Label mDeletedFilesLabel;

        const int ICON_SIZE = 16;
        const int ICON_HORIZONTAL_MARGIN = 2;
        const int ITEM_SPACING = 4;
        const int LABEL_FONT_SIZE = 11;
        const int LABEL_LEFT_MARGIN = 5;
        const int LABEL_RIGHT_PADDING = 5;
        const int LABEL_VERTICAL_PADDING = 1;
        const int PANEL_BOTTOM_PADDING = 2;
    }
}
