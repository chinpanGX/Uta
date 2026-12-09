using System;

namespace Uta.Client.Presentation.Produce
{
    public interface IDeckListView
    {
        void Set(DeckListViewDto dto);
        event Action CloseClicked;
    }
}
