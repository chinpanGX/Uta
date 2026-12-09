using System;
using System.Collections.Generic;

namespace Uta.Client.Presentation.Produce
{
    /// <summary>レッスン・試験のページの表示の値。</summary>
    public sealed class LessonViewDto
    {
        public LessonViewDto(string title, string turnText, IReadOnlyList<string> progressLines, IReadOnlyList<string> statusLines,
            string pilesLabel, IReadOnlyList<LessonHandRowViewDto> hand)
        {
            Title = title;
            TurnText = turnText;
            ProgressLines = progressLines ?? throw new ArgumentNullException(nameof(progressLines));
            StatusLines = statusLines ?? throw new ArgumentNullException(nameof(statusLines));
            PilesLabel = pilesLabel;
            Hand = hand ?? throw new ArgumentNullException(nameof(hand));
        }

        public string Title { get; }
        public string TurnText { get; }
        public IReadOnlyList<string> ProgressLines { get; }
        public IReadOnlyList<string> StatusLines { get; }
        public string PilesLabel { get; }
        public IReadOnlyList<LessonHandRowViewDto> Hand { get; }
    }
}
