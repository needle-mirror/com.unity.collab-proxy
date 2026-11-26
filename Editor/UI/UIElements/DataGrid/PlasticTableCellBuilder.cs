using System;

using UnityEngine;
using UnityEngine.UIElements;

using PlasticGui;

namespace Unity.PlasticSCM.Editor.UI.UIElements.DataGrid
{
    internal static class PlasticTableCellBuilder
    {
        internal const string SECONDARY_LABEL_NAME = "plastic-tree-secondary-label";
        internal const string ICON_IMAGE_NAME = "plastic-tree-icon-image";
        internal const string OVERLAY_ICON_IMAGE_NAME = "plastic-tree-overlay-icon-image";
        internal const string CHECK_TOGGLE_NAME = "plastic-tree-check-toggle";
        internal const string BADGE_NAME = "plastic-tree-badge";
        internal const string BADGE_CELL_NAME = "plastic-tree-badge-cell";

        internal static string GetCellLabelName(string columnName)
        {
            return string.Concat("plastic-tree-cell-", columnName);
        }

        internal static bool HasIconRender(PlasticTableColumn column)
        {
            foreach (PlasticTableColumn.Render renderType in column.RenderTypes)
            {
                if (renderType == PlasticTableColumn.Render.IconAndText ||
                    renderType == PlasticTableColumn.Render.CheckBoxIconAndText)
                    return true;
            }

            return false;
        }

        internal static bool HasCheckBoxColumn(PlasticTableColumn[] columns)
        {
            foreach (PlasticTableColumn column in columns)
            {
                if (HasCheckBoxRender(column))
                    return true;
            }

            return false;
        }

        internal static bool HasCheckBoxRender(PlasticTableColumn column)
        {
            foreach (PlasticTableColumn.Render renderType in column.RenderTypes)
            {
                if (renderType == PlasticTableColumn.Render.CheckBoxAndText ||
                    renderType == PlasticTableColumn.Render.CheckBoxIconAndText)
                    return true;
            }

            return false;
        }

        internal static void SetCells(
            Column uiColumn,
            PlasticTableColumn column,
            Func<int, PlasticTableCell> getCellAtIndex,
            Func<int, bool> isRowHighlighted,
            Action<VisualElement> alignCellWithHeaderTitle)
        {
            string columnKey = column.NameKey;
            string labelName = GetCellLabelName(columnKey);

            if (HasBadgeRender(column))
            {
                uiColumn.makeCell = () => MakeBadgeCell(columnKey);
                uiColumn.bindCell = (cell, index) =>
                {
                    PlasticTableCell cellData = getCellAtIndex(index);

                    alignCellWithHeaderTitle(cell);
                    cell.userData = index;
                    BindCellBadge(cell, cellData);
                    BindCellIcon(cell, cellData);
                    BindCellLabels(cell, labelName, cellData, isRowHighlighted(index));
                };

                return;
            }

            if (HasIconRender(column))
            {
                uiColumn.makeCell = () => MakeIconAndTextCell(columnKey);
                uiColumn.bindCell = (cell, index) =>
                {
                    PlasticTableCell cellData = getCellAtIndex(index);

                    alignCellWithHeaderTitle(cell);
                    BindCellIcon(cell, cellData);
                    BindCellLabels(cell, labelName, cellData, isRowHighlighted(index));
                };

                return;
            }

            uiColumn.makeCell = () => MakeTextCell(columnKey);
            uiColumn.bindCell = (cell, index) =>
            {
                alignCellWithHeaderTitle(cell);
                BindCellLabels(cell, labelName, getCellAtIndex(index), isRowHighlighted(index));
            };
        }

        internal static VisualElement MakeCheckableCell<T>(
            string mainLabelName,
            bool bHasIcon,
            Action<T> checkToggledAction) where T : class
        {
            VisualElement cell = MakeCellContainer();

            Toggle toggle = new Toggle() { name = CHECK_TOGGLE_NAME };
            toggle.style.flexShrink = 0;
            toggle.style.marginTop = 0;
            toggle.style.marginBottom = 0;
            toggle.RegisterCallback<PointerDownEvent>(evt => evt.StopPropagation());
            toggle.RegisterValueChangedCallback(evt => checkToggledAction((T)cell.userData));

            cell.Add(toggle);

            if (bHasIcon)
                cell.Add(MakeCellIcon());

            cell.Add(MakeCellLabel(mainLabelName));
            cell.Add(MakeSecondaryLabel());

            return cell;
        }

        internal static void BindCheckableCell<T>(
            VisualElement cell,
            T row,
            bool? isChecked,
            string mainLabelName,
            bool bHasIcon,
            PlasticTableCell cellData,
            bool bIsRowHighlighted) where T : class
        {
            cell.userData = row;

            Toggle toggle = cell.Q<Toggle>(CHECK_TOGGLE_NAME);
            toggle.SetValueWithoutNotify(isChecked == true);
            toggle.showMixedValue = !isChecked.HasValue;

            if (bHasIcon)
                BindCellIcon(cell, cellData);

            BindCellLabels(cell, mainLabelName, cellData, bIsRowHighlighted);
        }

        internal static VisualElement MakeCellContainer()
        {
            VisualElement cell = new VisualElement();
            cell.style.flexDirection = FlexDirection.Row;
            cell.style.flexGrow = 1;
            cell.style.flexShrink = 1;
            cell.style.minWidth = 0;
            cell.style.paddingRight = CELL_PADDING_RIGHT;
            cell.style.overflow = Overflow.Hidden;

            return cell;
        }

        static Label MakeCellLabel(string name)
        {
            Label label = new Label() { name = name };
            label.RegisterCallback<GeometryChangedEvent>(OnCellLabelGeometryChanged);
            return label;
        }

        static Label MakeSecondaryLabel()
        {
            Label label = new Label() { name = SECONDARY_LABEL_NAME };
            label.style.flexShrink = 1;
            label.style.minWidth = 0;
            label.style.marginLeft = 0;
            label.style.paddingLeft = SECONDARY_LABEL_PADDING_LEFT;
            label.style.unityTextAlign = TextAnchor.MiddleLeft;
            label.style.whiteSpace = WhiteSpace.NoWrap;
            label.style.overflow = Overflow.Hidden;
            return label;
        }

        internal static VisualElement MakeCellIcon()
        {
            VisualElement iconContainer = new VisualElement();
            iconContainer.style.width = CELL_ICON_SIZE;
            iconContainer.style.height = CELL_ICON_SIZE;
            iconContainer.style.flexShrink = 0;
            iconContainer.style.alignSelf = Align.Center;
            iconContainer.style.alignItems = Align.Center;
            iconContainer.style.justifyContent = Justify.Center;

            Image icon = new Image()
            {
                name = ICON_IMAGE_NAME,
                scaleMode = ScaleMode.ScaleToFit
            };
            icon.style.width = CELL_ICON_IMAGE_SIZE;
            icon.style.height = CELL_ICON_IMAGE_SIZE;

            Image overlayIcon = new Image()
            {
                name = OVERLAY_ICON_IMAGE_NAME,
                scaleMode = ScaleMode.ScaleToFit
            };
            overlayIcon.style.position = Position.Absolute;
            overlayIcon.style.left = OVERLAY_ICON_OFFSET_X;
            overlayIcon.style.top = OVERLAY_ICON_OFFSET_Y;
            overlayIcon.style.width = OVERLAY_ICON_SIZE;
            overlayIcon.style.height = OVERLAY_ICON_SIZE;

            iconContainer.Add(icon);
            iconContainer.Add(overlayIcon);

            return iconContainer;
        }

        internal static void BindCellIcon(VisualElement cell, PlasticTableCell cellData)
        {
            float iconSize = cellData.IconSize > 0 ? cellData.IconSize : CELL_ICON_IMAGE_SIZE;
            Color iconTint = cellData.MainColor == PlasticTableCell.ColorType.Disabled ?
                new Color(1, 1, 1, UnityStyles.Colors.DisabledColorFactor) :
                Color.white;

            Image icon = cell.Q<Image>(ICON_IMAGE_NAME);
            icon.image = cellData.Icon;
            icon.style.width = iconSize;
            icon.style.height = iconSize;
            icon.tintColor = iconTint;
            icon.parent.tooltip = cellData.IconTooltip;
            icon.parent.SetVisible(cellData.Icon != null);

            Image overlayIcon = cell.Q<Image>(OVERLAY_ICON_IMAGE_NAME);
            overlayIcon.image = cellData.OverlayIcon;
            overlayIcon.tintColor = iconTint;
            overlayIcon.SetVisible(cellData.OverlayIcon != null);
        }

        internal static int GetBadgeCellIndex(VisualElement badgeCell)
        {
            if (!(badgeCell.userData is int))
                return NO_BADGE_CELL_INDEX;

            return (int)badgeCell.userData;
        }

        static void BindCellBadge(VisualElement cell, PlasticTableCell cellData)
        {
            BadgePanel badge = cell.Q<BadgePanel>(BADGE_NAME);
            badge.SetData(cellData.BadgeIcon, cellData.BadgeText, cellData.BadgeColor);
            badge.style.width = cellData.BadgeWidth > 0 ?
                new StyleLength(cellData.BadgeWidth) : new StyleLength(StyleKeyword.Auto);
        }

        static void BindCellLabels(
            VisualElement cell,
            string mainLabelName,
            PlasticTableCell cellData,
            bool bIsRowHighlighted)
        {
            Label mainLabel = cell.Q<Label>(mainLabelName);
            BindCellLabel(mainLabel, cellData, bIsRowHighlighted);

            bool bHasSecondaryText = !string.IsNullOrEmpty(cellData.SecondaryText);

            Label secondaryLabel = cell.Q<Label>(SECONDARY_LABEL_NAME);
            secondaryLabel.SetVisible(bHasSecondaryText);
            secondaryLabel.text = cellData.SecondaryText;
            secondaryLabel.style.color = GetLabelColor(
                cellData.SecondaryStyle, cellData.SecondaryColor, bIsRowHighlighted);
            secondaryLabel.style.unityFontStyleAndWeight =
                GetLabelFontStyle(cellData.SecondaryStyle);
            secondaryLabel.userData = cellData;

            if (bHasSecondaryText)
                mainLabel.style.flexShrink = 0;
        }

        static void BindCellLabel(
            Label label,
            PlasticTableCell cellData,
            bool bIsRowHighlighted)
        {
            label.style.unityTextAlign = GetTextAnchor(cellData.TextAlignment);
            label.style.color = GetLabelColor(
                cellData.MainStyle, cellData.MainColor, bIsRowHighlighted);
            label.style.unityFontStyleAndWeight = GetLabelFontStyle(cellData.MainStyle);
            label.userData = cellData;

            if (cellData.Trimming != PlasticTableCell.TextTrimming.Path)
            {
                ResetPathTrimmingStyles(label);
                ApplyAlignmentStyles(label, cellData.TextAlignment);

                label.text = cellData.MainText;
                label.tooltip = cellData.Tooltip;
                return;
            }

            ApplyPathTrimmingStyles(label);
            ApplyPathTrimming(label, cellData);
        }

        internal static void UpdateCellLabelColors(VisualElement row, bool bIsRowHighlighted)
        {
            row.Query<Label>().ForEach(label =>
            {
                PlasticTableCell cellData = label.userData as PlasticTableCell;

                if (cellData == null)
                    return;

                bool bIsSecondaryLabel = label.name == SECONDARY_LABEL_NAME;

                label.style.color = GetLabelColor(
                    bIsSecondaryLabel ? cellData.SecondaryStyle : cellData.MainStyle,
                    bIsSecondaryLabel ? cellData.SecondaryColor : cellData.MainColor,
                    bIsRowHighlighted);
            });
        }

        static bool HasBadgeRender(PlasticTableColumn column)
        {
            foreach (PlasticTableColumn.Render renderType in column.RenderTypes)
            {
                if (renderType == PlasticTableColumn.Render.Badge)
                    return true;
            }

            return false;
        }

        static VisualElement MakeTextCell(string columnName)
        {
            VisualElement cell = MakeCellContainer();

            cell.Add(MakeCellLabel(GetCellLabelName(columnName)));
            cell.Add(MakeSecondaryLabel());

            return cell;
        }

        static VisualElement MakeIconAndTextCell(string columnName)
        {
            VisualElement cell = MakeCellContainer();

            cell.Add(MakeCellIcon());
            cell.Add(MakeCellLabel(GetCellLabelName(columnName)));
            cell.Add(MakeSecondaryLabel());

            return cell;
        }

        static VisualElement MakeBadgeCell(string columnName)
        {
            VisualElement cell = MakeCellContainer();
            cell.name = BADGE_CELL_NAME;

            BadgePanel badge = new BadgePanel() { name = BADGE_NAME };
            badge.style.marginRight = BADGE_MARGIN_RIGHT;

            cell.Add(badge);
            cell.Add(MakeCellIcon());
            cell.Add(MakeCellLabel(GetCellLabelName(columnName)));
            cell.Add(MakeSecondaryLabel());

            return cell;
        }

        static void ApplyAlignmentStyles(Label label, PlasticTableCell.Alignment alignment)
        {
            if (alignment == PlasticTableCell.Alignment.Left)
                return;

            label.style.flexGrow = 1;
        }

        static void ApplyPathTrimmingStyles(Label label)
        {
            label.style.flexGrow = 1;
            label.style.flexShrink = 1;
            label.style.flexBasis = 0;
            label.style.minWidth = 0;
            label.style.whiteSpace = WhiteSpace.NoWrap;
            label.style.overflow = Overflow.Hidden;
        }

        static void ResetPathTrimmingStyles(Label label)
        {
            label.style.flexGrow = StyleKeyword.Null;
            label.style.flexShrink = StyleKeyword.Null;
            label.style.flexBasis = StyleKeyword.Null;
            label.style.minWidth = StyleKeyword.Null;
            label.style.whiteSpace = StyleKeyword.Null;
            label.style.overflow = StyleKeyword.Null;
        }

        static void OnCellLabelGeometryChanged(GeometryChangedEvent evt)
        {
            if (evt.oldRect.width == evt.newRect.width)
                return;

            Label label = (Label)evt.target;

            PlasticTableCell cellData = label.userData as PlasticTableCell;

            if (cellData == null || cellData.Trimming != PlasticTableCell.TextTrimming.Path)
                return;

            ApplyPathTrimming(label, cellData);
        }

        static void ApplyPathTrimming(Label label, PlasticTableCell cellData)
        {
            float availableWidth = label.contentRect.width;

            if (label.panel == null || float.IsNaN(availableWidth) || availableWidth <= 0)
            {
                label.text = cellData.MainText;
                label.tooltip = cellData.Tooltip;
                return;
            }

            bool bWasTrimmed;
            label.text = PathTrimming.TruncatePath(
                cellData.MainText,
                availableWidth,
                new LabelCalcTextSize(label),
                out bWasTrimmed);

            label.tooltip = bWasTrimmed ? cellData.MainText : cellData.Tooltip;
        }

        static StyleColor GetLabelColor(
            PlasticTableCell.StyleType style,
            PlasticTableCell.ColorType color,
            bool bIsRowHighlighted)
        {
            if (bIsRowHighlighted)
                return new StyleColor(StyleKeyword.Null);

            if (color == PlasticTableCell.ColorType.Red)
                return UnityStyles.Colors.TreeRedLabel;

            if (color == PlasticTableCell.ColorType.Green)
                return UnityStyles.Colors.TreeGreenLabel;

            if (color == PlasticTableCell.ColorType.Disabled)
                return UnityStyles.Colors.DefaultTextDisabled;

            if (style == PlasticTableCell.StyleType.Lighter)
                return UnityStyles.Colors.SecondaryLabel;

            if (style == PlasticTableCell.StyleType.Description)
                return UnityStyles.Colors.TreeDescriptionLabel;

            return UnityStyles.Colors.TreeLabel;
        }

        static StyleEnum<FontStyle> GetLabelFontStyle(PlasticTableCell.StyleType style)
        {
            if (style == PlasticTableCell.StyleType.Bold)
                return FontStyle.Bold;

            return new StyleEnum<FontStyle>(StyleKeyword.Null);
        }

        static TextAnchor GetTextAnchor(PlasticTableCell.Alignment alignment)
        {
            switch (alignment)
            {
                case PlasticTableCell.Alignment.Center:
                    return TextAnchor.MiddleCenter;
                case PlasticTableCell.Alignment.Right:
                    return TextAnchor.MiddleRight;
                default:
                    return TextAnchor.MiddleLeft;
            }
        }

        const int NO_BADGE_CELL_INDEX = -1;
        const int CELL_ICON_SIZE = 20;
        const int CELL_ICON_IMAGE_SIZE = 16;
        const int CELL_PADDING_RIGHT = 2;
        const int SECONDARY_LABEL_PADDING_LEFT = 4;
        const int OVERLAY_ICON_SIZE = 16;
        const int OVERLAY_ICON_OFFSET_X = 6;
        const int OVERLAY_ICON_OFFSET_Y = 6;
        const int BADGE_MARGIN_RIGHT = 5;
    }
}
