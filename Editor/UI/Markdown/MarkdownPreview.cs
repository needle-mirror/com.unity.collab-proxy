using System.Collections.Generic;

using UnityEditor;
using UnityEngine.UIElements;
using UnityEngine.UIElements.Experimental;

using Codice.Utils;
using PlasticGui.WorkspaceWindow.Attributes;
using Unity.PlasticSCM.Editor.UI.UIElements;

namespace Unity.PlasticSCM.Editor.UI.Markdown
{
    internal class MarkdownPreview : VisualElement
    {
        internal MarkdownPreview()
        {
            BuildComponents();

            RegisterEvents();
        }

        internal void ShowBlocks(List<MarkdownBlock> blocks)
        {
            mBlocksContainer.Clear();
            mLinkUrls.Clear();

            for (int i = 0; i < blocks.Count; i++)
            {
                VisualElement element = BuildMarkdownBlock.Element(blocks[i], mLinkUrls);

                if (i > 0)
                    element.style.marginTop = BLOCK_SPACING;

                mBlocksContainer.Add(element);
            }
        }

        internal void OnDisable()
        {
            UnRegisterEvents();
        }

        void OnLinkClicked(PointerUpLinkTagEvent e)
        {
            int linkIndex;
            if (!int.TryParse(e.linkID, out linkIndex))
                return;

            if (linkIndex < 0 || linkIndex >= mLinkUrls.Count)
                return;

            string safeUrl;
            if (!CheckMarkdownLink.TryGetSafeUrl(mLinkUrls[linkIndex], out safeUrl))
                return;

            OpenBrowser.TryOpen(safeUrl);
        }

        void RegisterEvents()
        {
            mBlocksContainer.RegisterCallback<PointerUpLinkTagEvent>(OnLinkClicked);
            mBlocksContainer.RegisterCallback<PointerOverLinkTagEvent>(OnPointerOverLink);
            mBlocksContainer.RegisterCallback<PointerOutLinkTagEvent>(OnPointerOutLink);
        }

        void UnRegisterEvents()
        {
            mBlocksContainer.UnregisterCallback<PointerUpLinkTagEvent>(OnLinkClicked);
            mBlocksContainer.UnregisterCallback<PointerOverLinkTagEvent>(OnPointerOverLink);
            mBlocksContainer.UnregisterCallback<PointerOutLinkTagEvent>(OnPointerOutLink);
        }

        void BuildComponents()
        {
            mBlocksContainer = new VisualElement();

            ScrollView scrollView = new ScrollView(ScrollViewMode.Vertical);
            scrollView.style.flexGrow = 1;
            scrollView.style.flexShrink = 1;
            scrollView.Add(mBlocksContainer);

            Add(scrollView);
        }

        static void OnPointerOverLink(PointerOverLinkTagEvent e)
        {
            VisualElement element = e.target as VisualElement;

            if (element == null)
                return;

            element.SetMouseCursor(MouseCursor.Link);
        }

        static void OnPointerOutLink(PointerOutLinkTagEvent e)
        {
            VisualElement element = e.target as VisualElement;

            if (element == null)
                return;

            element.style.cursor = StyleKeyword.Null;
        }

        VisualElement mBlocksContainer;
        readonly List<string> mLinkUrls = new List<string>();

        const float BLOCK_SPACING = 5;
    }
}
