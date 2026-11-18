using System;
using System.Collections.Generic;

namespace Uta.Client.Presentation.Produce
{
    public sealed class CardOfferViewDto
    {
        public CardOfferViewDto(IReadOnlyList<CardOfferRowViewDto> cards, string deckCount)
        {
            Cards = cards ?? throw new ArgumentNullException(nameof(cards));
            DeckCount = deckCount;
        }

        public IReadOnlyList<CardOfferRowViewDto> Cards { get; }
        public string DeckCount { get; }
    }
}
