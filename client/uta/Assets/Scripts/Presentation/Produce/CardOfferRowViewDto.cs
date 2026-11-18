namespace Uta.Client.Presentation.Produce
{
    public sealed class CardOfferRowViewDto
    {
        public CardOfferRowViewDto(int index, SkillCardRowViewDto card)
        {
            Index = index;
            Card = card;
        }

        public int Index { get; }
        public SkillCardRowViewDto Card { get; }
    }
}
