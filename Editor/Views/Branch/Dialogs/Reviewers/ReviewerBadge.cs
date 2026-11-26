using System;

using UnityEngine;
using UnityEngine.UIElements;

using Codice.CM.Common;
using PlasticGui;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.Avatar;
using Unity.PlasticSCM.Editor.UI.UIElements;

namespace Unity.PlasticSCM.Editor.Views.Branches.Dialogs.Reviewers
{
    internal class ReviewerBadge : VisualElement
    {
        internal Image AvatarImage { get { return mAvatarImage; } }
        internal Label NameLabel { get { return mNameLabel; } }
        internal Button DeleteButton { get { return mDeleteButton; } }

        internal ReviewerBadge(SEID reviewer, Action onDelete)
        {
            BuildComponents(
                reviewer, onDelete, out mAvatarImage, out mNameLabel, out mDeleteButton);
        }

        void BuildComponents(
            SEID reviewer,
            Action onDelete,
            out Image avatarImage,
            out Label nameLabel,
            out Button deleteButton)
        {
            Image avatar = new Image();
            avatar.image = reviewer.IsGroup ?
                Images.GetEmptyGravatar() :
                GetAvatar.ForEmail(
                    reviewer.Data,
                    () => avatar.image = GetAvatar.ForEmail(reviewer.Data, null));
            avatar.scaleMode = ScaleMode.ScaleToFit;
            avatar.style.width = AVATAR_SIZE;
            avatar.style.height = AVATAR_SIZE;

            nameLabel = new Label(reviewer.Data);
            nameLabel.style.marginLeft = 6;
            nameLabel.style.marginRight = 4;
            nameLabel.style.paddingLeft = 0;
            nameLabel.style.paddingRight = 0;

            deleteButton = ControlBuilder.Button.CreateImageButton(
                Images.GetCloseIcon(),
                PlasticLocalization.Name.DeleteButton.GetString(),
                onDelete);
            deleteButton.style.width = DELETE_BUTTON_SIZE;
            deleteButton.style.height = DELETE_BUTTON_SIZE;
            deleteButton.style.marginLeft = 0;
            deleteButton.style.marginRight = 0;
            deleteButton.style.paddingLeft = 0;
            deleteButton.style.paddingRight = 0;
            deleteButton.style.backgroundColor = Color.clear;
            deleteButton.style.borderTopWidth = 0;
            deleteButton.style.borderBottomWidth = 0;
            deleteButton.style.borderLeftWidth = 0;
            deleteButton.style.borderRightWidth = 0;

            style.flexDirection = FlexDirection.Row;
            style.alignItems = Align.Center;
            style.borderTopWidth = 1;
            style.borderBottomWidth = 1;
            style.borderLeftWidth = 1;
            style.borderRightWidth = 1;
            style.borderTopColor = UnityStyles.Colors.BarBorder;
            style.borderBottomColor = UnityStyles.Colors.BarBorder;
            style.borderLeftColor = UnityStyles.Colors.BarBorder;
            style.borderRightColor = UnityStyles.Colors.BarBorder;
            style.borderTopLeftRadius = BORDER_RADIUS;
            style.borderTopRightRadius = BORDER_RADIUS;
            style.borderBottomLeftRadius = BORDER_RADIUS;
            style.borderBottomRightRadius = BORDER_RADIUS;
            style.paddingLeft = 6;
            style.paddingRight = 6;
            style.paddingTop = 1;
            style.paddingBottom = 1;
            style.marginRight = 3;
            style.marginTop = 2;
            style.marginBottom = 2;

            Add(avatar);
            Add(nameLabel);
            Add(deleteButton);

            avatarImage = avatar;
        }

        readonly Image mAvatarImage;
        readonly Label mNameLabel;
        readonly Button mDeleteButton;

        const int AVATAR_SIZE = 18;
        const int DELETE_BUTTON_SIZE = 16;
        const int BORDER_RADIUS = 11;
    }
}
