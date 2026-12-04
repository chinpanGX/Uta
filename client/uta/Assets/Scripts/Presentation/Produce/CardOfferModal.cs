using System;
using TMPro;
using UnityEngine;
using Uta.Client.Presentation.Common;
using Uta.Client.Presentation.Common.Parts;

namespace Uta.Client.Presentation.Produce
{
    /// <summary>スキルカード獲得のモーダル（Prefab CardOfferModal のルート）。</summary>
    public sealed class CardOfferModal : ModalBase, ICardOfferView
    {
        [SerializeField] private RectTransform cardList;
        [SerializeField] private SkillCardRowView cardRowPrefab; // Parts/SkillCardRow.prefab のアセットの参照
        [SerializeField] private TMP_Text deckCountText;
        [SerializeField] private ButtonView declineButton;

        public event Action<int> CardClicked;
        public event Action DeclineClicked;

        private void Awake()
        {
            declineButton.Button.onClick.AddListener(() => DeclineClicked?.Invoke());
        }

        public void Set(CardOfferViewDto dto)
        {
            if (dto == null)
            {
                throw new ArgumentNullException(nameof(dto));
            }

            UiObjects.ClearChildren(cardList);
            foreach (var c in dto.Cards)
            {
                var row = UiObjects.AddRow(cardRowPrefab, cardList, "Card" + c.Index);
                row.Set(c.Card);
                row.SetInteractable(true);
                var index = c.Index;
                row.Button.onClick.AddListener(() => CardClicked?.Invoke(index));
            }

            deckCountText.text = dto.DeckCount;
        }
    }
}
