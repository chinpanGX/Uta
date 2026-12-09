using System;

namespace Uta.Client.Presentation.Produce
{
    public interface IExamResultView
    {
        void Set(ExamResultViewDto dto);
        event Action RetryClicked;
        event Action NextClicked;
    }
}
