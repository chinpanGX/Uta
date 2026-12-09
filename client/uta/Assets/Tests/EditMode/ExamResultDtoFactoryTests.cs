using NUnit.Framework;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Produce;
using Uta.Shared.Domain.Produce;

namespace Uta.Client.Tests
{
    public sealed class ExamResultDtoFactoryTests
    {
        private static ProduceExamResult Result(bool passed = true, int score = 1388, int rank = 2, int[] npc = null)
        {
            return new ProduceExamResult(ExamKind.Mid, 0, score, rank, npc ?? new[] { 1440, 1170, 900 }, passed);
        }

        [Test]
        public void Create_FirstAttempt_TitleIsOne()
        {
            var dto = new ExamResultDtoFactory().Create(LessonTestData.State(ProducePhase.ExamResult, examResult: Result()));

            Assert.AreEqual("中間試験 結果（1 回目）", dto.Title);
            Assert.AreEqual("合格！", dto.Outcome);
        }

        [Test]
        public void Create_RankingMarksPlayer()
        {
            var dto = new ExamResultDtoFactory().Create(LessonTestData.State(ProducePhase.ExamResult, examResult: Result()));

            Assert.AreEqual(4, dto.Ranking.Count);
            Assert.AreEqual("1位　ライバル 1　1,440", dto.Ranking[0].Text);
            Assert.IsFalse(dto.Ranking[0].IsPlayer);
            Assert.AreEqual("2位　あなた　1,388 ◀", dto.Ranking[1].Text);
            Assert.IsTrue(dto.Ranking[1].IsPlayer);
            Assert.AreEqual("3位　ライバル 2　1,170", dto.Ranking[2].Text);
            Assert.IsFalse(dto.Ranking[2].IsPlayer);
            Assert.AreEqual("4位　ライバル 3　900", dto.Ranking[3].Text);
            Assert.IsFalse(dto.Ranking[3].IsPlayer);
        }

        [Test]
        public void Create_Ties_PlayerFirst()
        {
            var result = Result(score: 100, rank: 2, npc: new[] { 150, 100, 50 });

            var dto = new ExamResultDtoFactory().Create(LessonTestData.State(ProducePhase.ExamResult, examResult: result));

            Assert.AreEqual("1位　ライバル 1　150", dto.Ranking[0].Text);
            Assert.AreEqual("2位　あなた　100 ◀", dto.Ranking[1].Text);
            Assert.AreEqual("3位　ライバル 2　100", dto.Ranking[2].Text);
            Assert.AreEqual("4位　ライバル 3　50", dto.Ranking[3].Text);
        }

        [Test]
        public void Create_RetryAvailablePassed()
        {
            var dto = new ExamResultDtoFactory().Create(LessonTestData.State(ProducePhase.ExamResult, examResult: Result(true), examRetryLeft: 2));

            Assert.AreEqual("再挑戦（残り 2）", dto.RetryLabel);
            Assert.AreEqual("次へ", dto.NextLabel);
            Assert.IsTrue(dto.RetryAvailable);
            Assert.IsTrue(dto.Passed);
        }

        [Test]
        public void Create_RetryAvailableFailed()
        {
            var dto = new ExamResultDtoFactory().Create(LessonTestData.State(ProducePhase.ExamResult, examResult: Result(false), examRetryLeft: 1));

            Assert.AreEqual("プロデュース終了", dto.NextLabel);
            Assert.AreEqual("不合格", dto.Outcome);
            Assert.IsFalse(dto.Passed);
        }

        [Test]
        public void Create_NoRetry_NextOnly()
        {
            var dto = new ExamResultDtoFactory().Create(LessonTestData.State(ProducePhase.WeekSelect, examResult: Result()));

            Assert.IsNull(dto.RetryLabel);
            Assert.AreEqual("次へ", dto.NextLabel);
            Assert.IsFalse(dto.RetryAvailable);
        }

        [Test]
        public void Create_NoResult_Placeholder()
        {
            var dto = new ExamResultDtoFactory().Create(LessonTestData.State(ProducePhase.ExamResult));

            Assert.AreEqual("試験結果", dto.Title);
            Assert.AreEqual(0, dto.Ranking.Count);
            Assert.AreEqual("結果がありません。", dto.Outcome);
            Assert.IsNull(dto.RetryLabel);
            Assert.AreEqual("次へ", dto.NextLabel);
        }
    }
}
