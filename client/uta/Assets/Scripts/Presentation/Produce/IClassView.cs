using System;

namespace Uta.Client.Presentation.Produce
{
    public interface IClassView
    {
        void Set(ClassViewDto dto);
        event Action<int> OptionClicked; // ProduceClassOption.Index
        event Action BackClicked;
    }
}
