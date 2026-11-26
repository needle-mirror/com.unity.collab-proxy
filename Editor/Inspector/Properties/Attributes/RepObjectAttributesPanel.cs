using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

using Codice.CM.Common;
using PlasticGui;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.Progress;
using Unity.PlasticSCM.Editor.UI.UIElements;

namespace Unity.PlasticSCM.Editor.Inspector.Properties.Attributes
{
    internal class RepObjectAttributesPanel : VisualElement
    {
        internal Foldout Foldout { get { return mFoldout; } }
        internal Button AddButton { get { return mAddButton; } }
        internal UnityEngine.UIElements.Label EmptyStateMessage
        {
            get { return mEmptyStateMessage; }
        }
        internal VisualElement EmptyStateRow { get { return mEmptyStateRow; } }
        internal RepObjectAttributesList List { get { return mList; } }

        internal RepObjectAttributesPanel(
            string title,
            string foldoutStateKey,
            IWorkspaceWindow workspaceWindow,
            EditorWindow window)
        {
            mFoldoutStateKey = foldoutStateKey;
            mWorkspaceWindow = workspaceWindow;
            mWindow = window;

            BuildComponents(title);

            RegisterEvents();

            this.SetVisible(false);
        }

        internal void OnEnable()
        {
            RegisterEvents();

            mList.OnEnable();
        }

        internal void OnDisable()
        {
            UnRegisterEvents();

            mList.OnDisable();
        }

        internal void UpdateRepositorySpec(RepositorySpec repSpec)
        {
            mList.UpdateRepositorySpec(repSpec);
        }

        internal void UpdateInfo(long objId)
        {
            this.SetVisible(objId != -1);

            mList.UpdateInfo(objId);
        }

        internal void ClearInfo()
        {
            this.SetVisible(false);

            mList.ClearInfo();
        }

        internal void Refresh()
        {
            mList.Refresh();
        }

        void RegisterEvents()
        {
            mFoldout.RegisterValueChangedCallback(Foldout_OnValueChanged);
            mAddButton.clicked += AddButton_Clicked;
        }

        void UnRegisterEvents()
        {
            mFoldout.UnregisterValueChangedCallback(Foldout_OnValueChanged);
            mAddButton.clicked -= AddButton_Clicked;
        }

        void Foldout_OnValueChanged(ChangeEvent<bool> evt)
        {
            SessionState.SetBool(mFoldoutStateKey, evt.newValue);
        }

        void AddButton_Clicked()
        {
            EditorApplication.delayCall += mList.AddAttribute;
        }

        void BuildComponents(string title)
        {
            mFoldout = BuildPropertiesFoldout.Element(title, mFoldoutStateKey);

            mEmptyStateMessage = new UnityEngine.UIElements.Label(
                PlasticLocalization.Name.EmptyAttributes.GetString());
            mEmptyStateMessage.style.minHeight = EMPTY_STATE_MIN_HEIGHT;
            mEmptyStateMessage.style.whiteSpace = WhiteSpace.Normal;
            mEmptyStateMessage.style.color = UnityStyles.Colors.SecondaryLabel;
            mEmptyStateMessage.style.unityFontStyleAndWeight = FontStyle.Normal;
            mEmptyStateMessage.style.unityTextAlign = TextAnchor.MiddleLeft;
            mEmptyStateMessage.style.marginLeft = EMPTY_STATE_MARGIN_HORIZONTAL;
            mEmptyStateMessage.style.marginRight = EMPTY_STATE_MARGIN_HORIZONTAL;
            mEmptyStateMessage.style.marginTop = EMPTY_STATE_MARGIN_VERTICAL;
            mEmptyStateMessage.style.marginBottom = EMPTY_STATE_MARGIN_VERTICAL;
            mEmptyStateMessage.style.paddingLeft = EMPTY_STATE_PADDING_HORIZONTAL;
            mEmptyStateMessage.style.paddingRight = EMPTY_STATE_PADDING_HORIZONTAL;
            mEmptyStateMessage.style.paddingTop = EMPTY_STATE_PADDING_TOP;
            mEmptyStateMessage.style.paddingBottom = EMPTY_STATE_PADDING_BOTTOM;

            mEmptyStateRow = new VisualElement();
            mEmptyStateRow.style.minHeight =
                EMPTY_STATE_MIN_HEIGHT + 2 * EMPTY_STATE_MARGIN_VERTICAL;
            mEmptyStateRow.Add(mEmptyStateMessage);

            mAddButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.AddAttributeButton.GetString(), null);
            mAddButton.style.alignSelf = Align.FlexStart;
            mAddButton.style.minHeight = ADD_BUTTON_MIN_HEIGHT;
            mAddButton.style.paddingLeft = ADD_BUTTON_PADDING_HORIZONTAL;
            mAddButton.style.paddingRight = ADD_BUTTON_PADDING_HORIZONTAL;
            mAddButton.style.paddingTop = ADD_BUTTON_PADDING_VERTICAL;
            mAddButton.style.paddingBottom = ADD_BUTTON_PADDING_VERTICAL;
            mAddButton.style.marginLeft = ADD_BUTTON_MARGIN_LEFT;
            mAddButton.style.marginRight = ADD_BUTTON_MARGIN_OTHER;
            mAddButton.style.marginTop = ADD_BUTTON_MARGIN_OTHER;
            mAddButton.style.marginBottom = 0;

            mList = new RepObjectAttributesList(
                mAddButton,
                mEmptyStateRow,
                mEmptyStateMessage,
                new ProgressControlsForViews(),
                mWorkspaceWindow,
                mWindow);

            mFoldout.Add(mList);
            mFoldout.Add(mEmptyStateRow);
            mFoldout.Add(mAddButton);

            Add(mFoldout);
        }

        Foldout mFoldout;
        Button mAddButton;
        VisualElement mEmptyStateRow;
        UnityEngine.UIElements.Label mEmptyStateMessage;
        RepObjectAttributesList mList;

        readonly string mFoldoutStateKey;
        readonly IWorkspaceWindow mWorkspaceWindow;
        readonly EditorWindow mWindow;

        internal const float EMPTY_STATE_MIN_HEIGHT = 28;
        internal const float ADD_BUTTON_MIN_HEIGHT = 24;

        const float EMPTY_STATE_MARGIN_HORIZONTAL = 4;
        const float EMPTY_STATE_MARGIN_VERTICAL = 2;
        const float EMPTY_STATE_PADDING_HORIZONTAL = 2;
        const float EMPTY_STATE_PADDING_TOP = 1;
        const float EMPTY_STATE_PADDING_BOTTOM = 6;
        const float ADD_BUTTON_PADDING_HORIZONTAL = 6;
        const float ADD_BUTTON_PADDING_VERTICAL = 2;
        const float ADD_BUTTON_MARGIN_LEFT = 2;
        const float ADD_BUTTON_MARGIN_OTHER = 4;
    }
}
