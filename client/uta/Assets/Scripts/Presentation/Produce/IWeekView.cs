using System;

namespace Uta.Client.Presentation.Produce
{
    public interface IWeekView
    {
        void Set(WeekViewDto dto);
        event Action<int> ActionClicked; // slotIndex
        event Action MenuClicked;
    }
}
