using NUnit.Framework;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Produce;
using Uta.Shared.Domain.Produce;

namespace Uta.Client.Tests
{
    public sealed class ProduceResultDtoFactoryTests
    {
        [Test]
        public void Create_Completed_RankAndLines()
        {
            var result = new ProduceEndResult(ProduceEndKind.Completed, ExamResultKind.FinalPassed, 12345, ProduceRank.APlus, 3456, 1, 300, 1500, 40, 120, 2640);
            var state = LessonTestData.State(ProducePhase.Finished, result: result, singing: 1000, rhythm: 862, expression: 745);

            var dto = new ProduceResultDtoFactory(TestPlayerLevels.Catalog()).Create(state);

            Assert.AreEqual("ランク A+", dto.Rank);
            Assert.AreEqual(new[]
            {
                "プロデュース完了",
                "評価値 12,345",
                "最終試験 1位　スコア 3,456",
                "最終試験に合格",
                "歌唱 1,000 / 律動 862 / 表現 745",
                "報酬",
                "ガチャ通貨 +300",
                "ゴールド +1,500",
                "サポート強化pt +40",
                "経験値 +120　（プレイヤーLv 12）",
            }, dto.Lines);
        }

        [Test]
        public void Create_MidFailed_NoFinalLine()
        {
            var result = new ProduceEndResult(ProduceEndKind.Completed, ExamResultKind.MidFailed, 2100, ProduceRank.C, 0, 0, 100, 500, 10, 60, 120);
            var state = LessonTestData.State(ProducePhase.Finished, result: result);

            var dto = new ProduceResultDtoFactory(TestPlayerLevels.Catalog()).Create(state);

            Assert.AreEqual("ランク C", dto.Rank);
            Assert.AreEqual(new[]
            {
                "プロデュース完了",
                "評価値 2,100",
                "中間試験で不合格",
                "歌唱 100 / 律動 200 / 表現 300",
                "報酬",
                "ガチャ通貨 +100",
                "ゴールド +500",
                "サポート強化pt +10",
                "経験値 +60　（プレイヤーLv 3）",
            }, dto.Lines);
        }

        [Test]
        public void Create_NoResult_Placeholder()
        {
            var dto = new ProduceResultDtoFactory(TestPlayerLevels.Catalog()).Create(LessonTestData.State(ProducePhase.Finished));

            Assert.AreEqual("-", dto.Rank);
            Assert.AreEqual(new[] { "結果はありません。" }, dto.Lines);
        }
    }
}
