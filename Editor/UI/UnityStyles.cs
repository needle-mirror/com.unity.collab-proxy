using System;
using System.Collections.Generic;
using System.ComponentModel;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;
#if UNITY_6000_2_OR_NEWER
using TreeView = UnityEditor.IMGUI.Controls.TreeView<int>;
#endif

namespace Unity.PlasticSCM.Editor.UI
{
    // Assumption: Members are called from an OnGUI method ( otherwise style composition will fail)
    internal static class UnityStyles
    {
        internal static void Initialize(
            Action uvcsWindowRepaint)
        {
            mUVCSWindowRepaint = uvcsWindowRepaint;

            mLazyBackgroundStyles.Add(SplitterIndicator);
            mLazyBackgroundStyles.Add(UVCSWindow.ActiveTabUnderline);
            mLazyBackgroundStyles.Add(Notification.GreenNotification);
            mLazyBackgroundStyles.Add(Notification.RedNotification);
            mLazyBackgroundStyles.Add(Inspector.HeaderBackgroundStyle);
            mLazyBackgroundStyles.Add(Inspector.HeaderBackgroundUnderlineStyle);
            mLazyBackgroundStyles.Add(Inspector.DisabledHeaderBackgroundUnderlineStyle);
        }

        internal static class Colors
        {
            internal static Color Transparent = new Color(255f / 255, 255f / 255, 255f / 255, 0f / 255);
            internal static Color GreenBackground = new Color(34f / 255, 161f / 255, 63f / 255);

            internal static Color ImageForeground = EditorGUIUtility.isProSkin ?
                new Color(188f / 255, 188f / 255, 188f / 255) :
                new Color(75f / 255, 75f / 255, 75f / 255);

            internal static Color DefaultText = EditorGUIUtility.isProSkin ?
                new Color(210f / 255, 210f / 255, 210f / 255) :
                new Color(9f / 255, 9f / 255, 9f / 255);

            internal const float DisabledColorFactor = 0.4f;

            internal static Color DefaultTextDisabled =
                new Color(DefaultText.r, DefaultText.g, DefaultText.b, DisabledColorFactor);
            internal static Color RedText = EditorGUIUtility.isProSkin ?
                new Color(255f / 255, 102f / 255, 102f / 255) :
                new Color(194f / 255, 51f / 255, 62f / 255);
            internal static Color GreenText = new Color(0f / 255, 100f / 255, 0f / 255);
            internal static Color Red = new Color(194f / 255, 51f / 255, 62f / 255);
            internal static Color Warning = new Color(255f / 255, 255f / 255, 176f / 255);
            internal static Color WarningMessageText = Color.black;
            internal static Color Splitter = new Color(100f / 255, 100f / 255, 100f / 255);
            internal static Color BarBorder = EditorGUIUtility.isProSkin ?
                (Color)new Color32(35, 35, 35, 255) :
                (Color)new Color32(153, 153, 153, 255);
            internal static Color BannerBorder = EditorGUIUtility.isProSkin ?
                (Color)new Color32(35, 35, 35, 255) :
                (Color)new Color32(169, 169, 169, 255);
            internal static Color DarkGray = new Color(88f / 255, 88f / 255, 88f / 255);

            internal static Color CountBadgeBackground = EditorGUIUtility.isProSkin ?
                new Color(95f / 255, 95f / 255, 95f / 255) :
                new Color(154f / 255, 154f / 255, 154f / 255);

            internal static Color InspectorHeaderBackground = EditorGUIUtility.isProSkin ?
                new Color(60f / 255, 60f / 255, 60f / 255) :
                new Color(202f / 255, 202f / 255, 202f / 255);

            internal static Color InspectorHeaderBackgroundDisabled = EditorGUIUtility.isProSkin ?
                new Color(58f / 255, 58f / 255, 58f / 255) :
                new Color(199f / 255, 199f / 255, 199f / 255);

            internal static Color TabUnderline = new Color(58f / 255, 121f / 255, 187f / 255);
            internal static Color Link = EditorGUIUtility.isProSkin ?
                new Color32(129, 180, 255, 255) :
                new Color32(0, 60, 136, 255);

            internal static LazyColor Label = new LazyColor(() => EditorStyles.label.normal.textColor);

            internal static Color Paragraph = EditorGUIUtility.isProSkin ?
                new Color32(180, 180, 180, 235) :
                new Color32(0, 0, 0, 235);

            internal static Color SecondaryLabel = EditorGUIUtility.isProSkin ?
                new Color(165f / 255, 165f / 255, 165f / 255) :
                new Color(70f / 255, 70f / 255, 70f / 255);

            internal static Color TreeLabel = EditorGUIUtility.isProSkin ?
                new Color(196f / 255, 196f / 255, 196f / 255) :
                new Color(9f / 255, 9f / 255, 9f / 255);

            internal static Color TreeDescriptionLabel = EditorGUIUtility.isProSkin ?
                new Color(138f / 255, 138f / 255, 138f / 255) :
                new Color(62f / 255, 62f / 255, 62f / 255);

            internal static Color TreeGreenLabel = EditorGUIUtility.isProSkin ?
                new Color(70f / 255, 162f / 255, 70f / 255) :
                new Color(0f / 255, 115f / 255, 0f / 255);

            internal static Color TreeRedLabel = EditorGUIUtility.isProSkin ?
                new Color(255f / 255, 83f / 255, 74f / 255) :
                new Color(255f / 255, 50f / 255, 37f / 255);

            internal static Color SidebarLabel = EditorGUIUtility.isProSkin ?
                new Color(176f / 255, 176f / 255, 176f / 255) :
                new Color(36f / 255, 36f / 255, 36f / 255);

            internal static Color BackgroundBar = EditorGUIUtility.isProSkin ?
                new Color(35f / 255, 35f / 255, 35f / 255) :
                new Color(160f / 255, 160f / 255, 160f / 255);

            internal static Color NotificationPanelBackground = EditorGUIUtility.isProSkin ?
                new Color(47f / 255, 47f / 255, 47f / 255) :
                new Color(175f / 255, 175f / 255, 175f / 255);

            internal static Color TreeViewBackground = EditorGUIUtility.isProSkin ?
               new Color(48f / 255, 48f / 255, 48f / 255) :
               new Color(194f / 255, 194f / 255, 194f / 255);

            internal static Color TreeViewAlternateRowBackground = EditorGUIUtility.isProSkin ?
               new Color(63f / 255, 63f / 255, 63f / 255) :
               new Color(202f / 255, 202f / 255, 202f / 255);

            internal static Color DefaultBackground = EditorGUIUtility.isProSkin ?
               new Color(56f / 255, 56f / 255, 56f / 255) :
               new Color(200f / 255, 200f / 255, 200f / 255);

            internal static Color ToolbarBackground = EditorGUIUtility.isProSkin ?
               new Color(60f / 255, 60f / 255, 60f / 255) :
               new Color(160f / 255, 160f / 255, 160f / 255);

            internal static Color ColumnsBackground = EditorGUIUtility.isProSkin ?
              new Color(56f / 255, 56f / 255, 56f / 255) :
              new Color(221f / 255, 221f / 255, 221f / 255);

            internal static Color BackgroundLighter = EditorGUIUtility.isProSkin ?
                new Color(51f / 255, 51f / 255, 51f / 255) :
                new Color(190f / 255, 190f / 255, 190f / 255);

            internal static Color FooterBarBackground = EditorGUIUtility.isProSkin ?
                new Color(64f / 255, 64f / 255, 64f / 255) :
                new Color(207f / 255, 207f / 255, 207f / 255);

            internal static Color SelectedUnfocusedTextBackground = EditorGUIUtility.isProSkin ?
                new Color(77f / 255, 77f / 255, 77f / 255) :
                new Color(174f / 255, 174f / 255, 174f / 255);

            internal static Color SelectedFocusedTextBackground = EditorGUIUtility.isProSkin ?
                new Color(44f / 255, 93f / 255, 135f / 255) :
                new Color(58f / 255, 114f / 255, 176f / 255);

            internal static Color PopupListBackground = EditorGUIUtility.isProSkin ?
                new Color(56f / 255, 56f / 255, 56f / 255) :
                new Color(200f / 255, 200f / 255, 200f / 255);

            internal static Color PopupItemHoverBackground = EditorGUIUtility.isProSkin ?
                new Color(62f / 255, 95f / 255, 150f / 255) :
                new Color(62f / 255, 125f / 255, 231f / 255);

            internal static Color SearchMatchTextBackground =
                new Color(61f / 255, 128f / 255, 223f / 255, 166f / 255);

            internal static Color SelectedFocusedDropLineBackground =
                new Color(55f / 255, 82f / 255, 204f / 255);

            internal static Color SelectedFocusedDropLabelBackground = EditorGUIUtility.isProSkin ?
                new Color(255f / 255, 255f / 255, 255f / 255, 0f / 255) :
                new Color(194f / 255, 212f / 255, 247f / 255);

            internal static Color LineSelectionText =
                new Color(255f / 255, 255f / 255, 255f / 255);

            internal static Color SelectedIcon = new Color(0.85f, 0.9f, 1f);

            internal static Color ToggleOffText = EditorGUIUtility.isProSkin ?
                new Color(131f / 255, 131f / 255, 131f / 255) :
                new Color(151f / 255, 151f / 255, 151f / 255);

            internal static Color ToggleHoverText = EditorGUIUtility.isProSkin ?
                new Color(129f / 255, 180f / 255, 255f / 255) :
                new Color(7f / 255, 68f / 255, 146f / 255);

            internal static Color HoverBackgroundColor = EditorGUIUtility.isProSkin
                ? new Color(1f, 1f, 1f, 0.06f)
                : new Color(0f, 0f, 0f, 0.06f);

            internal static Color OverlayProgressBackgroundColor = EditorGUIUtility.isProSkin ?
                new Color(0.133f, 0.133f, 0.133f, 0.4f) :
                new Color(0.8f, 0.8f, 0.8f, 0.4f);

            // see EditorGUI.kSplitLineSkinnedColor
            internal static Color SplitLineColor = EditorGUIUtility.isProSkin ?
                new Color(0.12f, 0.12f, 0.12f, 1.333f) :
                new Color(0.6f, 0.6f, 0.6f, 1.333f);

            internal static class MergeRequests
            {
                internal static Color DraftColor = DefaultText;

                internal static Color OpenColor = EditorGUIUtility.isProSkin ?
                    new Color(20f / 255, 211f / 255, 104f / 255) :
                    new Color(75f / 255, 142f / 255, 86f / 255);

                internal static Color ClosedColor = EditorGUIUtility.isProSkin ?
                    new Color(255f / 255, 154f / 255, 148f / 255) :
                    new Color(175f / 255, 87f / 255, 82f / 255);

                internal static Color MergedColor = EditorGUIUtility.isProSkin ?
                    new Color(179f / 255, 140f / 255, 204f / 255) :
                    new Color(170f / 255, 135f / 255, 196f / 255);
            }

            internal static class BranchExplorer
            {
                internal static Color ControlBackgroundColor = EditorGUIUtility.isProSkin ?
                    new Color(0.1882f, 0.1882f, 0.1882f) :
                    new Color(0.7843f, 0.7843f, 0.7843f);

                internal static Color ColumnBackgroundColor = EditorGUIUtility.isProSkin ?
                    new Color(0.2f, 0.2f, 0.2f) :
                    new Color(0.7607f, 0.7607f, 0.7607f);

                internal static Color ColumnHeaderBackgroundColor = EditorGUIUtility.isProSkin ?
                    new Color(0.2196f, 0.2196f, 0.2196f) :
                    new Color(0.886275f, 0.886275f, 0.886275f);

                internal static Color BranchDefaultColor = EditorGUIUtility.isProSkin ?
                    new Color(0.345098f, 0.603922f, 0.725490f) :
                    new Color(0.188235f, 0.513725f, 0.658824f);

                internal static Color ChangesetDefaultColor = EditorGUIUtility.isProSkin ?
                    new Color(0.345098f, 0.603922f, 0.725490f) :
                    new Color(0.188235f, 0.513725f, 0.658824f);

                internal static Color ParentLinkColor = EditorGUIUtility.isProSkin ?
                    new Color(0.345098f, 0.603922f, 0.725490f) :
                    new Color(0.188235f, 0.513725f, 0.658824f);

                internal static Color LabelColor = EditorGUIUtility.isProSkin ?
                    new Color(0.423529f, 0.823529f, 0.752941f) :
                    new Color(0.290196f, 0.780392f, 0.694118f);

                internal static Color SingleSelectedObjectColor = EditorGUIUtility.isProSkin ?
                    new Color(0.000000f, 0.690196f, 0.313725f) :
                    new Color(0.000000f, 0.690196f, 0.313725f);

                internal static Color MultipleSelectedObjectsColor = EditorGUIUtility.isProSkin ?
                    new Color(0.752941f, 0.290196f, 0.615686f) :
                    new Color(0.752941f, 0.290196f, 0.615686f);

                internal static Color CurrentSearchResultColor = EditorGUIUtility.isProSkin ?
                    new Color(0.9f, 0.45f, 0.2f) :
                    new Color(0.952941f, 0.588235f, 0.027451f);

                internal static Color SearchResultColor = EditorGUIUtility.isProSkin ?
                    new Color(0.7f, 0.6f, 0.3f) :
                    new Color(0.952941f, 0.870588f, 0.027451f);

                internal static Color ChangesetBaseContributorColor = EditorGUIUtility.isProSkin ?
                    new Color(0.611765f, 0.541176f, 0.380392f) :
                    new Color(1.000000f, 0.929412f, 0.752941f);

                internal static Color ChangesetSrcContributorColor = EditorGUIUtility.isProSkin ?
                    new Color(0.501961f, 0.529412f, 0.662745f) :
                    new Color(0.827451f, 0.886275f, 0.941176f);

                internal static Color ChangesetDstContributorColor = EditorGUIUtility.isProSkin ?
                    new Color(0.000000f, 0.450980f, 0.427451f) :
                    new Color(0.862745f, 0.988235f, 0.745098f);

                internal static Color MergeLinkColor = EditorGUIUtility.isProSkin ?
                    new Color(0.35f, 0.6f, 0.5f) :
                    new Color(0.000000f, 0.690196f, 0.313725f);

                internal static Color MergeLinkSelectedColor = EditorGUIUtility.isProSkin ?
                    new Color(0.4f, 0.8f, 0.6f) :
                    new Color(0.000000f, 0.560784f, 0.243137f);

                internal static Color CherryPickLinkColor = EditorGUIUtility.isProSkin ?
                    new Color(0.5f, 0.45f, 0.55f) :
                    new Color(0.666667f, 0.529412f, 0.768627f);

                internal static Color CherryPickLinkSelectedColor = EditorGUIUtility.isProSkin ?
                    new Color(0.7f, 0.55f, 0.8f) :
                    new Color(0.556863f, 0.400000f, 0.674510f);

                internal static Color SubstractiveLinkColor = EditorGUIUtility.isProSkin ?
                    new Color(0.6f, 0.35f, 0.35f) :
                    new Color(0.800000f, 0.309804f, 0.317647f);

                internal static Color SubstractiveLinkSelectedColor = EditorGUIUtility.isProSkin ?
                    new Color(0.85f, 0.45f, 0.45f) :
                    new Color(0.690196f, 0.200000f, 0.211765f);

                internal static Color CaptionBackgroundColor = EditorGUIUtility.isProSkin ?
                    new Color(0.262745f, 0.262745f, 0.262745f, 0.7f) :
                    new Color(0.921569f, 0.921569f, 0.921569f, 0.7f);

                internal static Color CaptionBorderColor = EditorGUIUtility.isProSkin ?
                    new Color(0.102f, 0.102f, 0.102f) :
                    new Color(0.855f, 0.855f, 0.855f);
            }

            internal static class ImageDiff
            {
                internal static Color CheckerBoardLightBackgroundColor = EditorGUIUtility.isProSkin ?
                    new Color32(102, 102, 102, 255) :
                    new Color32(255, 255, 255, 255);

                internal static Color CheckerBoardDarkBackgroundColor = EditorGUIUtility.isProSkin ?
                    new Color32(71, 71, 71, 255) :
                    new Color32(203, 203, 203, 255);

                internal static Color LeftImageBorderColor = EditorGUIUtility.isProSkin ?
                    new Color32(70, 162, 70, 255) :
                    new Color32(0, 115, 0, 255);

                internal static Color RightImageBorderColor = EditorGUIUtility.isProSkin ?
                    new Color32(255, 83, 74, 255) :
                    new Color32(255, 50, 37, 255);

                internal static Color SwipeHandleBackgroundColor =
                    new Color32(255, 255, 255, 255);

                internal static Color SwipeHandleBorderColor = EditorGUIUtility.isProSkin ?
                    new Color32(58, 121, 187, 255) :
                    new Color32(58, 114, 176, 255);
            }

            internal static class Diff
            {
                internal static Color InfoColor = EditorGUIUtility.isProSkin
                    ? new Color(36f / 255, 83f / 255, 120f / 255)
                    : new Color(255f / 255, 249f / 255, 210f / 255);

                internal static Color DiffSplitterBackgroundColor = EditorGUIUtility.isProSkin
                    ? new Color(54f / 255f, 54f / 255f, 54f / 255f)
                    : new Color(200f / 255, 200f / 255, 200f / 255);

                internal static class BigFile
                {
                    internal static Color YellowBackgroundColor = EditorGUIUtility.isProSkin
                        ? new Color32(82, 72, 40, 255)
                        : new Color32(254, 249, 230, 255);

                    internal static Color BlueBackgroundColor = EditorGUIUtility.isProSkin
                        ? new Color32(43, 68, 85, 255)
                        : new Color32(232, 243, 255, 255);

                    internal static Color GreenBackgroundColor = EditorGUIUtility.isProSkin
                        ? new Color32(51, 78, 56, 130)
                        : new Color32(229, 245, 232, 255);
                }

                internal static class ActionBar
                {
                    internal static Color ButtonNormal = EditorGUIUtility.isProSkin
                        ? new Color(0.7f, 0.7f, 0.7f, 1f)
                        : new Color(0.4f, 0.4f, 0.4f, 1f);

                    internal static Color ButtonHovered = EditorGUIUtility.isProSkin
                        ? new Color(0.2f, 0.6f, 0.9f, 1f)
                        : new Color(0.1f, 0.45f, 0.78f, 1f);

                    internal static Color ButtonClicked = EditorGUIUtility.isProSkin
                        ? new Color(0.0f, 0.47f, 0.84f, 1f)
                        : new Color(0.0f, 0.37f, 0.7f, 1f);
                }

                internal static class AssetDiff
                {
                    internal static Color ObjectHeaderBackground = EditorGUIUtility.isProSkin
                        ? new Color32(62, 62, 62, 255)
                        : new Color32(203, 203, 203, 255);

                    internal static Color ObjectHeaderBackgroundHovered = EditorGUIUtility.isProSkin
                        ? new Color32(71, 71, 71, 255)
                        : new Color32(214, 214, 214, 255);

                    internal static Color HeaderBorder = EditorGUIUtility.isProSkin
                        ? new Color32(26, 26, 26, 255)
                        : new Color32(127, 127, 127, 255);

                    internal static Color HeaderBorderLight = EditorGUIUtility.isProSkin
                        ? new Color32(48, 48, 48, 255)
                        : new Color32(186, 186, 186, 255);

                    internal static Color PropertyRowBackground = EditorGUIUtility.isProSkin
                        ? new Color32(56, 56, 56, 255)
                        : new Color32(200, 200, 200, 255);

                    internal static Color EmptyPanelBackground = EditorGUIUtility.isProSkin
                        ? new Color32(52, 52, 52, 255)
                        : new Color32(194, 194, 194, 255);

                    internal static Color ExpanderColor = EditorGUIUtility.isProSkin
                        ? new Color32(108, 108, 108, 255)
                        : new Color32(124, 124, 124, 255);

                    internal static Color ReadonlyFieldBackgroundColor = EditorGUIUtility.isProSkin
                        ? new Color32(52, 52, 52, 255)
                        : new Color32(215, 215, 215, 255);

                    internal static Color ReadonlyToggleTintColor = EditorGUIUtility.isProSkin
                        ? new Color32(255, 255, 255, 185)
                        : new Color32(228, 228, 228, 255);

                    internal static Color AnnotationText = EditorGUIUtility.isProSkin
                        ? new Color32(136, 136, 136, 255)
                        : new Color32(120, 120, 120, 255);

                    internal static Color GutterAdded = EditorGUIUtility.isProSkin
                        ? new Color32(70, 162, 70, 255)
                        : new Color32(0, 130, 0, 255);

                    internal static Color GutterRemoved = EditorGUIUtility.isProSkin
                        ? new Color32(220, 80, 80, 255)
                        : new Color32(194, 51, 62, 255);

                    internal static Color GutterModified = EditorGUIUtility.isProSkin
                        ? new Color32(210, 160, 40, 255)
                        : new Color32(193, 132, 1, 255);

                    internal static Color VectorComponentHighlight = EditorGUIUtility.isProSkin
                        ? new Color32(230, 140, 25, 255)
                        : new Color32(193, 100, 1, 255);

                    internal static Color SearchHighlightBackground = EditorGUIUtility.isProSkin
                        ? new Color32(49, 105, 172, 168)
                        : new Color32(145, 186, 225, 168);
                }
            }
        }

        internal static class Dialog
        {
            internal static readonly LazyStyle MessageTitle = new LazyStyle(() =>
            {
                var style = new GUIStyle(EditorStyles.boldLabel);
                style.contentOffset = new Vector2(0, -5);
                style.wordWrap = true;
                style.fontSize = MODAL_FONT_SIZE + 1;
                return style;
            });

            internal static readonly LazyStyle MessageText = new LazyStyle(() =>
            {
                var style = new GUIStyle(EditorStyles.label);
                style.wordWrap = true;
                style.fontSize = MODAL_FONT_SIZE;
                return style;
            });

            internal static readonly LazyStyle MiniLabelText = new LazyStyle(() =>
            {
                var style = new GUIStyle(EditorStyles.miniLabel);
                style.wordWrap = true;
                return style;
            });

            internal static readonly LazyStyle BoldText = new LazyStyle(() =>
            {
                var style = new GUIStyle(EditorStyles.label);
                style.wordWrap = true;
                style.fontSize = MODAL_FONT_SIZE;
                style.fontStyle = FontStyle.Bold;
                return style;
            });

            internal static readonly LazyStyle Title = new LazyStyle(() =>
            {
                var style = new GUIStyle(EditorStyles.boldLabel);
                style.fontSize = MODAL_FONT_SIZE;
                style.clipping = TextClipping.Overflow;
                return style;
            });

            internal static readonly LazyStyle BoldRadioToggle = new LazyStyle(() =>
            {
                var radioToggleStyle = new GUIStyle(EditorStyles.radioButton);
                radioToggleStyle.fontSize = MODAL_FONT_SIZE;
                radioToggleStyle.fontStyle = FontStyle.Bold;
                radioToggleStyle.clipping = TextClipping.Overflow;
                radioToggleStyle.contentOffset = new Vector2(5, -2);
                return radioToggleStyle;
            });

            internal static readonly LazyStyle EntryLabel = new LazyStyle(() =>
            {
                var style = new GUIStyle(EditorStyles.textField);
                style.wordWrap = true;
                style.fontSize = MODAL_FONT_SIZE;
                style.margin.top += 10;
                return style;
            });

            internal static readonly LazyStyle NormalButton = new LazyStyle(() =>
            {
                var style = new GUIStyle(EditorStyles.miniButton);
                style.alignment = TextAnchor.MiddleCenter;
                style.fixedHeight = 20;
                style.margin.top += 10;
                return style;
            });

            internal static readonly LazyStyle SmallButton = new LazyStyle(() =>
            {
                var style = new GUIStyle(EditorStyles.miniButton);
                style.alignment = TextAnchor.MiddleCenter;
                style.fixedWidth = 18;
                style.fixedHeight = 18;
                style.padding = new RectOffset(0, 0, 0, 0);
                return style;
            });

            internal static readonly LazyStyle ParagraphForMultiLinkLabel = new LazyStyle(() =>
            {
                var style = new GUIStyle(Paragraph);
                style.margin = new RectOffset(0, 0, style.margin.top, style.margin.bottom);
                style.padding = new RectOffset(0, 0, style.padding.top, style.padding.bottom);
                return style;
            });

            internal static readonly LazyStyle LinkForMultiLinkLabel = new LazyStyle(() =>
            {
                var style = new GUIStyle(MultiLinkLabel);
                style.fontSize = ((GUIStyle)Paragraph).fontSize;
                return style;
            });
        }

        internal static class Tree
        {
            internal static readonly LazyStyle IconStyle = new LazyStyle(() =>
            {
                var style = new GUIStyle(EditorStyles.largeLabel);
                style.alignment = TextAnchor.MiddleLeft;
                return style;
            });

            internal static readonly LazyStyle Label = new LazyStyle(() =>
            {
                var style = new GUIStyle(TreeView.DefaultStyles.label);
                style.fontSize = UnityConstants.LABEL_FONT_SIZE;
                style.alignment = TextAnchor.MiddleLeft;
                return style;
            });

            internal static readonly LazyStyle SecondaryLabel = new LazyStyle(() =>
            {
                var style = new GUIStyle(TreeView.DefaultStyles.label);
                style.fontSize = UnityConstants.LABEL_FONT_SIZE;
                style.alignment = TextAnchor.MiddleLeft;

                style.active = new GUIStyleState() { textColor = Colors.SecondaryLabel };
                style.focused = new GUIStyleState() { textColor = Colors.SecondaryLabel };
                style.hover = new GUIStyleState() { textColor = Colors.SecondaryLabel };
                style.normal = new GUIStyleState() { textColor = Colors.SecondaryLabel };

                return style;
            });

            internal static readonly LazyStyle InfoLabel = new LazyStyle(() =>
            {
                var style = new GUIStyle(MultiColumnHeader.DefaultStyles.columnHeader);
                return style;
            });

            internal static readonly LazyStyle SecondaryBoldLabel = new LazyStyle(() =>
            {
                var style = new GUIStyle(SecondaryLabel);
                style.fontStyle = FontStyle.Bold;
                return style;
            });

            internal static readonly LazyStyle RedLabel = new LazyStyle(() =>
            {
                var style = new GUIStyle(Label);
                style.active = new GUIStyleState() { textColor = Colors.Red };
                style.focused = new GUIStyleState() { textColor = Colors.Red };
                style.hover = new GUIStyleState() { textColor = Colors.Red };
                style.normal = new GUIStyleState() { textColor = Colors.Red };
                return style;
            });

            internal static readonly LazyStyle GreenLabel = new LazyStyle(() =>
            {
                var style = new GUIStyle(Label);
                style.active = new GUIStyleState() { textColor = Colors.GreenText };
                style.focused = new GUIStyleState() { textColor = Colors.GreenText };
                style.hover = new GUIStyleState() { textColor = Colors.GreenText };
                style.normal = new GUIStyleState() { textColor = Colors.GreenText };
                return style;
            });

            internal static readonly LazyStyle BoldLabel = new LazyStyle(() =>
            {
                var style = new GUIStyle(TreeView.DefaultStyles.boldLabel);
                style.fontSize = UnityConstants.LABEL_FONT_SIZE;
                style.alignment = TextAnchor.MiddleLeft;
                return style;
            });

            internal static readonly LazyStyle LabelDisabled = new LazyStyle(() =>
            {
                var style = new GUIStyle(TreeView.DefaultStyles.label);
                style.fontSize = UnityConstants.LABEL_FONT_SIZE;
                style.normal.textColor = Colors.DefaultTextDisabled;
                style.active.textColor = Colors.DefaultTextDisabled;
                style.focused.textColor = Colors.DefaultTextDisabled;
                style.hover.textColor = Colors.DefaultTextDisabled;
                style.alignment = TextAnchor.MiddleLeft;
                return style;
            });

            internal static readonly LazyStyle BoldLabelDisabled = new LazyStyle(() =>
            {
                var style = new GUIStyle(TreeView.DefaultStyles.boldLabel);
                style.fontSize = UnityConstants.LABEL_FONT_SIZE;
                style.normal.textColor = Colors.DefaultTextDisabled;
                style.active.textColor = Colors.DefaultTextDisabled;
                style.focused.textColor = Colors.DefaultTextDisabled;
                style.hover.textColor = Colors.DefaultTextDisabled;
                style.alignment = TextAnchor.MiddleLeft;
                return style;
            });

            internal static readonly LazyStyle BoldLabelWithMargin = new LazyStyle(() =>
            {
                var style = new GUIStyle(TreeView.DefaultStyles.boldLabel);
                style.fontSize = UnityConstants.LABEL_FONT_SIZE;
                style.alignment = TextAnchor.MiddleLeft;
                style.contentOffset = new Vector2(5, 0);
                return style;
            });

            internal static readonly LazyStyle LabelRightAligned = new LazyStyle(() =>
            {
                var style = new GUIStyle(TreeView.DefaultStyles.label);
                style.fontSize = UnityConstants.LABEL_FONT_SIZE;
                style.alignment = TextAnchor.MiddleRight;
                return style;
            });

            internal static readonly LazyStyle SecondaryLabelRightAligned = new LazyStyle(() =>
            {
                var style = new GUIStyle(SecondaryLabel);
                style.alignment = TextAnchor.MiddleRight;
                return style;
            });

            internal static readonly LazyStyle SecondaryLabelBoldRightAligned = new LazyStyle(() =>
            {
                var style = new GUIStyle(SecondaryLabelRightAligned);
                style.fontStyle = FontStyle.Bold;
                return style;
            });

            internal static readonly LazyStyle Columns = new LazyStyle(() =>
            {
                var style = new GUIStyle();
                style.normal.background = Images.GetColumnsBackgroundTexture();
                return style;
            });
        }

        // Internal usage. This isn't a public API.
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static class Inspector
        {
            internal static readonly LazyStyle PaneOptions = new LazyStyle(() =>
            {
                GUIStyle result = new GUIStyle(EditorStyles.miniButton);
                result.padding.left = 1;
                result.padding.right = 1;
                return result;
            });

            internal static readonly LazyStyle HeaderBackgroundStyle = new LazyStyle(() =>
            {
                GUIStyle result = new GUIStyle();
                result.normal.background = Images.GetInspectorHeaderBackgroundTexture();
                return result;
            });

            // Internal usage. This isn't a public API.
            [EditorBrowsable(EditorBrowsableState.Never)]
            public static readonly LazyStyle HeaderBackgroundUnderlineStyle = new LazyStyle(() =>
            {
                return CreateUnderlineStyle(
                    Colors.InspectorHeaderBackground,
                    UnityConstants.INSPECTOR_ACTIONS_HEADER_BACK_RECTANGLE_HEIGHT);
            });

            // Internal usage. This isn't a public API.
            [EditorBrowsable(EditorBrowsableState.Never)]
            public static readonly LazyStyle DisabledHeaderBackgroundUnderlineStyle = new LazyStyle(() =>
            {
                return CreateUnderlineStyle(
                    Colors.InspectorHeaderBackgroundDisabled,
                    UnityConstants.INSPECTOR_ACTIONS_HEADER_BACK_RECTANGLE_HEIGHT);
            });
        }

        internal static class ProjectSettings
        {
            internal static readonly LazyStyle ToggleOn = new LazyStyle(() =>
            {
                GUIStyle result = new GUIStyle(Toggle);
                result.hover.textColor = Colors.ToggleHoverText;
                return result;
            });

            internal static readonly LazyStyle FoldoutHeader = new LazyStyle(() =>
            {
                GUIStyle result = new GUIStyle(EditorStyles.foldoutHeader);
                result.fontStyle = FontStyle.Bold;
                result.fontSize = MODAL_FONT_SIZE;
                return result;
            });

            internal static readonly LazyStyle SectionTitle = new LazyStyle(() =>
            {
                GUIStyle result = new GUIStyle(EditorStyles.label);
                result.fontStyle = FontStyle.Bold;
                result.fontSize = MODAL_FONT_SIZE;
                return result;
            });

            internal static readonly LazyStyle Title = new LazyStyle(() =>
            {
                GUIStyle result = new GUIStyle(EditorStyles.label);
                result.fontStyle = FontStyle.Bold;
                result.fontSize = MODAL_FONT_SIZE - 1;
                return result;
            });

            internal static readonly LazyStyle Paragraph = new LazyStyle(() =>
            {
                var style = new GUIStyle(EditorStyles.label);
                style.wordWrap = true;
                style.richText = true;
                style.fontSize = MODAL_FONT_SIZE - 1;
                return style;
            });

            static readonly LazyStyle Toggle = new LazyStyle(() =>
            {
                GUIStyle result = new GUIStyle(EditorStyles.miniButton);
                result.fixedHeight = 22;
                result.fixedWidth = 85;
                result.fontSize = 12;
                return result;
            });
        }

        internal static class UVCSWindow
        {

            internal static readonly LazyStyle ActiveTabUnderline = new LazyStyle(() =>
            {
                return CreateUnderlineStyle(
                    Colors.TabUnderline,
                    UnityConstants.ACTIVE_TAB_UNDERLINE_HEIGHT);
            });

            internal static readonly LazyStyle MiniSecondaryLabelCentered = new LazyStyle(() =>
            {
                var style = new GUIStyle(EditorStyles.miniLabel);
                style.alignment = TextAnchor.MiddleCenter;
                style.hover.textColor = Colors.SecondaryLabel;
                style.normal.textColor = Colors.SecondaryLabel;
                return style;
            });
        }

        internal static class StatusBar
        {
            internal static readonly LazyStyle Icon = new LazyStyle(() =>
            {
                var style = new GUIStyle(EditorStyles.label);
                style.padding.left = 0;
                style.padding.right = 0;
                return style;
            });

            internal static readonly LazyStyle Label = new LazyStyle(() =>
            {
                var style = new GUIStyle(EditorStyles.label);
                return style;
            });
        }

        internal static class DiffPanel
        {
            internal static readonly LazyStyle HeaderLabel = new LazyStyle(() =>
            {
                var style = new GUIStyle(EditorStyles.label);
                style.fontSize = 10;
                style.fontStyle = FontStyle.Bold;
                style.contentOffset = new Vector2(0, 1.5f);
                return style;
            });
        }

        internal static class PropertiesPanel
        {
            internal static readonly LazyStyle Title = new LazyStyle(() =>
            {
                var style = new GUIStyle(EditorStyles.largeLabel);
                style.margin.top = 0;
                style.margin.bottom = 0;
                style.padding.top = 0;
                style.padding.bottom = 0;
                return style;
            });

            internal static readonly LazyStyle TitleLink = new LazyStyle(() =>
            {
                GUIStyle style = new GUIStyle(Title);
                style.normal.textColor = Colors.Link;
                style.hover.textColor = Colors.Link;
                style.active.textColor = Colors.Link;
                return style;
            });

            internal static readonly LazyStyle Description = new LazyStyle(() =>
            {
                GUIStyle style = new GUIStyle(EditorStyles.label);
                style.margin.left = 6;
                style.normal.textColor = Colors.SecondaryLabel;
                style.hover.textColor = Colors.SecondaryLabel;
                return style;
            });

            internal static readonly LazyStyle Comment = new LazyStyle(() =>
            {
                return new GUIStyle(EditorStyles.wordWrappedLabel);
            });

            internal static readonly LazyStyle EmptyComment = new LazyStyle(() =>
            {
                GUIStyle style = new GUIStyle(EditorStyles.wordWrappedLabel);
                style.normal.textColor = Colors.SecondaryLabel;
                style.fontStyle = FontStyle.Italic;
                return style;
            });

            internal static readonly LazyStyle StatusBadge = new LazyStyle(() =>
            {
                GUIStyle style = new GUIStyle(EditorStyles.helpBox);
                style.wordWrap = false;
                style.alignment = TextAnchor.MiddleLeft;
                style.fixedHeight = 20;
                style.padding = new RectOffset(6, 6, 2, 2);
                return style;
            });

            internal static readonly LazyStyle StatusCount = new LazyStyle(() =>
            {
                GUIStyle style = new GUIStyle(EditorStyles.label);
                style.wordWrap = false;
                style.alignment = TextAnchor.MiddleLeft;
                style.fixedHeight = 20;
                return style;
            });

            internal static readonly LazyStyle ReviewerName = new LazyStyle(() =>
            {
                GUIStyle style = new GUIStyle(EditorStyles.label);
                style.wordWrap = false;
                style.alignment = TextAnchor.MiddleLeft;
                style.margin = new RectOffset();
                return style;
            });

            internal static readonly LazyStyle AuthorBadge = new LazyStyle(() =>
            {
                GUIStyle style = new GUIStyle(
                    GUI.skin.FindStyle("CN CountBadge") ?? EditorStyles.helpBox);
                style.fontSize = EditorStyles.miniLabel.fontSize;
                style.fontStyle = FontStyle.Bold;
                style.alignment = TextAnchor.MiddleCenter;
                style.padding = new RectOffset(7, 6, 1, 1);
                style.margin = new RectOffset();
                return style;
            });

            internal static readonly LazyStyle ReviewersEmptyState = new LazyStyle(() =>
            {
                GUIStyle style = new GUIStyle(EmptyComment);
                style.fontStyle = FontStyle.Normal;
                style.alignment = TextAnchor.MiddleLeft;
                return style;
            });
        }

        internal static class PendingChangesTab
        {
            internal static readonly LazyStyle ActionButton = new LazyStyle(() =>
            {
                var style = new GUIStyle(EditorStyles.miniButton);
                style.stretchWidth = false;
                style.fixedHeight = 20;
                return style;
            });

            internal static readonly LazyStyle HeaderLabel = new LazyStyle(() =>
            {
                var style = new GUIStyle(EditorStyles.label);
                style.fontSize = 10;
                style.fontStyle = FontStyle.Bold;
                style.contentOffset = new Vector2(0, 1.5f);
                return style;
            });

            internal static readonly GUIStyle DefaultMultiColumHeader = MultiColumnHeader.DefaultStyles.background;
        }

        internal static class MergeTab
        {
            internal static readonly LazyStyle PendingConflictsLabel = new LazyStyle(() =>
            {
                var style = new GUIStyle(EditorStyles.label);
                style.fontSize = 11;
                style.padding.top = 2;
                style.fontStyle = FontStyle.Bold;
                return style;
            });

            internal static readonly LazyStyle RedPendingConflictsOfTotalLabel = new LazyStyle(() =>
            {
                var style = new GUIStyle(PendingConflictsLabel);
                style.normal = new GUIStyleState() { textColor = Colors.Red };
                style.active = new GUIStyleState() { textColor = Colors.Red };
                style.focused = new GUIStyleState() { textColor = Colors.Red };
                style.hover = new GUIStyleState() { textColor = Colors.Red };
                return style;
            });

            internal static readonly LazyStyle GreenPendingConflictsOfTotalLabel = new LazyStyle(() =>
            {
                var style = new GUIStyle(PendingConflictsLabel);
                style.normal = new GUIStyleState() { textColor = Colors.GreenText };
                style.active = new GUIStyleState() { textColor = Colors.GreenText };
                style.focused = new GUIStyleState() { textColor = Colors.GreenText };
                style.hover = new GUIStyleState() { textColor = Colors.GreenText };
                return style;
            });

            internal static readonly LazyStyle InfoLabel = new LazyStyle(() =>
            {
                var style = new GUIStyle(EditorStyles.label);
                style.fontSize = 11;
                style.padding.top = 2;
                return style;
            });
        }

        internal static class ChangesetsTab
        {
            internal static readonly LazyStyle HeaderLabel = new LazyStyle(() =>
            {
                var style = new GUIStyle(EditorStyles.label);
                style.fontSize = 10;
                style.fontStyle = FontStyle.Bold;
                style.contentOffset = new Vector2(0, 1.5f);
                return style;
            });
        }

        internal static class AttributesPanel
        {
            internal static readonly LazyStyle AttributeLabel = new LazyStyle(() =>
            {
                var style = new GUIStyle(EditorStyles.label);
                style.margin = new RectOffset(2, 2, 2, 2);
                style.padding = new RectOffset(6, 6, 3, 3);
                style.richText = true;
                return style;
            });

            internal static readonly LazyStyle AttributeLabelButton = new LazyStyle(() =>
            {
                var style = new GUIStyle(EditorStyles.iconButton);
                style.margin = new RectOffset(0, 0, 0, 0);
                style.padding = new RectOffset(0, 0, 0, 0);
                return style;
            });

            internal static readonly LazyStyle AttributeLabelRightButton = new LazyStyle(() =>
            {
                var style = new GUIStyle(AttributeLabelButton);
                style.margin.right += 3;
                return style;
            });

            internal static readonly LazyStyle EmptyState = new LazyStyle(() =>
            {
                GUIStyle style = new GUIStyle(PropertiesPanel.EmptyComment);
                style.fontStyle = FontStyle.Normal;
                style.alignment = TextAnchor.MiddleLeft;
                style.padding.bottom += 4;
                return style;
            });

            internal static readonly LazyStyle AddAttributeButton = new LazyStyle(() =>
            {
                var style = new GUIStyle(GUI.skin.button);
                style.fixedHeight = 0;
                style.padding = new RectOffset(6, 6, 2, 2);
                style.margin = new RectOffset(2, 4, 4, 4);
                return style;
            });
        }

        internal static class Notification
        {
            internal static readonly LazyStyle Label = new LazyStyle(() =>
            {
                var style = new GUIStyle(EditorStyles.label);
                style.normal = new GUIStyleState() { textColor = Color.white };
                return style;
            });

            internal static readonly LazyStyle GreenNotification = new LazyStyle(() =>
            {
                var style = new GUIStyle();
                style.wordWrap = true;
                style.margin = new RectOffset();
                style.padding = new RectOffset(4, 4, 2, 2);
                style.stretchWidth = true;
                style.stretchHeight = true;
                style.alignment = TextAnchor.UpperLeft;

                var bg = new Texture2D(1, 1);
                bg.SetPixel(0, 0, Colors.GreenBackground);
                bg.Apply();
                style.normal.background = bg;
                return style;
            });

            internal static readonly LazyStyle RedNotification = new LazyStyle(() =>
            {
                var style = new GUIStyle();
                style.wordWrap = true;
                style.margin = new RectOffset();
                style.padding = new RectOffset(4, 4, 2, 2);
                style.stretchWidth = true;
                style.stretchHeight = true;
                style.alignment = TextAnchor.UpperLeft;

                var bg = new Texture2D(1, 1);
                bg.SetPixel(0, 0, Colors.Red);
                bg.Apply();
                style.normal.background = bg;
                return style;
            });
        }

        internal static class EmptyState
        {
            internal static readonly LazyStyle Label = new LazyStyle(() =>
            {
                var style = new GUIStyle(EditorStyles.label);
                style.alignment = TextAnchor.MiddleCenter;
                style.fontSize = UnityConstants.EMPTY_STATE_FONT_SIZE;
                style.stretchWidth = false;
                style.padding = new RectOffset(
                    UnityConstants.EMPTY_STATE_HORIZONTAL_PADDING,
                    UnityConstants.EMPTY_STATE_HORIZONTAL_PADDING,
                    UnityConstants.EMPTY_STATE_VERTICAL_PADDING,
                    UnityConstants.EMPTY_STATE_VERTICAL_PADDING);
                style.normal.textColor = Colors.DefaultText;
                style.active.textColor = Colors.DefaultText;
                style.focused.textColor = Colors.DefaultText;
                style.hover.textColor = Colors.DefaultText;

                return style;
            });

            internal static readonly LazyStyle LabelForMultiLinkLabel = new LazyStyle(() =>
            {
                var style = new GUIStyle(Label);
                style.margin = new RectOffset(0, 0, style.margin.top, style.margin.bottom);
                style.padding = new RectOffset(0, 0, style.padding.top, style.padding.bottom);
                return style;
            });

            internal static readonly LazyStyle LinkForMultiLinkLabel = new LazyStyle(() =>
            {
                var style = new GUIStyle(MultiLinkLabel);
                style.fontSize = ((GUIStyle)Label).fontSize;
                return style;
            });

            internal static readonly LazyStyle Icon = new LazyStyle(() =>
            {
                var style = new GUIStyle(EditorStyles.label);
                style.alignment = TextAnchor.MiddleCenter;
                style.fixedWidth = 16;
                style.fixedHeight = 16;
                style.contentOffset = new Vector2(0, 3);
                return style;
            });
        }

        internal static class EditorToolbar
        {
            internal static class Button
            {
                internal static readonly LazyStyle AppCmdButton = new LazyStyle(() =>
                {
                    GUIStyle appCommandStyle = new GUIStyle("AppCommand");
                    appCommandStyle.fixedWidth = 0;
                    appCommandStyle.fixedHeight = appCommandStyle.fixedHeight - 1;
                    appCommandStyle.imagePosition = ImagePosition.TextOnly;
                    appCommandStyle.padding = new RectOffset(0, 0, 0, 0);
                    appCommandStyle.margin = new RectOffset(5, 2, 0, 0);
                    return appCommandStyle;
                });

                internal static readonly LazyStyle ButtonText = new LazyStyle(() =>
                {
                    GUIStyle appCommandStyle = new GUIStyle("AppCommand");

                    GUIStyle textStyle = new GUIStyle(EditorStyles.label);
                    textStyle.font = textStyle.font;
                    textStyle.normal.textColor = appCommandStyle.normal.textColor;
                    textStyle.border = appCommandStyle.border;
                    textStyle.margin = new RectOffset(0, 0, 0, 0);
                    textStyle.padding = appCommandStyle.padding;
                    textStyle.alignment = TextAnchor.MiddleCenter;
                    textStyle.fontSize = appCommandStyle.fontSize;
                    textStyle.fontStyle = appCommandStyle.fontStyle;

                    return textStyle;
                });
            }
                }

        internal static class CloudDrive
        {
            internal static readonly LazyStyle Title = new LazyStyle(() =>
            {
                var style = new GUIStyle(EditorStyles.label);
                style.fontSize = 25;
                return style;
            });

            internal static readonly LazyStyle ItemsListLabel = new LazyStyle(() =>
            {
                var style = new GUIStyle(EditorStyles.miniLabel);
                style.alignment = TextAnchor.MiddleCenter;
                return style;
            });

            internal static readonly LazyStyle ItemsListLabelFocused = new LazyStyle(() =>
            {
                var style = new GUIStyle(ItemsListLabel);
                style.normal.textColor = Colors.LineSelectionText;
                return style;
            });

            internal static readonly LazyStyle ItemNameBarLabel = new LazyStyle(() =>
            {
                var style = new GUIStyle(EditorStyles.label);
                style.padding = new RectOffset(2, 2, 2, 2);
                return style;
            });
        }

        internal static readonly LazyStyle ActionToolbar = new LazyStyle(() =>
        {
            var style = new GUIStyle();
            style.padding = new RectOffset(5, 5, 5, 5);
            return style;
        });

        internal static readonly LazyStyle SplitterIndicator = new LazyStyle(() =>
        {
            return CreateUnderlineStyle(
                Colors.Splitter,
                UnityConstants.SPLITTER_INDICATOR_HEIGHT);
        });

        internal static readonly LazyStyle HelpBoxLabel = new LazyStyle(() =>
        {
            var style = new GUIStyle(EditorStyles.label);
            style.fontSize = 10;
            style.wordWrap = true;
            return style;
        });

        internal static readonly LazyStyle HeaderWarningLabel
            = new LazyStyle(() =>
        {
            var style = new GUIStyle(EditorStyles.label);
            style.fontSize = 11;
            return style;
        });

        internal static readonly LazyStyle ProgressLabel = new LazyStyle(() =>
        {
            var style = new GUIStyle(EditorStyles.label);
            style.fontSize = 10;
            return style;
        });

        internal static readonly LazyStyle TextFieldWithWrapping = new LazyStyle(() =>
        {
            var style = new GUIStyle(GetEditorSkin().textArea);
            style.normal = new GUIStyleState() {
                textColor = GetEditorSkin().textArea.normal.textColor,
                background = Images.GetTreeviewBackgroundTexture()
            };

            style.wordWrap = true;
            return style;
        });

        internal static readonly LazyStyle MiniToggle = new LazyStyle(() =>
        {
            var style = new GUIStyle(EditorStyles.boldLabel);
            style.fontSize = MODAL_FONT_SIZE - 1;
            style.clipping = TextClipping.Overflow;
            return style;
        });

        internal static readonly LazyStyle Paragraph = new LazyStyle(() =>
        {
            var style = new GUIStyle(EditorStyles.largeLabel);
            style.wordWrap = true;
            style.richText = true;
            style.fontSize = MODAL_FONT_SIZE;
            return style;
        });

        internal static readonly LazyStyle LinkLabel = new LazyStyle(() =>
        {
            var style = new GUIStyle(EditorStyles.linkLabel);
            style.normal.textColor = Colors.Link;
            return style;
        });

        internal static readonly LazyStyle MultiLinkLabel = new LazyStyle(() =>
        {
            var style = new GUIStyle(EditorStyles.linkLabel);
            style.margin = new RectOffset(0, 0, 3, 3);
            style.stretchWidth = false;
            return style;
        });

        internal static readonly LazyStyle ToolbarButtonLeft = new LazyStyle(() =>
            new GUIStyle("toolbarButtonLeft"));

        internal static readonly LazyStyle ToolbarButtonRight = new LazyStyle(() =>
            new GUIStyle("toolbarButtonRight"));

        internal static readonly LazyStyle LargeButton = new LazyStyle(() =>
            new GUIStyle("largeButton"));

        internal static readonly LazyStyle ControlLabel = new LazyStyle(() =>
        {
            GUIStyle result = new GUIStyle(GetEditorSkin().GetStyle("ControlLabel"));
            if (result.font == null)
                result.font = EditorStyles.standardFont;
            return result;
        });

        internal static readonly LazyStyle CountBadge = new LazyStyle(() =>
        {
            GUIStyle result = new GUIStyle(GetEditorSkin().GetStyle("CN CountBadge"));
            result.fontSize = 10;
            result.fixedHeight = 14;
            result.alignment = TextAnchor.MiddleCenter;
            result.padding.top = 0;
            result.padding.bottom = 0;
            return result;
        });

        static GUISkin GetEditorSkin()
        {
            if (EditorGUIUtility.isProSkin)
                return EditorGUIUtility.GetBuiltinSkin(EditorSkin.Scene);

            return EditorGUIUtility.GetBuiltinSkin(EditorSkin.Inspector);
        }

        static GUIStyle CreateUnderlineStyle(Color color, int height)
        {
            GUIStyle style = new GUIStyle();

            Texture2D pixel = new Texture2D(1, height);

            for (int i = 0; i < height; i++)
                pixel.SetPixel(0, i, color);

            pixel.wrapMode = TextureWrapMode.Repeat;
            pixel.Apply();

            style.normal.background = pixel;
            style.fixedHeight = height;

            return style;
        }

        static void EnsureBackgroundStyles(LazyStyle lazy)
        {
            // The editor cleans the GUIStyleState.background property
            // when entering the edit mode (exiting the play mode)
            // and also in other situations (e.g when you use Zoom app)
            // Because of this, we have to reset them in order to
            // re-instantiate them the next time they're used

            if (!mLazyBackgroundStyles.Contains(lazy))
                return;

            bool needsRepaint = false;

            foreach (LazyStyle style in mLazyBackgroundStyles)
            {
                if (!style.IsInitialized)
                    continue;

                if (style.Value.normal.background != null)
                    continue;

                style.Reset();

                needsRepaint = true;
            }

            if (!needsRepaint)
                return;

            if (mUVCSWindowRepaint != null)
                mUVCSWindowRepaint();
        }

        static List<LazyStyle> mLazyBackgroundStyles = new List<LazyStyle>();

        internal class LazyColor
        {
            internal bool IsInitialized { get; private set; }

            internal Color Value { get; private set; }

            internal LazyColor(Func<Color> builder)
            {
                mBuilder = builder;
                IsInitialized = false;
            }

            public static implicit operator Color(LazyColor lazy)
            {
                if (lazy.IsInitialized)
                {
                    return lazy.Value;
                }

                lazy.Value = lazy.mBuilder();
                lazy.IsInitialized = true;
                return lazy.Value;
            }

            public static implicit operator UnityEngine.UIElements.StyleColor(LazyColor lazy)
            {
                return new UnityEngine.UIElements.StyleColor(lazy);
            }

            readonly Func<Color> mBuilder;
        }

        internal class LazyStyle
        {
            internal bool IsInitialized { get; private set; }

            internal LazyStyle(Func<GUIStyle> builder)
            {
                mBuilder = builder;
                IsInitialized = false;
            }
            internal GUIStyle Value { get; private set; }

            internal void Reset()
            {
                IsInitialized = false;
            }

            // Note: User-defined operator must be declared static and public
            public static implicit operator GUIStyle(LazyStyle lazy)
            {
                if (lazy.IsInitialized)
                {
                    EnsureBackgroundStyles(lazy);
                    return lazy.Value;
                }

                lazy.Value = lazy.mBuilder();
                lazy.IsInitialized = true;
                return lazy.Value;
            }

            readonly Func<GUIStyle> mBuilder;
        }

        static Action mUVCSWindowRepaint;

        internal const int MODAL_FONT_SIZE = 13;
    }
}
