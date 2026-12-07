using System;
using Uta.Shared.Domain.Lesson;
using Uta.Client.Application.Produce;

namespace Uta.Client.Presentation.Produce
{
    /// <summary>レッスン中のカード 1 枚の表示の値を作る。状態を持たない。</summary>
    public sealed class LessonCardDtoFactory
    {
        private readonly SkillCardRowDtoFactory skillCardRowDtoFactory;

        public LessonCardDtoFactory(SkillCardRowDtoFactory skillCardRowDtoFactory)
        {
            this.skillCardRowDtoFactory = skillCardRowDtoFactory;
        }

        /// <summary>デッキに無い ID は "カード？" の行を返す（MVP は起きない。起きても止めない）。</summary>
        public SkillCardRowViewDto Create(ProduceStateResult state, int instanceId)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            ProduceDeckCard deckCard = null;
            foreach (var card in state.Deck)
            {
                if (card.InstanceId == instanceId)
                {
                    deckCard = card;
                    break;
                }
            }

            if (deckCard == null)
            {
                return new SkillCardRowViewDto("カード？", "", "");
            }

            var enhanced = deckCard.Enhanced;
            if (!enhanced && state.Lesson != null)
            {
                foreach (var id in state.Lesson.LessonEnhanced)
                {
                    if (id == instanceId)
                    {
                        enhanced = true;
                        break;
                    }
                }
            }

            return skillCardRowDtoFactory.Create(deckCard.CardId, enhanced);
        }
    }
}
