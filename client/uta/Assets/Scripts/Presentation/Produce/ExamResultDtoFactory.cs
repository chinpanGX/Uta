using System.Collections.Generic;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Common;
using Uta.Shared.Domain.Produce;

namespace Uta.Client.Presentation.Produce
{
    /// <summary>試験結果のページの表示の値と文字を作る。状態を持たず、通信・遷移・View に触れない。</summary>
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

            // 自分 → NPC の順に足し、挿入ソートでスコアの降順にする（同点は足した順のまま）。
            var scores = new List<int> { r.Score };
            var isPlayer = new List<bool> { true };
            for (var i = 0; i < r.NpcScores.Count; i++)
            {
                scores.Add(r.NpcScores[i]);
                isPlayer.Add(false);
            }

            for (var i = 1; i < scores.Count; i++)
            {
                var j = i;
                while (j > 0 && scores[j - 1] < scores[j])
                {
                    var s = scores[j - 1];
                    scores[j - 1] = scores[j];
                    scores[j] = s;
                    var p = isPlayer[j - 1];
                    isPlayer[j - 1] = isPlayer[j];
                    isPlayer[j] = p;
                    j--;
                }
            }

            var ranking = new List<ExamRankingRowViewDto>();
            var npcNumber = 0;
            for (var i = 0; i < scores.Count; i++)
            {
                var k = i + 1;
                var score = DisplayText.Thousands(scores[i]);
                if (isPlayer[i])
                {
                    ranking.Add(new ExamRankingRowViewDto($"{k}位　あなた　{score} ◀", true));
                }
                else
                {
                    npcNumber++;
                    ranking.Add(new ExamRankingRowViewDto($"{k}位　ライバル {npcNumber}　{score}", false));
                }
            }

            var outcome = r.Passed ? "合格！" : "不合格";
            var retryAvailable = state.Phase == ProducePhase.ExamResult;
            string retryLabel = null;
            var nextLabel = "次へ";
            if (retryAvailable)
            {
                retryLabel = $"再挑戦（残り {state.ExamRetryLeft}）";
                nextLabel = r.Passed ? "次へ" : "プロデュース終了";
            }

            return new ExamResultViewDto(title, ranking, outcome, retryLabel, nextLabel, retryAvailable, r.Passed);
        }
    }
}
