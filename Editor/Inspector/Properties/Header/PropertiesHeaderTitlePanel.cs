using System;

using UnityEngine.UIElements;

using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow.BranchExplorer;
using Unity.PlasticSCM.Editor.UI.UIElements;

namespace Unity.PlasticSCM.Editor.Inspector.Properties.Header
{
    internal class PropertiesHeaderTitlePanel : VisualElement
    {
        internal UnityEngine.UIElements.Label TitleLabel { get { return mTitleLabel; } }
        internal UnityEngine.UIElements.Label RepositoryLabel { get { return mRepositoryLabel; } }

        internal PropertiesHeaderTitlePanel()
        {
            BuildComponents(out mTitleLabel, out mRepositoryLabel);
        }

        internal void ClearInfo()
        {
            mTitleLabel.text = string.Empty;
            mRepositoryLabel.text = string.Empty;
        }

        internal void UpdateSelectedObject(RepObjectInfo repObject, RepositorySpec repSpec)
        {
            mTitleLabel.text = GetTitle(repObject);
            mRepositoryLabel.text = RepObjectPropertiesView.GetRepositoryName(repSpec);
        }

        internal static string GetTitle(RepObjectInfo repObject)
        {
            if (repObject is ChangesetInfo changeset)
            {
                if (changeset.ChangesetId == -1)
                {
                    return PlasticLocalization.Name
                        .BranchExplorerCheckoutChangesetTitle.GetString();
                }

                string objectName = changeset.ChangesetId < 0 ?
                    PlasticLocalization.Name.Shelve.GetString() :
                    PlasticLocalization.Name.Changeset.GetString();

                return string.Concat(
                    Math.Abs(changeset.ChangesetId),
                    " ",
                    "(",
                    objectName,
                    ")");
            }

            if (repObject is BranchInfo branch)
            {
                return string.Concat(
                    branch.Name,
                    " ",
                    "(",
                    PlasticLocalization.Name.Branch.GetString(),
                    ")");
            }

            if (repObject is MarkerInfo marker)
            {
                return string.Concat(
                    marker.Name,
                    " ",
                    "(",
                    PlasticLocalization.Name.Label.GetString(),
                    ")");
            }

            return null;
        }

        void BuildComponents(
            out UnityEngine.UIElements.Label titleLabel,
            out UnityEngine.UIElements.Label repositoryLabel)
        {
            style.flexDirection = FlexDirection.Row;
            style.alignItems = Align.FlexEnd;
            style.overflow = Overflow.Hidden;

            titleLabel = ControlBuilder.Label.CreateSelectableLabel();
            SetTitleLabelStyle(titleLabel);

            repositoryLabel = ControlBuilder.Label.CreateSelectableLabel();
            PropertiesHeaderPanel.SetDetailsLabelStyle(repositoryLabel);
            repositoryLabel.style.marginLeft = REPOSITORY_MARGIN_LEFT;

            Add(titleLabel);
            Add(repositoryLabel);
        }

        static void SetTitleLabelStyle(UnityEngine.UIElements.Label label)
        {
            label.style.fontSize = TITLE_FONT_SIZE;
            label.style.flexShrink = 0;
            label.style.maxWidth = Length.Percent(100);
            label.style.marginLeft = TITLE_MARGIN_LEFT;
            label.style.marginRight = 0;
            label.style.marginTop = 0;
            label.style.marginBottom = 0;
            label.style.paddingLeft = PropertiesHeaderPanel.LABEL_PADDING_LEFT;
            label.style.paddingRight = PropertiesHeaderPanel.LABEL_PADDING_RIGHT;
            label.style.paddingTop = 0;
            label.style.paddingBottom = TITLE_PADDING_BOTTOM;
            label.style.whiteSpace = WhiteSpace.NoWrap;
            label.style.overflow = Overflow.Hidden;
            label.style.textOverflow = TextOverflow.Clip;
        }

        readonly UnityEngine.UIElements.Label mTitleLabel;
        readonly UnityEngine.UIElements.Label mRepositoryLabel;

        const int TITLE_FONT_SIZE = 13;
        const int TITLE_MARGIN_LEFT = 4;
        const int TITLE_PADDING_BOTTOM = 2;
        const int REPOSITORY_MARGIN_LEFT = 4;
    }
}
