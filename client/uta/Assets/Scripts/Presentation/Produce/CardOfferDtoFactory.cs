using System;
using System.Collections.Generic;
using Uta.Client.Application.Produce;

namespace Uta.Client.Presentation.Produce
{
    /// <summary>スキルカード獲得のモーダルの表示の値と文字を作る。状態を持たず、通信・遷移・View に触れない。</summary>
    public sealed class CardOfferDtoFactory
    {
        private readonly SkillCardRowDtoFactory skillCardRowDtoFactory;

        public CardOfferDtoFactory(SkillCardRowDtoFactory skillCardRowDtoFactory)
        {
            this.skillCardRowDtoFactory = skillCardRowDtoFactory;
        }

        /// <summary>選択肢は常に未強化で出す。state が null なら ArgumentNullException。</summary>
        public CardOfferViewDto Create(ProduceStateResult state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            var cards = new List<CardOfferRowViewDto>();
            for (var i = 0; i < state.CardOffers.Count; i++)
            {
                cards.Add(new CardOfferRowViewDto(i, skillCardRowDtoFactory.Create(state.CardOffers[i], false)));
            }

            return new CardOfferViewDto(cards, $"デッキ {state.Deck.Count} 枚");
        }

        /// <summary>row が null なら ArgumentNullException。</summary>
        public string PickConfirmText(CardOfferRowViewDto row)
        {
            if (row == null)
            {
                throw new ArgumentNullException(nameof(row));
            }

            return row.Card.Title + " を獲得します。よろしいですか？";
        }
    }
}
