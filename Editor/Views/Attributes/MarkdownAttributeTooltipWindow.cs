using System.Collections.Generic;

using UnityEditor;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.UIElements;

using Codice.Utils;
using Unity.PlasticSCM.Editor.UI.Markdown;
using Unity.PlasticSCM.Editor.UI.Markdown.Parser;

namespace Unity.PlasticSCM.Editor.Views.Attributes
{
    internal class MarkdownAttributeTooltipWindow : EditorWindow
    {
        internal static MarkdownAttributeTooltipWindow Open(
            VisualElement measureHost, Rect chipScreenRect, string value)
        {
            MarkdownAttributeTooltipWindow window =
                CreateInstance<MarkdownAttributeTooltipWindow>();

            window.mChipScreenRect = chipScreenRect;
            window.mScreenBounds = GetScreenBounds(chipScreenRect.center);

            window.BuildComponents();
            window.RegisterEvents();
            window.ShowBlocks(ParseMarkdown.Blocks(value));

            // A popup resized after it is shown paints its first frame blank or stretched
            window.StartMeasure(measureHost);

            return window;
        }

        internal void ShowBlocks(List<MarkdownBlock> blocks)
        {
            mContent.ShowBlocks(blocks);
        }

        internal void CloseWindow()
        {
            // Close throws on a popup that is not shown yet
            if (mMeasureContainer != null)
            {
                DestroyImmediate(this);
                return;
            }

            Close();
        }

        void OnEnable()
        {
            AssemblyReloadEvents.beforeAssemblyReload += OnBeforeAssemblyReload;
            EditorApplication.wantsToQuit += OnWantsToQuit;
        }

        void OnDisable()
        {
            AssemblyReloadEvents.beforeAssemblyReload -= OnBeforeAssemblyReload;
            EditorApplication.wantsToQuit -= OnWantsToQuit;

            if (mContent == null)
                return;

            UnRegisterEvents();

            StopMeasure();

            mContent.OnDisable();
        }

        void CreateGUI()
        {
            if (mContent == null)
                EditorApplication.delayCall += Close;
        }

        void OnBeforeAssemblyReload()
        {
            CloseWindow();
        }

        bool OnWantsToQuit()
        {
            CloseWindow();
            return true;
        }

        void OnContentGeometryChanged(GeometryChangedEvent e)
        {
            if (mMeasureContainer != null)
            {
                ScheduleShowMeasured();
                return;
            }

            Resize(mContent.layout.size);
        }

        void StartMeasure(VisualElement measureHost)
        {
            Vector2 maxWindowSize = GetMaxWindowSize();

            mMeasureContainer = new VisualElement();
            mMeasureContainer.pickingMode = PickingMode.Ignore;
            mMeasureContainer.style.position = Position.Absolute;
            mMeasureContainer.style.left = 0;
            mMeasureContainer.style.top = 0;
            mMeasureContainer.style.width = maxWindowSize.x;
            mMeasureContainer.style.height = maxWindowSize.y;
            mMeasureContainer.style.overflow = Overflow.Hidden;
            mMeasureContainer.style.visibility = Visibility.Hidden;

            mMeasureContainer.Add(mContent);
            measureHost.Add(mMeasureContainer);
        }

        void StopMeasure()
        {
            if (mShowMeasuredItem != null)
            {
                mShowMeasuredItem.Pause();
                mShowMeasuredItem = null;
            }

            if (mMeasureContainer == null)
                return;

            mMeasureContainer.RemoveFromHierarchy();
            mMeasureContainer = null;
        }

        void ScheduleShowMeasured()
        {
            // A table fits its columns on a later layout pass
            if (mShowMeasuredItem == null)
            {
                mShowMeasuredItem = mContent.schedule
                    .Execute(ShowMeasured).StartingIn(SETTLE_DELAY_MS);
                return;
            }

            mShowMeasuredItem.ExecuteLater(SETTLE_DELAY_MS);
        }

        void ShowMeasured()
        {
            Vector2 size = mContent.layout.size;
            EditorWindow focusedWindow = EditorWindow.focusedWindow;

            StopMeasure();

            rootVisualElement.Add(mContent);

            Resize(size);
            ShowPopup();

            // ShowPopup widens a narrow popup to a minimum width, and setting the
            // same size again is ignored, so the size changes before it is restored
            Resize(size + Vector2.one);
            Resize(size);

            if (focusedWindow != null)
                focusedWindow.Focus();
        }

        void Resize(Vector2 windowSize)
        {
            minSize = windowSize;
            maxSize = windowSize;
            position = GetPosition(mChipScreenRect, windowSize, mScreenBounds);
        }

        void RegisterEvents()
        {
            mContent.RegisterCallback<GeometryChangedEvent>(OnContentGeometryChanged);
        }

        void UnRegisterEvents()
        {
            mContent.UnregisterCallback<GeometryChangedEvent>(OnContentGeometryChanged);
        }

        void BuildComponents()
        {
            mContent = new MarkdownTooltipContent();
            mContent.style.position = Position.Absolute;
        }

        static Rect GetScreenBounds(Vector2 screenPoint)
        {
            if (PlatformIdentifier.IsWindows())
                return InternalEditorUtility.GetBoundsOfDesktopAtPoint(screenPoint);

            return EditorGUIUtility.GetMainWindowPosition();
        }

        static Rect GetPosition(Rect chipScreenRect, Vector2 windowSize, Rect screenBounds)
        {
            float x = Mathf.Max(
                screenBounds.x,
                Mathf.Min(chipScreenRect.x, screenBounds.xMax - windowSize.x));

            float yBelow = chipScreenRect.yMax + VERTICAL_OFFSET;

            if (yBelow + windowSize.y <= screenBounds.yMax)
                return new Rect(x, yBelow, windowSize.x, windowSize.y);

            return new Rect(
                x,
                chipScreenRect.y - VERTICAL_OFFSET - windowSize.y,
                windowSize.x,
                windowSize.y);
        }

        static Vector2 GetMaxWindowSize()
        {
            float decoration = 2 * (
                MarkdownTooltipContent.PADDING + MarkdownTooltipContent.BORDER_WIDTH);

            return new Vector2(
                MarkdownTooltipContent.MAX_WIDTH + decoration,
                MarkdownTooltipContent.MAX_HEIGHT + decoration);
        }

        Rect mChipScreenRect;
        Rect mScreenBounds;
        MarkdownTooltipContent mContent;
        VisualElement mMeasureContainer;
        IVisualElementScheduledItem mShowMeasuredItem;

        const float VERTICAL_OFFSET = 2;
        const long SETTLE_DELAY_MS = 50;
    }
}
