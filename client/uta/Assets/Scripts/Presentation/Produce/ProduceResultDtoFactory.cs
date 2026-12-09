using System.Collections.Generic;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Common;
using Uta.Shared.Domain.Player;

namespace Uta.Client.Presentation.Produce
{
    /// <summary>プロデュース結果のページの表示の値と文字を作る。状態を持たず、通信・遷移・View に触れない。</summary>
    public sealed class ProduceResultDtoFactory
    {
        private readonly PlayerLevelCatalog playerLevelCatalog;

        public ProduceResultDtoFactory(PlayerLevelCatalog playerLevelCatalog)
        {
            this.playerLevelCatalog = playerLevelCatalog;
        }

        public ProduceResultViewDto Create(ProduceStateResult state)
        {
            if (state == null || state.Result == null)
            {
                return new ProduceResultViewDto("-", new[] { "結果はありません。" });
            }

            var result = state.Result;
            var lines = new List<string>();
            lines.Add(result.Ending == ProduceEndKind.Completed ? "プロデュース完了" : "プロデュース終了");
            lines.Add($"評価値 {DisplayText.Thousands(result.EvaluationValue)}");
            if (result.FinalRank > 0)
            {
                lines.Add($"最終試験 {result.FinalRank}位　スコア {DisplayText.Thousands(result.FinalScore)}");
            }

            var examText = DisplayText.ExamResultText(result.ExamResultKind);
            if (examText != "")
            {
                lines.Add(examText);
            }

            lines.Add($"歌唱 {DisplayText.Thousands(state.Singing)} / 律動 {DisplayText.Thousands(state.Rhythm)} / 表現 {DisplayText.Thousands(state.Expression)}");
            lines.Add("報酬");
            lines.Add($"ガチャ通貨 +{DisplayText.Thousands(result.GachaCurrency)}");
            lines.Add($"ゴールド +{DisplayText.Thousands(result.Gold)}");
            lines.Add($"サポート強化pt +{DisplayText.Thousands(result.SupportPoints)}");
            lines.Add($"経験値 +{DisplayText.Thousands(result.Exp)}　（プレイヤーLv {playerLevelCatalog.GetLevel(result.PlayerExp)}）");
            return new ProduceResultViewDto($"ランク {DisplayText.Rank(result.Rank)}", lines);
        }
    }
}
