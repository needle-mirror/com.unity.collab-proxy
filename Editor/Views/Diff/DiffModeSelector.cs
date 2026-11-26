using UnityEngine.UIElements;

using PlasticGui;

namespace Unity.PlasticSCM.Editor.Views.Diff
{
    internal class DiffModeSelector : VisualElement
    {
        internal const int DIFF_ENTIRE_BRANCH = 0;
        internal const int DIFF_CHANGESET_BY_CHANGESET = 1;

        internal int SelectedSegment => GetSelectedSegment(mDiffModeButtonGroup.value);
        internal Button EntireBranchButton => mEntireBranchButton;
        internal Button ChangesetByChangesetButton => mChangesetByChangesetButton;

        internal interface IDiffModeListener
        {
            void SelectedSegmentChanged();
        }

        internal DiffModeSelector(IDiffModeListener diffModeListener, int selectedSegment)
        {
            mDiffModeListener = diffModeListener;

            BuildComponents(
                selectedSegment,
                out mDiffModeButtonGroup,
                out mEntireBranchButton,
                out mChangesetByChangesetButton);

            RegisterEvents();
        }

        internal void OnEnable()
        {
            RegisterEvents();
        }

        internal void OnDisable()
        {
            UnRegisterEvents();
        }

        internal void SetSelectedSegmentWithoutNotify(int selectedSegment)
        {
            mDiffModeButtonGroup.SetValueWithoutNotify(BuildState(selectedSegment));
        }

        void RegisterEvents()
        {
            mDiffModeButtonGroup.RegisterValueChangedCallback(DiffModeButtonGroup_ValueChanged);
        }

        void UnRegisterEvents()
        {
            mDiffModeButtonGroup.UnregisterValueChangedCallback(DiffModeButtonGroup_ValueChanged);
        }

        void DiffModeButtonGroup_ValueChanged(ChangeEvent<ToggleButtonGroupState> evt)
        {
            mDiffModeListener.SelectedSegmentChanged();
        }

        void BuildComponents(
            int selectedSegment,
            out ToggleButtonGroup diffModeButtonGroup,
            out Button entireBranchButton,
            out Button changesetByChangesetButton)
        {
            style.flexDirection = FlexDirection.Row;
            style.justifyContent = Justify.Center;

            entireBranchButton = new Button();
            entireBranchButton.text = PlasticLocalization.Name.DiffEntireBranch.GetString();
            entireBranchButton.style.height = BUTTON_HEIGHT;

            changesetByChangesetButton = new Button();
            changesetByChangesetButton.text = PlasticLocalization.Name.DiffByChangeset.GetString();
            changesetByChangesetButton.style.height = BUTTON_HEIGHT;

            diffModeButtonGroup = new ToggleButtonGroup();
            diffModeButtonGroup.isMultipleSelection = false;
            diffModeButtonGroup.allowEmptySelection = false;
            diffModeButtonGroup.Add(entireBranchButton);
            diffModeButtonGroup.Add(changesetByChangesetButton);
            diffModeButtonGroup.SetValueWithoutNotify(BuildState(selectedSegment));

            Add(diffModeButtonGroup);
        }

        static int GetSelectedSegment(ToggleButtonGroupState state)
        {
            return state[DIFF_CHANGESET_BY_CHANGESET] ?
                DIFF_CHANGESET_BY_CHANGESET :
                DIFF_ENTIRE_BRANCH;
        }

        static ToggleButtonGroupState BuildState(int selectedSegment)
        {
            ToggleButtonGroupState result = new ToggleButtonGroupState(0, SEGMENTS_COUNT);
            result[selectedSegment] = true;
            return result;
        }

        readonly IDiffModeListener mDiffModeListener;

        readonly ToggleButtonGroup mDiffModeButtonGroup;
        readonly Button mEntireBranchButton;
        readonly Button mChangesetByChangesetButton;

        const int SEGMENTS_COUNT = 2;
        const int BUTTON_HEIGHT = 24;
    }
}
