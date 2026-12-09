using System;
using Uta.Client.Application.Produce;

namespace Uta.Client.Presentation.Produce
{
    /// <summary>レッスン中のカード 1 枚の表示の値を作る。状態を持たず、通信・遷移・View に触れない。</summary>
    public sealed class LessonCardDtoFactory
    {
        private readonly SkillCardRowDtoFactory skillCardRowDtoFactory;

        public LessonCardDtoFactory(SkillCardRowDtoFactory skillCardRowDtoFactory)
        {
            this.skillCardRowDtoFactory = skillCardRowDtoFactory;
        }

        /// <summary>
        /// デッキの中のインスタンスのカードの行を作る。デッキに無ければ "カード？" の行を返す。
        /// 強化済みか、レッスン中に強化されたもの（LessonEnhanced）なら強化版の面を使う。
        /// </summary>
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
