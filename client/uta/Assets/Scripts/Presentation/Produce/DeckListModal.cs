using System;
using UnityEngine;
using Uta.Client.Presentation.Common;
using Uta.Client.Presentation.Common.Parts;

namespace Uta.Client.Presentation.Produce
{
    /// <summary>山札・捨札・除外の一覧のモーダル（Prefab DeckListModal のルート）。</summary>
    public sealed class DeckListModal : ModalBase, IDeckListView
    {
        [SerializeField] private RectTransform listContent; // 縦スクロールの Content
        [SerializeField] private DeckSectionHeaderRowView sectionHeaderPrefab; // Parts/DeckSectionHeaderRow.prefab
        [SerializeField] private DeckCardRowView cardRowPrefab; // Parts/DeckCardRow.prefab
        [SerializeField] private ButtonView closeButton;

        public event Action CloseClicked;

        private void Awake()
        {
            closeButton.Button.onClick.AddListener(() => CloseClicked?.Invoke());
        }

        public void Set(DeckListViewDto dto)
        {
            if (dto == null)
            {
                throw new ArgumentNullException(nameof(dto));
            }

            UiObjects.ClearChildren(listContent);
            for (var s = 0; s < dto.Sections.Count; s++)
            {
                var section = dto.Sections[s];
                UiObjects.AddRow(sectionHeaderPrefab, listContent, "Section" + s).SetText(section.Header);
                for (var r = 0; r < section.Rows.Count; r++)
                {
                    UiObjects.AddRow(cardRowPrefab, listContent, "Row" + s + "_" + r).SetText(section.Rows[r]);
                }
            }
        }
    }
}
