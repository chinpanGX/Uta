using Uta.Client.Presentation.Common;
using Uta.Shared.Domain.Lesson;

namespace Uta.Client.Presentation.Produce
{
    /// <summary>スキルカードの行の表示の値を作る。状態を持たず、通信・遷移・View に触れない。</summary>
    public sealed class SkillCardRowDtoFactory
    {
        private readonly ICardCatalog cardCatalog;
        private readonly Uta.MasterData.MemoryDatabase memoryDatabase;

        public SkillCardRowDtoFactory(ICardCatalog cardCatalog, Uta.MasterData.MemoryDatabase memoryDatabase)
        {
            this.cardCatalog = cardCatalog;
            this.memoryDatabase = memoryDatabase;
        }

        /// <summary>無い ID は KeyNotFoundException のまま。強化版の行が無いカードの説明文は通常版。</summary>
        public SkillCardRowViewDto Create(int cardId, bool enhanced)
        {
            var definition = cardCatalog.Get(cardId);
            var card = memoryDatabase.CardTable.FindByCardId(cardId);
            Uta.MasterData.CardFace face;
            if (!(enhanced && memoryDatabase.CardFaceTable.TryFindByCardIdAndFace((cardId, Uta.MasterData.CardFaceKind.Enhanced), out face)))
            {
                face = memoryDatabase.CardFaceTable.FindByCardIdAndFace((cardId, Uta.MasterData.CardFaceKind.Normal));
            }

            return new SkillCardRowViewDto(
                DisplayText.CardTitle(card.Name, enhanced, definition.Rarity, definition.Type),
                DisplayText.Costs(definition.GetFace(enhanced).Costs),
                face.Description);
        }
    }
}
