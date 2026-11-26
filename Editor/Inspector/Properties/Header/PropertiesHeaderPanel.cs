using System;

using UnityEngine;
using UnityEngine.UIElements;

using Codice.Client.Common.Threading;
using Codice.CM.Common;
using Codice.LogWrapper;
using Codice.Utils;
using PlasticGui;
using PlasticGui.WorkspaceWindow.BranchExplorer;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.Avatar;
using Unity.PlasticSCM.Editor.UI.UIElements;

namespace Unity.PlasticSCM.Editor.Inspector.Properties.Header
{
    internal class PropertiesHeaderPanel : VisualElement
    {
        internal const int LABEL_PADDING_LEFT = 2;
        internal const int LABEL_PADDING_RIGHT = 2;

        internal Image Image { get { return mImage; } }
        internal PropertiesHeaderTitlePanel TitlePanel { get { return mTitlePanel; } }
        internal UnityEngine.UIElements.Label DetailsLabel { get { return mDetailsLabel; } }
        internal UnityEngine.UIElements.Label ReplicationSourceLabel
        {
            get { return mReplicationSourceLabel; }
        }

        internal PropertiesHeaderPanel()
        {
            BuildComponents(
                out mImage,
                out mTitlePanel,
                out mDetailsLabel,
                out mReplicationSourceLabel);

            ClearInfo();
        }

        internal void ClearInfo()
        {
            mSelectedObject = null;
            mRepSpec = null;
            mUserName = null;

            mImage.image = null;
            mTitlePanel.ClearInfo();
            mDetailsLabel.text = string.Empty;
            SetReplicationSource(null);

            this.SetVisible(false);
        }

        internal void UpdateSelectedObject(RepObjectInfo repObject, RepositorySpec repSpec)
        {
            mSelectedObject = repObject;
            mRepSpec = repSpec;

            mUserName = PlasticGui.Plastic.API.GetUserName(
                repSpec.Server, repObject.Owner);

            SetImage(repObject, mUserName);
            mTitlePanel.UpdateSelectedObject(repObject, repSpec);
            mDetailsLabel.text = GetDescription(repObject, mUserName);

            SetReplicationSource(null);
            FetchReplicationSource(repObject, repSpec);

            this.SetVisible(true);
        }

        internal void Update()
        {
            if (mSelectedObject == null || mImage.image != null)
                return;

            SetImage(mSelectedObject, mUserName);
        }

        internal void RefreshReplicationSource()
        {
            if (mSelectedObject == null)
                return;

            FetchReplicationSource(mSelectedObject, mRepSpec);
        }

        internal static Texture GetImage(
            RepObjectInfo repObject,
            string userName,
            Action avatarLoadedAction)
        {
            if (repObject is ChangesetInfo)
                return GetAvatar.ForEmail(userName, avatarLoadedAction);

            if (repObject is BranchInfo)
                return Images.GetBranchIcon();

            if (repObject is MarkerInfo)
                return Images.GetLabelIcon();

            return null;
        }

        internal static string GetDescription(RepObjectInfo repObject, string userName)
        {
            string result = PlasticLocalization.Name.DiffHeaderDetailsStringFormat.GetString(
                userName,
                repObject.LocalTimeStamp);

            if (repObject is ChangesetInfo changesetInfo)
                result += " | " + ShortGuid.Get(changesetInfo.GUID.ToString());

            return result;
        }

        internal static string FilterReplicationSource(string replicationSource)
        {
            if (string.IsNullOrEmpty(replicationSource) ||
                replicationSource == PlasticLocalization.GetString(
                    PlasticLocalization.Name.NoReplicationSources))
                return null;

            return replicationSource;
        }

        internal static void SetDetailsLabelStyle(UnityEngine.UIElements.Label label)
        {
            label.style.color = UnityStyles.Colors.SecondaryLabel;
            label.style.flexShrink = 1;
            label.style.minWidth = 0;
            label.style.marginLeft = 0;
            label.style.marginRight = 0;
            label.style.marginTop = 0;
            label.style.marginBottom = 0;
            label.style.paddingLeft = LABEL_PADDING_LEFT;
            label.style.paddingRight = LABEL_PADDING_RIGHT;
            label.style.paddingTop = LABEL_PADDING_TOP;
            label.style.paddingBottom = LABEL_PADDING_BOTTOM;
            label.style.whiteSpace = WhiteSpace.NoWrap;
            label.style.overflow = Overflow.Hidden;
            label.style.textOverflow = TextOverflow.Clip;
        }

        void SetImage(RepObjectInfo repObject, string userName)
        {
            Texture image = GetImage(
                repObject,
                userName,
                () => OnAvatarLoaded(repObject, userName));

            mImage.image = image;
            mImage.SetVisible(image != null);
        }

        void OnAvatarLoaded(RepObjectInfo repObject, string userName)
        {
            if (mSelectedObject != repObject)
                return;

            SetImage(repObject, userName);
        }

        void FetchReplicationSource(RepObjectInfo repObject, RepositorySpec repSpec)
        {
            string replicationSource = null;

            IThreadWaiter waiter = ThreadWaiter.GetWaiter();
            waiter.Execute(
                threadOperationDelegate: delegate
                {
                    replicationSource = FilterReplicationSource(
                        RepObjectPropertiesView.GetReplicationSource(repSpec, repObject));
                },
                afterOperationDelegate: delegate
                {
                    if (waiter.Exception != null)
                    {
                        mLog.WarnFormat(
                            "Unable to get the replication source: {0}",
                            waiter.Exception.Message);
                        replicationSource = null;
                    }

                    if (mSelectedObject != repObject)
                        return;

                    SetReplicationSource(replicationSource);
                });
        }

        void SetReplicationSource(string replicationSource)
        {
            if (string.IsNullOrEmpty(replicationSource))
            {
                mReplicationSourceLabel.text = string.Empty;
                mReplicationSourceLabel.SetVisible(false);
                return;
            }

            mReplicationSourceLabel.text = string.Format("{0}: {1}",
                PlasticLocalization.Name.ReplicationSource.GetString(),
                replicationSource);
            mReplicationSourceLabel.SetVisible(true);
        }

        void BuildComponents(
            out Image image,
            out PropertiesHeaderTitlePanel titlePanel,
            out UnityEngine.UIElements.Label detailsLabel,
            out UnityEngine.UIElements.Label replicationSourceLabel)
        {
            style.flexDirection = FlexDirection.Row;
            style.paddingTop = PADDING_TOP;
            style.paddingLeft = PADDING_LEFT;

            image = new Image();
            image.scaleMode = ScaleMode.ScaleToFit;
            image.style.width = IMAGE_SIZE;
            image.style.height = IMAGE_SIZE;
            image.style.flexShrink = 0;
            image.style.marginTop = IMAGE_MARGIN_TOP;

            VisualElement textPanel = new VisualElement();
            textPanel.style.flexGrow = 1;
            textPanel.style.flexShrink = 1;
            textPanel.style.minWidth = 0;
            textPanel.style.marginLeft = TEXT_PANEL_MARGIN_LEFT;
            textPanel.style.paddingBottom = TEXT_PANEL_PADDING_BOTTOM;

            titlePanel = new PropertiesHeaderTitlePanel();

            detailsLabel = ControlBuilder.Label.CreateSelectableLabel();
            SetDetailsLabelStyle(detailsLabel);
            detailsLabel.style.marginLeft = DETAILS_MARGIN_LEFT;
            detailsLabel.style.marginTop = DETAILS_MARGIN_TOP;

            replicationSourceLabel = ControlBuilder.Label.CreateSelectableLabel();
            SetDetailsLabelStyle(replicationSourceLabel);
            replicationSourceLabel.style.marginLeft = DETAILS_MARGIN_LEFT;
            replicationSourceLabel.style.marginTop = REPLICATION_SOURCE_MARGIN_TOP;

            textPanel.Add(titlePanel);
            textPanel.Add(detailsLabel);
            textPanel.Add(replicationSourceLabel);

            Add(image);
            Add(textPanel);
        }

        RepObjectInfo mSelectedObject;
        RepositorySpec mRepSpec;
        string mUserName;

        readonly Image mImage;
        readonly PropertiesHeaderTitlePanel mTitlePanel;
        readonly UnityEngine.UIElements.Label mDetailsLabel;
        readonly UnityEngine.UIElements.Label mReplicationSourceLabel;

        const int LABEL_PADDING_TOP = 1;
        const int LABEL_PADDING_BOTTOM = 2;
        const int IMAGE_SIZE = 32;
        const int IMAGE_MARGIN_TOP = 3;
        const int PADDING_TOP = 5;
        const int PADDING_LEFT = 7;
        const int TEXT_PANEL_MARGIN_LEFT = 5;
        const int TEXT_PANEL_PADDING_BOTTOM = 2;
        const int DETAILS_MARGIN_LEFT = 6;
        const int DETAILS_MARGIN_TOP = 2;
        const int REPLICATION_SOURCE_MARGIN_TOP = 1;

        static readonly ILog mLog = PlasticApp.GetLogger("PropertiesHeaderPanel");
    }
}
