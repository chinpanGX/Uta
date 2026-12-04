using System;

namespace Uta.Client.Presentation.Produce
{
    public interface ICardOfferView
    {
        void Set(CardOfferViewDto dto);
        event Action<int> CardClicked; // CardOffers の添字
        event Action DeclineClicked;
    }
}
