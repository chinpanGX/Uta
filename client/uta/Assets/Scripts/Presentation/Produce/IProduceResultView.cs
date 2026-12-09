using System;

namespace Uta.Client.Presentation.Produce
{
    public interface IProduceResultView
    {
        void Set(ProduceResultViewDto dto);
        event Action HomeClicked;
    }
}
