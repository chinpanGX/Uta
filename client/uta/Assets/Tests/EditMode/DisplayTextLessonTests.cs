using NUnit.Framework;
using Uta.Client.Presentation.Common;
using Uta.Shared.Domain.Lesson;
using Uta.Shared.Domain.Produce;

namespace Uta.Client.Tests
{
    public sealed class DisplayTextLessonTests
    {
        [Test]
        public void LessonKindName_AllValues()
        {
            Assert.That(DisplayText.LessonKindName(LessonKind.Normal), Is.EqualTo("レッスン"));
            Assert.That(DisplayText.LessonKindName(LessonKind.Special), Is.EqualTo("特別レッスン"));
            Assert.That(DisplayText.LessonKindName(LessonKind.Finishing), Is.EqualTo("仕上げレッスン"));
            Assert.That(DisplayText.LessonKindName(LessonKind.MidExam), Is.EqualTo("中間試験"));
            Assert.That(DisplayText.LessonKindName(LessonKind.FinalExam), Is.EqualTo("最終試験"));
            Assert.That(DisplayText.LessonKindName(LessonKind.Nothing), Is.EqualTo("-"));
            Assert.That(DisplayText.LessonKindName((LessonKind)99), Is.EqualTo("99"));
        }

        [Test]
        public void Status_AllValues()
        {
            Assert.That(DisplayText.Status(StatusKind.GoodCondition), Is.EqualTo("好調"));
            Assert.That(DisplayText.Status(StatusKind.Excellent), Is.EqualTo("絶好調"));
            Assert.That(DisplayText.Status(StatusKind.Focus), Is.EqualTo("集中"));
            Assert.That(DisplayText.Status(StatusKind.FocusBoost), Is.EqualTo("集中強化"));
            Assert.That(DisplayText.Status(StatusKind.Impression), Is.EqualTo("好印象"));
            Assert.That(DisplayText.Status(StatusKind.ImpressionBoost), Is.EqualTo("好印象強化"));
            Assert.That(DisplayText.Status(StatusKind.Motivation), Is.EqualTo("やる気"));
            Assert.That(DisplayText.Status(StatusKind.CostHalf), Is.EqualTo("消費体力減少"));
            Assert.That(DisplayText.Status(StatusKind.CostDouble), Is.EqualTo("消費体力増加"));
            Assert.That(DisplayText.Status(StatusKind.CostReduce), Is.EqualTo("消費体力削減"));
            Assert.That(DisplayText.Status(StatusKind.ShieldGainBlock), Is.EqualTo("元気増加無効"));
            Assert.That(DisplayText.Status(StatusKind.DebuffGuard), Is.EqualTo("低下状態無効"));
            Assert.That(DisplayText.Status(StatusKind.Nothing), Is.EqualTo("-"));
        }

        [Test]
        public void Status_Unknown_ToString()
        {
            Assert.That(DisplayText.Status((StatusKind)99), Is.EqualTo("99"));
        }

        [Test]
        public void Rank_AllValues()
        {
            Assert.That(DisplayText.Rank(ProduceRank.F), Is.EqualTo("F"));
            Assert.That(DisplayText.Rank(ProduceRank.E), Is.EqualTo("E"));
            Assert.That(DisplayText.Rank(ProduceRank.D), Is.EqualTo("D"));
            Assert.That(DisplayText.Rank(ProduceRank.C), Is.EqualTo("C"));
            Assert.That(DisplayText.Rank(ProduceRank.CPlus), Is.EqualTo("C+"));
            Assert.That(DisplayText.Rank(ProduceRank.B), Is.EqualTo("B"));
            Assert.That(DisplayText.Rank(ProduceRank.BPlus), Is.EqualTo("B+"));
            Assert.That(DisplayText.Rank(ProduceRank.A), Is.EqualTo("A"));
            Assert.That(DisplayText.Rank(ProduceRank.APlus), Is.EqualTo("A+"));
            Assert.That(DisplayText.Rank(ProduceRank.S), Is.EqualTo("S"));
            Assert.That(DisplayText.Rank(ProduceRank.SPlus), Is.EqualTo("S+"));
            Assert.That(DisplayText.Rank(ProduceRank.SS), Is.EqualTo("SS"));
            Assert.That(DisplayText.Rank(ProduceRank.SSPlus), Is.EqualTo("SS+"));
            Assert.That(DisplayText.Rank(ProduceRank.Nothing), Is.EqualTo("-"));
        }

        [Test]
        public void ExamResultText_AllValues()
        {
            Assert.That(DisplayText.ExamResultText(ExamResultKind.MidFailed), Is.EqualTo("中間試験で不合格"));
            Assert.That(DisplayText.ExamResultText(ExamResultKind.FinalFailed), Is.EqualTo("最終試験で不合格"));
            Assert.That(DisplayText.ExamResultText(ExamResultKind.FinalPassed), Is.EqualTo("最終試験に合格"));
            Assert.That(DisplayText.ExamResultText(ExamResultKind.Nothing), Is.EqualTo(""));
        }

        [Test]
        public void ExamKindName_AllValues()
        {
            Assert.That(DisplayText.ExamKindName(ExamKind.Mid), Is.EqualTo("中間試験"));
            Assert.That(DisplayText.ExamKindName(ExamKind.Final), Is.EqualTo("最終試験"));
            Assert.That(DisplayText.ExamKindName(ExamKind.Nothing), Is.EqualTo("試験"));
        }

        [Test]
        public void Thousands_Groups()
        {
            Assert.That(DisplayText.Thousands(1234), Is.EqualTo("1,234"));
            Assert.That(DisplayText.Thousands(0), Is.EqualTo("0"));
            Assert.That(DisplayText.Thousands(-1234), Is.EqualTo("-1,234"));
        }

        [Test]
        public void Signed_Values()
        {
            Assert.That(DisplayText.Signed(3), Is.EqualTo("+3"));
            Assert.That(DisplayText.Signed(0), Is.EqualTo("+0"));
            Assert.That(DisplayText.Signed(-2), Is.EqualTo("-2"));
        }
    }
}
