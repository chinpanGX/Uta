using System.Collections.Generic;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Common;
using Uta.Shared.Domain.Produce;

namespace Uta.Client.Presentation.Produce
{
    /// <summary>試験結果の画面の表示の値と文字を作る。</summary>
    public sealed class ExamResultDtoFactory
    {
        public ExamResultViewDto Create(ProduceStateResult state)
        {
            if (state == null || state.ExamResult == null)
            {
                return new ExamResultViewDto("試験結果", new List<ExamRankingRowViewDto>(), "結果がありません。", null, "次へ", false, false);
            }

            var r = state.ExamResult;
            var title = $"{DisplayText.ExamKindName(r.Kind)} 結果（{r.Attempt + 1} 回目）";

            // 行の元: 自分 → NPC の順に足し、挿入ソートで降順にする（同点は足した順のまま）
            var scores = new List<int> { r.Score };
            var isPlayer = new List<bool> { true };
            foreach (var s in r.NpcScores)
            {
                scores.Add(s);
                isPlayer.Add(false);
            }

            for (var i = 1; i < scores.Count; i++)
            {
                for (var j = i; j > 0 && scores[j - 1] < scores[j]; j--)
                {
                    (scores[j - 1], scores[j]) = (scores[j], scores[j - 1]);
                    (isPlayer[j - 1], isPlayer[j]) = (isPlayer[j], isPlayer[j - 1]);
                }
            }

            var ranking = new List<ExamRankingRowViewDto>();
            var npcNumber = 0;
            for (var i = 0; i < scores.Count; i++)
            {
                var score = DisplayText.Thousands(scores[i]);
                if (isPlayer[i])
                {
                    ranking.Add(new ExamRankingRowViewDto($"{i + 1}位　あなた　{score} ◀", true));
                }
                else
                {
                    npcNumber++;
                    ranking.Add(new ExamRankingRowViewDto($"{i + 1}位　ライバル {npcNumber}　{score}", false));
                }
            }

            var retryAvailable = state.Phase == ProducePhase.ExamResult;
            var retryLabel = retryAvailable ? $"再挑戦（残り {state.ExamRetryLeft}）" : null;
            var nextLabel = retryAvailable && !r.Passed ? "プロデュース終了" : "次へ";
            return new ExamResultViewDto(title, ranking, r.Passed ? "合格！" : "不合格", retryLabel, nextLabel, retryAvailable, r.Passed);
        }
    }
}
