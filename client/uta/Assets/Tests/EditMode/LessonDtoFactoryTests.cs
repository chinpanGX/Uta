using System;
using NUnit.Framework;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Produce;
using Uta.Shared.Domain.Lesson;
using Uta.Shared.Domain.Produce;

namespace Uta.Client.Tests
{
    public sealed class LessonDtoFactoryTests
    {
        private static LessonDtoFactory Build()
        {
            return new LessonDtoFactory(LessonTestData.Cards());
        }

        private static ProduceExamTurn[] ExamTurns()
        {
            return new[]
            {
                new ProduceExamTurn(ParamKind.Singing, 100),
                new ProduceExamTurn(ParamKind.Rhythm, 285),
                new ProduceExamTurn(ParamKind.Expression, 150),
                new ProduceExamTurn(ParamKind.Singing, 200),
            };
        }

        private static ProduceStateResult ExamState(int turn)
        {
            var lesson = LessonTestData.Lesson(LessonKind.MidExam, maxTurns: 4, turn: turn, paramGained: 1240, examTurns: ExamTurns(),
                npcScores: new[] { 1500, 1000, 900 });
            return LessonTestData.State(ProducePhase.Exam, lesson);
        }

        [Test]
        public void Create_Lesson_HeaderProgressStatus()
        {
            var statusValues = new int[13];
            statusValues[1] = 3;
            statusValues[4] = 50;
            var lesson = LessonTestData.Lesson(LessonKind.Special, ParamKind.Rhythm, maxTurns: 6, turn: 3, paramGained: 62, shield: 7, statusValues: statusValues);
            var state = LessonTestData.State(ProducePhase.Lesson, lesson, hp: 18, maxHp: 30);

            var dto = Build().Create(state);

            Assert.AreEqual("特別レッスン（律動）", dto.Title);
            Assert.AreEqual("残り 4 / 6", dto.TurnText);
            Assert.AreEqual(new[] { "獲得 62　クリア目標 85　パーフェクト 170" }, dto.ProgressLines);
            Assert.AreEqual(new[] { "体力 18 / 30　元気 7", "好調 3　集中強化 50%", "スキルカード使用 残り 1" }, dto.StatusLines);
        }

        [Test]
        public void Create_Exam_ScoreRankAndTurns()
        {
            var dto = Build().Create(ExamState(2));

            Assert.AreEqual("中間試験", dto.Title);
            Assert.AreEqual("残り 3 / 4", dto.TurnText);
            Assert.AreEqual(new[] { "スコア 1,240　順位 2 位", "このターン: 律動（ボーナス 285%）", "次: 表現→歌唱" }, dto.ProgressLines);
        }

        [Test]
        public void Create_ExamLastTurn_NoNextLine()
        {
            var dto = Build().Create(ExamState(4));

            CollectionAssert.Contains(dto.ProgressLines, "このターン: 歌唱（ボーナス 200%）");
            foreach (var line in dto.ProgressLines)
            {
                Assert.IsFalse(line.StartsWith("次:", StringComparison.Ordinal));
            }
        }

        [Test]
        public void Create_ExamTurnZero_ScoreOnly()
        {
            var dto = Build().Create(ExamState(0));

            Assert.AreEqual(1, dto.ProgressLines.Count);
            Assert.AreEqual("スコア 1,240　順位 2 位", dto.ProgressLines[0]);
            Assert.AreEqual("残り 4 / 4", dto.TurnText);
        }

        [Test]
        public void Create_ParamBonuses_OneLineEach()
        {
            var lesson = LessonTestData.Lesson(paramBonuses: new[] { new ProduceParamBonus(30, 2), new ProduceParamBonus(50, 1) });

            var dto = Build().Create(LessonTestData.State(ProducePhase.Lesson, lesson));

            Assert.AreEqual(4, dto.StatusLines.Count);
            Assert.AreEqual("パラメータ上昇量増加 30%（残り 2 ターン）", dto.StatusLines[1]);
            Assert.AreEqual("パラメータ上昇量増加 50%（残り 1 ターン）", dto.StatusLines[2]);
            Assert.AreEqual("スキルカード使用 残り 1", dto.StatusLines[3]);
        }

        [Test]
        public void Create_StatusValuesShort_ReadsExisting()
        {
            var lesson = LessonTestData.Lesson(statusValues: new[] { 0, 2 });

            var dto = Build().Create(LessonTestData.State(ProducePhase.Lesson, lesson));

            CollectionAssert.Contains(dto.StatusLines, "好調 2");
        }

        [Test]
        public void Create_NoStatus_NoStatusLine()
        {
            var dto = Build().Create(LessonTestData.State(ProducePhase.Lesson, LessonTestData.Lesson()));

            Assert.AreEqual(2, dto.StatusLines.Count);
        }

        [Test]
        public void Create_PilesLabel()
        {
            var lesson = LessonTestData.Lesson(drawPile: new[] { 4, 5, 6 }, discard: new[] { 7 });

            var dto = Build().Create(LessonTestData.State(ProducePhase.Lesson, lesson));

            Assert.AreEqual("山札 3　捨札 1　除外 0", dto.PilesLabel);
        }

        [Test]
        public void Create_Hand_EnabledFollowsUsableHand()
        {
            var lesson = LessonTestData.Lesson(hand: new[] { 1, 2 }, usableHand: new[] { true, false });

            var dto = Build().Create(LessonTestData.State(ProducePhase.Lesson, lesson));

            Assert.AreEqual(2, dto.Hand.Count);
            Assert.AreEqual(1, dto.Hand[0].InstanceId);
            Assert.IsTrue(dto.Hand[0].Enabled);
            Assert.AreEqual("テストカード [SR] アクティブ", dto.Hand[0].Card.Title);
            Assert.AreEqual(2, dto.Hand[1].InstanceId);
            Assert.IsFalse(dto.Hand[1].Enabled);
            Assert.AreEqual("不調カード [N] 不調", dto.Hand[1].Card.Title);
        }

        [Test]
        public void Create_UsableHandEmpty_AllEnabled()
        {
            var lesson = LessonTestData.Lesson(hand: new[] { 1, 2 });

            var dto = Build().Create(LessonTestData.State(ProducePhase.Lesson, lesson));

            Assert.IsTrue(dto.Hand[0].Enabled);
            Assert.IsTrue(dto.Hand[1].Enabled);
        }

        [Test]
        public void Create_UsableHandShorter_OutOfRangeEnabled()
        {
            var lesson = LessonTestData.Lesson(hand: new[] { 1, 2, 3 }, usableHand: new[] { false });

            var dto = Build().Create(LessonTestData.State(ProducePhase.Lesson, lesson));

            Assert.IsFalse(dto.Hand[0].Enabled);
            Assert.IsTrue(dto.Hand[1].Enabled);
            Assert.IsTrue(dto.Hand[2].Enabled);
        }

        [Test]
        public void Create_NoLesson_Throws()
        {
            Assert.Throws<ArgumentException>(() => Build().Create(LessonTestData.State(ProducePhase.WeekSelect)));
        }

        [Test]
        public void DiffText_Lesson_JoinsNonZero()
        {
            var before = LessonTestData.State(ProducePhase.Lesson, LessonTestData.Lesson(paramGained: 10, shield: 0), hp: 18);
            var after = LessonTestData.State(ProducePhase.Lesson, LessonTestData.Lesson(paramGained: 33, shield: 2), hp: 14);

            Assert.AreEqual("獲得 +23　体力 -4　元気 +2", Build().DiffText(before, after));
        }

        [Test]
        public void DiffText_NoChange_ReturnsNoChange()
        {
            var before = LessonTestData.State(ProducePhase.Lesson, LessonTestData.Lesson(paramGained: 10), hp: 18);
            var after = LessonTestData.State(ProducePhase.Lesson, LessonTestData.Lesson(paramGained: 10), hp: 18);

            Assert.AreEqual("変化なし", Build().DiffText(before, after));
        }

        [Test]
        public void DiffText_Exam_UsesScore()
        {
            var before = LessonTestData.State(ProducePhase.Exam, LessonTestData.Lesson(LessonKind.MidExam, paramGained: 100));
            var after = LessonTestData.State(ProducePhase.Exam, LessonTestData.Lesson(LessonKind.MidExam, paramGained: 160));

            Assert.AreEqual("スコア +60", Build().DiffText(before, after));
        }

        [Test]
        public void LessonEndText_WithStartHp_UsesWholeLessonHp()
        {
            var before = LessonTestData.State(ProducePhase.Lesson, LessonTestData.Lesson(), hp: 14, rhythm: 200);
            var after = LessonTestData.State(ProducePhase.WeekSelect, hp: 20, rhythm: 262);

            Assert.AreEqual("レッスン終了\n律動 +62\n体力 +2", Build().LessonEndText(before, after, 18));
        }

        [Test]
        public void LessonEndText_NoStartHp_OmitsHp()
        {
            var before = LessonTestData.State(ProducePhase.Lesson, LessonTestData.Lesson(), hp: 14, rhythm: 200);
            var after = LessonTestData.State(ProducePhase.WeekSelect, hp: 20, rhythm: 262);

            Assert.AreEqual("レッスン終了\n律動 +62", Build().LessonEndText(before, after, null));
        }

        [Test]
        public void LessonEndText_NoChange_OnlyTitle()
        {
            var before = LessonTestData.State(ProducePhase.Lesson, LessonTestData.Lesson(), hp: 18, rhythm: 200);
            var after = LessonTestData.State(ProducePhase.WeekSelect, hp: 18, rhythm: 200);

            Assert.AreEqual("レッスン終了", Build().LessonEndText(before, after, 18));
        }

        [Test]
        public void UseConfirmText_JoinsCardTexts()
        {
            var lesson = LessonTestData.Lesson(hand: new[] { 1 });
            var dto = Build().Create(LessonTestData.State(ProducePhase.Lesson, lesson));

            Assert.AreEqual("テストカード [SR] アクティブ\n消費 4\n通常の説明\n\n使用しますか？", Build().UseConfirmText(dto.Hand[0]));
        }
    }
}
