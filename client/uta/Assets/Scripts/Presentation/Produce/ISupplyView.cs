using System;

namespace Uta.Client.Presentation.Produce
{
    public interface ISupplyView
    {
        event Action ReceiveClicked;
        event Action BackClicked;
    }
}
