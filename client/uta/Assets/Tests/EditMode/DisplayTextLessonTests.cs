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
            Assert.AreEqual("レッスン", DisplayText.LessonKindName(LessonKind.Normal));
            Assert.AreEqual("特別レッスン", DisplayText.LessonKindName(LessonKind.Special));
            Assert.AreEqual("仕上げレッスン", DisplayText.LessonKindName(LessonKind.Finishing));
            Assert.AreEqual("中間試験", DisplayText.LessonKindName(LessonKind.MidExam));
            Assert.AreEqual("最終試験", DisplayText.LessonKindName(LessonKind.FinalExam));
            Assert.AreEqual("-", DisplayText.LessonKindName(LessonKind.Nothing));
            Assert.AreEqual("99", DisplayText.LessonKindName((LessonKind)99));
        }

        [Test]
        public void Status_AllValues()
        {
            Assert.AreEqual("好調", DisplayText.Status(StatusKind.GoodCondition));
            Assert.AreEqual("絶好調", DisplayText.Status(StatusKind.Excellent));
            Assert.AreEqual("集中", DisplayText.Status(StatusKind.Focus));
            Assert.AreEqual("集中強化", DisplayText.Status(StatusKind.FocusBoost));
            Assert.AreEqual("好印象", DisplayText.Status(StatusKind.Impression));
            Assert.AreEqual("好印象強化", DisplayText.Status(StatusKind.ImpressionBoost));
            Assert.AreEqual("やる気", DisplayText.Status(StatusKind.Motivation));
            Assert.AreEqual("消費体力減少", DisplayText.Status(StatusKind.CostHalf));
            Assert.AreEqual("消費体力増加", DisplayText.Status(StatusKind.CostDouble));
            Assert.AreEqual("消費体力削減", DisplayText.Status(StatusKind.CostReduce));
            Assert.AreEqual("元気増加無効", DisplayText.Status(StatusKind.ShieldGainBlock));
            Assert.AreEqual("低下状態無効", DisplayText.Status(StatusKind.DebuffGuard));
            Assert.AreEqual("-", DisplayText.Status(StatusKind.Nothing));
        }

        [Test]
        public void Status_Unknown_ToString()
        {
            Assert.AreEqual("99", DisplayText.Status((StatusKind)99));
        }

        [Test]
        public void Rank_AllValues()
        {
            Assert.AreEqual("F", DisplayText.Rank(ProduceRank.F));
            Assert.AreEqual("E", DisplayText.Rank(ProduceRank.E));
            Assert.AreEqual("D", DisplayText.Rank(ProduceRank.D));
            Assert.AreEqual("C", DisplayText.Rank(ProduceRank.C));
            Assert.AreEqual("C+", DisplayText.Rank(ProduceRank.CPlus));
            Assert.AreEqual("B", DisplayText.Rank(ProduceRank.B));
            Assert.AreEqual("B+", DisplayText.Rank(ProduceRank.BPlus));
            Assert.AreEqual("A", DisplayText.Rank(ProduceRank.A));
            Assert.AreEqual("A+", DisplayText.Rank(ProduceRank.APlus));
            Assert.AreEqual("S", DisplayText.Rank(ProduceRank.S));
            Assert.AreEqual("S+", DisplayText.Rank(ProduceRank.SPlus));
            Assert.AreEqual("SS", DisplayText.Rank(ProduceRank.SS));
            Assert.AreEqual("SS+", DisplayText.Rank(ProduceRank.SSPlus));
            Assert.AreEqual("-", DisplayText.Rank(ProduceRank.Nothing));
        }

        [Test]
        public void ExamResultText_AllValues()
        {
            Assert.AreEqual("中間試験で不合格", DisplayText.ExamResultText(ExamResultKind.MidFailed));
            Assert.AreEqual("最終試験で不合格", DisplayText.ExamResultText(ExamResultKind.FinalFailed));
            Assert.AreEqual("最終試験に合格", DisplayText.ExamResultText(ExamResultKind.FinalPassed));
            Assert.AreEqual("", DisplayText.ExamResultText(ExamResultKind.Nothing));
        }

        [Test]
        public void ExamKindName_AllValues()
        {
            Assert.AreEqual("中間試験", DisplayText.ExamKindName(ExamKind.Mid));
            Assert.AreEqual("最終試験", DisplayText.ExamKindName(ExamKind.Final));
            Assert.AreEqual("試験", DisplayText.ExamKindName(ExamKind.Nothing));
        }

        [Test]
        public void Thousands_Groups()
        {
            Assert.AreEqual("1,234", DisplayText.Thousands(1234));
            Assert.AreEqual("0", DisplayText.Thousands(0));
            Assert.AreEqual("-1,234", DisplayText.Thousands(-1234));
        }

        [Test]
        public void Signed_Values()
        {
            Assert.AreEqual("+3", DisplayText.Signed(3));
            Assert.AreEqual("+0", DisplayText.Signed(0));
            Assert.AreEqual("-2", DisplayText.Signed(-2));
        }
    }
}
