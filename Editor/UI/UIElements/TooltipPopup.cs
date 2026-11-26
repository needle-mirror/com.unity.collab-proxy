using System;

using UnityEngine;
using UnityEngine.UIElements;

namespace Unity.PlasticSCM.Editor.UI.UIElements
{
    internal class TooltipPopup
    {
        internal enum PlacementMode
        {
            Pointer,
            BottomEdgeAlignedLeft
        }

        internal bool IsOpen { get { return mContent.style.display.value == DisplayStyle.Flex; } }

        internal TooltipPopup(
            VisualElement host,
            VisualElement content,
            PlacementMode placement,
            Func<bool> updateContentIfAny)
        {
            mHost = host;
            mContent = content;
            mPlacement = placement;
            mUpdateContentIfAny = updateContentIfAny;

            mContent.style.position = Position.Absolute;
            mContent.style.display = DisplayStyle.None;
            mHost.Add(mContent);

            RegisterEvents();
        }

        internal void OnAnchorPointerEntered(
            VisualElement anchor, object anchorKey, Vector2 pointerPosition)
        {
            mPointerPosition = mHost.WorldToLocal(pointerPosition);

            OnAnchorPointerEntered(anchor, anchorKey);
        }

        internal void OnAnchorPointerEntered(VisualElement anchor, object anchorKey)
        {
            mAnchor = anchor;
            mAnchorKey = anchorKey;
            mbIsPointerInAnchor = true;

            mDelayedShow = RunDelayed(mDelayedShow, DelayedShow, DELAYED_SHOW_MS);
        }

        internal void OnAnchorPointerLeft()
        {
            mbIsPointerInAnchor = false;

            mDelayedClose = RunDelayed(mDelayedClose, DelayedClose, DELAYED_CLOSE_MS);
        }

        internal void Close()
        {
            mbIsPointerInAnchor = false;
            mbIsPointerInContent = false;

            Stop(mDelayedShow);
            Stop(mDelayedClose);

            mContent.style.display = DisplayStyle.None;
        }

        internal void Dispose()
        {
            Close();

            UnRegisterEvents();
            mContent.RemoveFromHierarchy();
        }

        internal static float GetTop(Rect anchorRect, float contentHeight, float hostHeight)
        {
            float belowTop = anchorRect.yMax;

            if (belowTop + contentHeight <= hostHeight)
                return belowTop;

            float aboveTop = anchorRect.yMin - contentHeight;

            if (aboveTop >= 0)
                return aboveTop;

            // With no room on either side, the view clips the content instead of
            // moving it over the anchor, where it would cover what the user points at
            float roomBelow = hostHeight - belowTop;
            float roomAbove = anchorRect.yMin;

            return roomBelow >= roomAbove ? belowTop : aboveTop;
        }

        internal static Rect BuildPointerAnchorRect(Vector2 pointerPosition)
        {
            return new Rect(
                pointerPosition.x,
                pointerPosition.y - POINTER_VERTICAL_OFFSET,
                0,
                POINTER_VERTICAL_OFFSET * 2);
        }

        void RegisterEvents()
        {
            mHost.RegisterCallback<PointerMoveEvent>(OnHostPointerMove, TrickleDown.TrickleDown);
            mHost.RegisterCallback<WheelEvent>(OnHostWheel, TrickleDown.TrickleDown);
            mContent.RegisterCallback<PointerEnterEvent>(OnContentPointerEntered);
            mContent.RegisterCallback<PointerLeaveEvent>(OnContentPointerLeft);
            mContent.RegisterCallback<GeometryChangedEvent>(OnContentGeometryChanged);
            mContent.RegisterCallback<ContextualMenuPopulateEvent>(OnContentMenuPopulate);
        }

        void UnRegisterEvents()
        {
            mHost.UnregisterCallback<PointerMoveEvent>(OnHostPointerMove, TrickleDown.TrickleDown);
            mHost.UnregisterCallback<WheelEvent>(OnHostWheel, TrickleDown.TrickleDown);
            mContent.UnregisterCallback<PointerEnterEvent>(OnContentPointerEntered);
            mContent.UnregisterCallback<PointerLeaveEvent>(OnContentPointerLeft);
            mContent.UnregisterCallback<GeometryChangedEvent>(OnContentGeometryChanged);
            mContent.UnregisterCallback<ContextualMenuPopulateEvent>(OnContentMenuPopulate);
        }

        void OnHostPointerMove(PointerMoveEvent e)
        {
            mPointerPosition = mHost.WorldToLocal(e.position);
        }

        void OnHostWheel(WheelEvent e)
        {
            if (!mbIsPointerInAnchor)
                return;

            OnAnchorPointerLeft();
        }

        void OnContentPointerEntered(PointerEnterEvent e)
        {
            mbIsPointerInContent = true;
        }

        void OnContentPointerLeft(PointerLeaveEvent e)
        {
            mbIsPointerInContent = false;

            mDelayedClose = RunDelayed(mDelayedClose, DelayedClose, DELAYED_CLOSE_MS);
        }

        void OnContentGeometryChanged(GeometryChangedEvent e)
        {
            Place();
        }

        void OnContentMenuPopulate(ContextualMenuPopulateEvent e)
        {
            // The host's menu acts on the host selection, not on the content
            e.StopPropagation();
        }

        void DelayedShow()
        {
            if (!mbIsPointerInAnchor && !mbIsPointerInContent)
                return;

            if (IsOpen && mShownAnchor == mAnchor && Equals(mShownAnchorKey, mAnchorKey))
                return;

            if (!mUpdateContentIfAny())
                return;

            mAnchorRect = GetAnchorRect(mPlacement, mHost, mAnchor, mPointerPosition);
            mShownAnchor = mAnchor;
            mShownAnchorKey = mAnchorKey;
            mContent.style.display = DisplayStyle.Flex;
            mContent.BringToFront();
            Place();
        }

        void DelayedClose()
        {
            if (mbIsPointerInAnchor || mbIsPointerInContent)
                return;

            Close();
        }

        void Place()
        {
            Rect hostRect = mHost.contentRect;
            Vector2 contentSize = mContent.layout.size;

            if (float.IsNaN(contentSize.x) || float.IsNaN(contentSize.y))
                contentSize = Vector2.zero;

            float left = Mathf.Min(mAnchorRect.xMin, hostRect.width - contentSize.x);

            mContent.style.left = Mathf.Max(0, left);
            mContent.style.top = GetTop(mAnchorRect, contentSize.y, hostRect.height);
        }

        IVisualElementScheduledItem RunDelayed(
            IVisualElementScheduledItem scheduledItem, Action action, long delayMs)
        {
            if (scheduledItem == null)
                return mContent.schedule.Execute(action).StartingIn(delayMs);

            scheduledItem.ExecuteLater(delayMs);
            return scheduledItem;
        }

        static void Stop(IVisualElementScheduledItem scheduledItem)
        {
            if (scheduledItem == null)
                return;

            scheduledItem.Pause();
        }

        static Rect GetAnchorRect(
            PlacementMode placement,
            VisualElement host,
            VisualElement anchor,
            Vector2 pointerPosition)
        {
            if (placement == PlacementMode.Pointer)
                return BuildPointerAnchorRect(pointerPosition);

            return host.WorldToLocal(anchor.worldBound);
        }

        bool mbIsPointerInAnchor;
        bool mbIsPointerInContent;
        Vector2 mPointerPosition;
        Rect mAnchorRect;
        VisualElement mAnchor;
        object mAnchorKey;
        VisualElement mShownAnchor;
        object mShownAnchorKey;
        IVisualElementScheduledItem mDelayedShow;
        IVisualElementScheduledItem mDelayedClose;

        readonly VisualElement mHost;
        readonly VisualElement mContent;
        readonly PlacementMode mPlacement;
        readonly Func<bool> mUpdateContentIfAny;

        const long DELAYED_SHOW_MS = 400;
        const long DELAYED_CLOSE_MS = 150;
        const float POINTER_VERTICAL_OFFSET = 20;
    }
}
