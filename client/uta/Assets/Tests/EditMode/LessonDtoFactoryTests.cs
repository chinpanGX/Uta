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
            return new LessonDtoFactory(LessonTestData.Cards(), LessonTestData.Drinks(), LessonTestData.Items());
        }

        private static ProduceExamTurn[] Turns()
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
            return LessonTestData.State(ProducePhase.Exam,
                LessonTestData.Lesson(LessonKind.MidExam, maxTurns: 4, turn: turn, paramGained: 1240, examTurns: Turns(), npcScores: new[] { 1500, 1000, 900 }));
        }

        [Test]
        public void Create_Lesson_HeaderProgressStatus()
        {
            var status = new int[13];
            status[1] = 3;
            status[4] = 50;
            var dto = Build().Create(LessonTestData.State(ProducePhase.Lesson,
                LessonTestData.Lesson(LessonKind.Special, ParamKind.Rhythm, 6, 3, 62, 7, statusValues: status), hp: 18, maxHp: 30));
            Assert.AreEqual("特別レッスン（律動）", dto.Title);
            Assert.AreEqual("残り 4 / 6", dto.TurnText);
            CollectionAssert.AreEqual(new[] { "獲得 62　クリア目標 85　パーフェクト 170" }, dto.ProgressLines);
            CollectionAssert.AreEqual(new[] { "体力 18 / 30　元気 7", "好調 3　集中強化 50%", "スキルカード使用 残り 1" }, dto.StatusLines);
        }

        [Test]
        public void Create_Exam_ScoreRankAndTurns()
        {
            var dto = Build().Create(ExamState(2));
            Assert.AreEqual("中間試験", dto.Title);
            Assert.AreEqual("残り 3 / 4", dto.TurnText);
            CollectionAssert.AreEqual(new[] { "スコア 1,240　順位 2 位", "このターン: 律動（ボーナス 285%）", "次: 表現→歌唱" }, dto.ProgressLines);
        }

        [Test]
        public void Create_ExamLastTurn_NoNextLine()
        {
            var dto = Build().Create(ExamState(4));
            CollectionAssert.Contains(dto.ProgressLines, "このターン: 歌唱（ボーナス 200%）");
            foreach (var line in dto.ProgressLines)
            {
                Assert.IsFalse(line.StartsWith("次:"));
            }
        }

        [Test]
        public void Create_ExamTurnZero_ScoreOnly()
        {
            var dto = Build().Create(ExamState(0));
            Assert.AreEqual(1, dto.ProgressLines.Count);
            Assert.AreEqual("残り 4 / 4", dto.TurnText);
        }

        [Test]
        public void Create_ParamBonuses_OneLineEach()
        {
            var dto = Build().Create(LessonTestData.State(ProducePhase.Lesson,
                LessonTestData.Lesson(paramBonuses: new[] { new ProduceParamBonus(30, 2), new ProduceParamBonus(50, 1) })));
            CollectionAssert.AreEqual(new[]
            {
                "体力 18 / 30　元気 0", "パラメータ上昇量増加 30%（残り 2 ターン）", "パラメータ上昇量増加 50%（残り 1 ターン）", "スキルカード使用 残り 1",
            }, dto.StatusLines);
        }

        [Test]
        public void Create_StatusValuesShort_ReadsExisting()
        {
            var dto = Build().Create(LessonTestData.State(ProducePhase.Lesson, LessonTestData.Lesson(statusValues: new[] { 0, 2 })));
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
            var dto = Build().Create(LessonTestData.State(ProducePhase.Lesson,
                LessonTestData.Lesson(drawPile: new[] { 4, 5, 6 }, discard: new[] { 7 })));
            Assert.AreEqual("山札 3　捨札 1　除外 0", dto.PilesLabel);
        }

        [Test]
        public void Create_Hand_EnabledFollowsUsableHand()
        {
            var dto = Build().Create(LessonTestData.State(ProducePhase.Lesson,
                LessonTestData.Lesson(hand: new[] { 1, 2 }, usableHand: new[] { true, false })));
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
            var dto = Build().Create(LessonTestData.State(ProducePhase.Lesson, LessonTestData.Lesson(hand: new[] { 1, 2 })));
            Assert.IsTrue(dto.Hand[0].Enabled);
            Assert.IsTrue(dto.Hand[1].Enabled);
        }

        [Test]
        public void Create_UsableHandShorter_OutOfRangeEnabled()
        {
            var dto = Build().Create(LessonTestData.State(ProducePhase.Lesson,
                LessonTestData.Lesson(hand: new[] { 1, 2, 3 }, usableHand: new[] { false })));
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
            var s = LessonTestData.State(ProducePhase.Lesson, LessonTestData.Lesson(paramGained: 10));
            Assert.AreEqual("変化なし", Build().DiffText(s, s));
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

        private static LessonViewDto CreateWithDrinks(ProducePhase phase, params int[] drinks)
        {
            return Build().Create(LessonTestData.State(phase, LessonTestData.Lesson(), drinks: drinks));
        }

        [Test]
        public void Create_Drinks_LabelAndEnabled()
        {
            var dto = CreateWithDrinks(ProducePhase.Lesson, 1, 2);
            Assert.AreEqual("ドリンク 2 / 3", dto.DrinksLabel);
            Assert.IsTrue(dto.DrinksEnabled);
        }

        [Test]
        public void Create_DrinksInExam_Enabled()
        {
            var dto = Build().Create(LessonTestData.State(ProducePhase.Exam, LessonTestData.Lesson(LessonKind.MidExam), drinks: new[] { 1 }));
            Assert.IsTrue(dto.DrinksEnabled);
        }

        [Test]
        public void Create_NoDrinks_Disabled()
        {
            var dto = CreateWithDrinks(ProducePhase.Lesson);
            Assert.AreEqual("ドリンク 0 / 3", dto.DrinksLabel);
            Assert.IsFalse(dto.DrinksEnabled);
        }

        [Test]
        public void Create_DrinksInOtherPhase_Disabled()
        {
            Assert.IsFalse(CreateWithDrinks(ProducePhase.ExamResult, 1).DrinksEnabled);
        }

        [Test]
        public void ChooseDrink_TextAndLabels()
        {
            var state = LessonTestData.State(ProducePhase.Lesson, LessonTestData.Lesson(), drinks: new[] { 1, 2 });
            Assert.AreEqual("どのドリンクにしますか？\nテストドリンク: ドリンクの説明\n理論ドリンク: 理論の説明", Build().ChooseDrinkText(state));
            CollectionAssert.AreEqual(new[] { "テストドリンク", "理論ドリンク", "やめる" }, Build().ChooseDrinkLabels(state));
        }

        [Test]
        public void StepResultText_ActionDiffAndTriggered()
        {
            var before = LessonTestData.State(ProducePhase.Lesson, LessonTestData.Lesson(produceItemRemainingCounts: new[] { 2 }), produceItems: new[] { 1 });
            var after = LessonTestData.State(ProducePhase.Lesson,
                LessonTestData.Lesson(paramGained: 10, produceItemRemainingCounts: new[] { 1 }), produceItems: new[] { 1 });
            Assert.AreEqual("「テストドリンク」を使用　獲得 +10　発動 テストアイテム", Build().StepResultText(before, after, "「テストドリンク」を使用"));
        }

        [Test]
        public void LessonEndText_DrinkGained_AppendsLine()
        {
            var before = LessonTestData.State(ProducePhase.Lesson, LessonTestData.Lesson());
            var after = LessonTestData.State(ProducePhase.WeekSelect, drinks: new[] { 1 });
            Assert.AreEqual("レッスン終了\n\nドリンク「テストドリンク」を獲得\nドリンクの説明", Build().LessonEndText(before, after, null));
        }

        [Test]
        public void UseConfirmText_JoinsCardTexts()
        {
            var state = LessonTestData.State(ProducePhase.Lesson, LessonTestData.Lesson(hand: new[] { 1 }));
            var row = Build().Create(state).Hand[0];
            Assert.AreEqual("テストカード [SR] アクティブ\n消費 4\n通常の説明\n\n使用しますか？", Build().UseConfirmText(row));
        }
    }
}
