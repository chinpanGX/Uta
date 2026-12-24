using System;

namespace Uta.Client.Presentation.Produce
{
    public interface ILessonView
    {
        void Set(LessonViewDto dto);
        void SetLastResult(string text); // 直前の操作の差。"" なら空の行
        event Action<int> CardClicked; // instanceId
        event Action SkipClicked;
        event Action MenuClicked;
        event Action PilesClicked;
        event Action DrinksClicked;
    }
}
