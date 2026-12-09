using System;
using NUnit.Framework;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Produce;
using Uta.Shared.Domain.Lesson;
using Uta.Shared.Domain.Produce;

namespace Uta.Client.Tests
{
    public sealed class ExamResultDtoFactoryTests
    {
        private static ProduceStateResult Mid(ProducePhase phase = ProducePhase.ExamResult, bool passed = true, int retryLeft = 1)
        {
            return LessonTestData.State(phase, examResult: new ProduceExamResult(ExamKind.Mid, 0, 1388, 2, new[] { 1440, 1170, 900 }, passed), examRetryLeft: retryLeft);
        }

        private static void AssertRow(ExamRankingRowViewDto row, string text, bool isPlayer)
        {
            Assert.AreEqual(text, row.Text);
            Assert.AreEqual(isPlayer, row.IsPlayer);
        }

        [Test]
        public void Create_FirstAttempt_TitleIsOne()
        {
            var dto = new ExamResultDtoFactory().Create(Mid());
            Assert.AreEqual("中間試験 結果（1 回目）", dto.Title);
            Assert.AreEqual("合格！", dto.Outcome);
        }

        [Test]
        public void Create_RankingMarksPlayer()
        {
            var r = new ExamResultDtoFactory().Create(Mid()).Ranking;
            Assert.AreEqual(4, r.Count);
            AssertRow(r[0], "1位　ライバル 1　1,440", false);
            AssertRow(r[1], "2位　あなた　1,388 ◀", true);
            AssertRow(r[2], "3位　ライバル 2　1,170", false);
            AssertRow(r[3], "4位　ライバル 3　900", false);
        }

        [Test]
        public void Create_Ties_PlayerFirst()
        {
            var state = LessonTestData.State(ProducePhase.ExamResult, examResult: new ProduceExamResult(ExamKind.Mid, 0, 100, 2, new[] { 150, 100, 50 }, true));
            var r = new ExamResultDtoFactory().Create(state).Ranking;
            AssertRow(r[0], "1位　ライバル 1　150", false);
            AssertRow(r[1], "2位　あなた　100 ◀", true);
            AssertRow(r[2], "3位　ライバル 2　100", false);
            AssertRow(r[3], "4位　ライバル 3　50", false);
        }

        [Test]
        public void Create_RetryAvailablePassed()
        {
            var dto = new ExamResultDtoFactory().Create(Mid(retryLeft: 2));
            Assert.AreEqual("再挑戦（残り 2）", dto.RetryLabel);
            Assert.AreEqual("次へ", dto.NextLabel);
            Assert.IsTrue(dto.RetryAvailable);
            Assert.IsTrue(dto.Passed);
        }

        [Test]
        public void Create_RetryAvailableFailed()
        {
            var dto = new ExamResultDtoFactory().Create(Mid(passed: false));
            Assert.AreEqual("プロデュース終了", dto.NextLabel);
            Assert.AreEqual("不合格", dto.Outcome);
            Assert.IsFalse(dto.Passed);
        }

        [Test]
        public void Create_NoRetry_NextOnly()
        {
            var dto = new ExamResultDtoFactory().Create(Mid(ProducePhase.WeekSelect));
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
