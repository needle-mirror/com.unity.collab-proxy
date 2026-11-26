using UnityEditor.UIElements;

using PlasticGui;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;

namespace Unity.PlasticSCM.Editor.Views.Diff
{
    internal class DiffToolbarArea : UnityEditor.UIElements.Toolbar
    {
        internal ToolbarToggle SkipMergeTrackingButton { get { return mSkipMergeTrackingButton; } }
        internal ToolbarSearchField SearchField { get { return mSearchField; } }

        internal DiffToolbarArea()
        {
            BuildComponents(out mSkipMergeTrackingButton, out mSearchField);
        }

        void BuildComponents(
            out ToolbarToggle skipMergeTrackingButton,
            out ToolbarSearchField searchField)
        {
            ToolbarSpacer spacer = new ToolbarSpacer();
            spacer.style.flexGrow = 1;

            skipMergeTrackingButton = ControlBuilder.Toolbar.CreateToggle(
                PlasticLocalization.Name.SkipDiffMergeTracking.GetString(),
                PlasticLocalization.Name.SkipDiffMergeTrackingTooltip.GetString());
            skipMergeTrackingButton.SetVisible(false);

            searchField = ControlBuilder.Toolbar.CreateSearchField();
            searchField.style.width = UnityConstants.TOOLBAR_SEARCH_FIELD_WIDTH;

            Add(spacer);
            Add(skipMergeTrackingButton);
            Add(searchField);
        }

        readonly ToolbarToggle mSkipMergeTrackingButton;
        readonly ToolbarSearchField mSearchField;
    }
}
