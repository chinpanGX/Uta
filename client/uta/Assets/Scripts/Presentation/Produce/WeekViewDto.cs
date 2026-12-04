using System;
using System.Collections.Generic;

namespace Uta.Client.Presentation.Produce
{
    public sealed class WeekViewDto
    {
        public WeekViewDto(string weekText, string nextExamText, IReadOnlyList<string> statusLines, IReadOnlyList<WeekActionRowViewDto> actions)
        {
            WeekText = weekText;
            NextExamText = nextExamText;
            StatusLines = statusLines ?? throw new ArgumentNullException(nameof(statusLines));
            Actions = actions ?? throw new ArgumentNullException(nameof(actions));
        }

        public string WeekText { get; }
        public string NextExamText { get; }
        public IReadOnlyList<string> StatusLines { get; }
        public IReadOnlyList<WeekActionRowViewDto> Actions { get; }
    }
}
