using System;
using System.Collections.Generic;

namespace Uta.Client.Presentation.Produce
{
    /// <summary>試験結果のページの表示の値。</summary>
    public sealed class ExamResultViewDto
    {
        /// <param name="retryLabel">null なら再挑戦のボタンを隠す。</param>
        public ExamResultViewDto(string title, IReadOnlyList<ExamRankingRowViewDto> ranking, string outcome, string retryLabel, string nextLabel,
            bool retryAvailable, bool passed)
        {
            Title = title;
            Ranking = ranking ?? throw new ArgumentNullException(nameof(ranking));
            Outcome = outcome;
            RetryLabel = retryLabel;
            NextLabel = nextLabel;
            RetryAvailable = retryAvailable;
            Passed = passed;
        }

        public string Title { get; }
        public IReadOnlyList<ExamRankingRowViewDto> Ranking { get; }
        public string Outcome { get; }
        public string RetryLabel { get; }
        public string NextLabel { get; }
        public bool RetryAvailable { get; }
        public bool Passed { get; }
    }
}
