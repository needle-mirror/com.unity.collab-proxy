using UnityEngine.UIElements;

using PlasticGui.WorkspaceWindow.Attributes;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.Markdown;
using Unity.PlasticSCM.Editor.UI.Markdown.Parser;
using Unity.PlasticSCM.Editor.UI.UIElements;

namespace Unity.PlasticSCM.Editor.Views.Attributes
{
    internal class MarkdownAttributeValueEditor : VisualElement
    {
        internal MarkdownPreview Preview { get { return mPreview; } }

        internal MarkdownAttributeValueEditor(TextField valueField)
        {
            mValueField = valueField;

            BuildComponents();

            RegisterEvents();
        }

        internal void UpdatePreview(string value)
        {
            if (!MarkdownDetector.IsMarkdown(value))
            {
                mSplitView.CollapseChild(PREVIEW_PANE_INDEX);
                return;
            }

            mPreview.ShowBlocks(ParseMarkdown.Blocks(value));
            mSplitView.UnCollapse();
            mSplitView.schedule.Execute(ApplyRelativeSizes);
        }

        internal void OnDisable()
        {
            UnRegisterEvents();

            mPreview.OnDisable();
        }

        void RegisterEvents()
        {
            mValueField.RegisterValueChangedCallback(ValueField_ValueChanged);
            mSplitView.RegisterCallback<GeometryChangedEvent>(SplitView_GeometryChanged);
            mSplitView.RegisterCallback<PointerCaptureOutEvent>(SplitView_PointerCaptureOut);
        }

        void UnRegisterEvents()
        {
            mValueField.UnregisterValueChangedCallback(ValueField_ValueChanged);
            mSplitView.UnregisterCallback<GeometryChangedEvent>(SplitView_GeometryChanged);
            mSplitView.UnregisterCallback<PointerCaptureOutEvent>(SplitView_PointerCaptureOut);
        }

        void ValueField_ValueChanged(ChangeEvent<string> e)
        {
            UpdatePreview(e.newValue);
        }

        void SplitView_GeometryChanged(GeometryChangedEvent e)
        {
            if (e.newRect.width <= 0 || e.newRect.width == e.oldRect.width)
                return;

            mSplitView.schedule.Execute(ApplyRelativeSizes);
        }

        void SplitView_PointerCaptureOut(PointerCaptureOutEvent e)
        {
            mRelativeSizes = SplitViewRelativeSizes.FromSplitterDrag(
                mSplitView, e.target, PREVIEW_PANE_INDEX, mRelativeSizes);
        }

        void ApplyRelativeSizes()
        {
            if (mPreview.resolvedStyle.display == DisplayStyle.None)
                return;

            SplitViewRelativeSizes.Apply(
                mSplitView, mRelativeSizes, PREVIEW_PANE_INDEX, PANE_MIN_WIDTH);
        }

        void BuildComponents()
        {
            mValueField.style.minWidth = PANE_MIN_WIDTH;

            mPreview = new MarkdownPreview();
            mPreview.style.minWidth = PANE_MIN_WIDTH;
            mPreview.style.marginRight = BASE_FIELD_HORIZONTAL_MARGIN;
            mPreview.style.marginTop = BASE_FIELD_VERTICAL_MARGIN;
            mPreview.style.marginBottom = BASE_FIELD_VERTICAL_MARGIN;
            mPreview.style.paddingLeft = PREVIEW_PADDING;
            mPreview.style.paddingRight = PREVIEW_PADDING;
            mPreview.style.paddingTop = PREVIEW_PADDING;
            mPreview.style.paddingBottom = PREVIEW_PADDING;
            mPreview.style.borderLeftWidth = PREVIEW_BORDER_WIDTH;
            mPreview.style.borderRightWidth = PREVIEW_BORDER_WIDTH;
            mPreview.style.borderTopWidth = PREVIEW_BORDER_WIDTH;
            mPreview.style.borderBottomWidth = PREVIEW_BORDER_WIDTH;
            mPreview.style.borderLeftColor = UnityStyles.Colors.BarBorder;
            mPreview.style.borderRightColor = UnityStyles.Colors.BarBorder;
            mPreview.style.borderTopColor = UnityStyles.Colors.BarBorder;
            mPreview.style.borderBottomColor = UnityStyles.Colors.BarBorder;

            mSplitView = ControlBuilder.SplitView.CreateHorizontal(
                PREVIEW_PANE_INDEX, PANE_MIN_WIDTH);
            mSplitView.style.flexGrow = 1;
            mSplitView.Add(mValueField);
            mSplitView.Add(mPreview);

            style.flexGrow = 1;
            Add(mSplitView);
        }

        TwoPaneSplitView mSplitView;
        MarkdownPreview mPreview;
        float[] mRelativeSizes = new float[] { 1, 1 };

        readonly TextField mValueField;

        const float PANE_MIN_WIDTH = 220f;
        const float PREVIEW_PADDING = 6f;
        const float PREVIEW_BORDER_WIDTH = 1f;
        const int PREVIEW_PANE_INDEX = 1;
        const float BASE_FIELD_HORIZONTAL_MARGIN = 3f;
        const float BASE_FIELD_VERTICAL_MARGIN = 1f;
    }
}
