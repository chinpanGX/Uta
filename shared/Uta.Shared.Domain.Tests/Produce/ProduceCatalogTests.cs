using System;
using System.Collections.Generic;
using System.Linq;
using Uta.Shared.Domain.Lesson;
using Uta.Shared.Domain.Produce;
using Xunit;

namespace Uta.Shared.Domain.Tests.Produce
{
    public class ProduceCatalogTests
    {
        private static readonly ProduceCatalog Catalog = TestProduceMaster.Create();

        [Fact]
        public void Create_RealMaster_ScenarioShape()
        {
            var scenario1 = Catalog.GetScenario(1);
            Assert.Equal(3, scenario1.WeekCount);
            Assert.Equal(1000, scenario1.ParamCap);
            Assert.Equal(3, scenario1.RetryCount);
            Assert.Equal(3, scenario1.Weeks.Count);

            var scenario2 = Catalog.GetScenario(2);
            Assert.Equal(13, scenario2.Weeks.Count);

            var week2 = scenario2.GetWeek(2);
            Assert.Equal(WeekKind.Action, week2.Kind);
            Assert.Equal(new[] { ActionKind.Class, ActionKind.Supply }, week2.Actions.ToArray());
            Assert.Equal(3, week2.ClassOptions.Count);
            AssertOption(week2.ClassOptions[0], 8, 40, true);
            AssertOption(week2.ClassOptions[1], 4, 30, true);
            AssertOption(week2.ClassOptions[2], 0, 15, true);

            var week6 = scenario2.GetWeek(6);
            Assert.Equal(WeekKind.MidExam, week6.Kind);
            Assert.Equal(900, week6.ExamEarlyEndScore);
            Assert.Equal(900, week6.RivalBaseScore);

            var week13 = scenario2.GetWeek(13);
            Assert.Equal(WeekKind.FinalExam, week13.Kind);
            Assert.Equal(2250, week13.RivalBaseScore);

            var first = scenario1.GetWeek(1);
            Assert.Equal(5, first.GetTurns(Plan.Sense));
            Assert.Equal(6, first.GetTurns(Plan.Logic));
            Assert.Equal(25, first.ClearTarget);
            Assert.Equal(50, first.PerfectTarget);
        }

        [Fact]
        public void Create_RealMaster_IdolAndSupport()
        {
            var idol = Catalog.GetIdol(1);
            Assert.Equal(Plan.Sense, idol.Plan);
            Assert.Equal(30, idol.MaxHp);
            Assert.Equal(ParamKind.Singing, idol.FirstParam);
            Assert.Equal(ParamKind.Rhythm, idol.SecondParam);
            Assert.Equal(ParamKind.Expression, idol.ThirdParam);
            Assert.Equal(107, idol.UniqueCardId);
            Assert.Equal(new[] { 104, 101, 101 }, idol.RecommendCardIds.ToArray());
            Assert.Equal(30, idol.GetInitialParam(ParamKind.Singing));
            Assert.Equal(50, idol.GetBonusPerThousand(ParamKind.Singing));
            Assert.Equal(ParamKind.Rhythm, idol.GetExamParam(2));

            var support = Catalog.GetSupportCard(9);
            Assert.Equal(Rarity.SSR, support.Rarity);
            Assert.Equal(60, support.MaxLevelAtFullLimitBreak);
            Assert.Equal(2, support.Abilities.Count);
            var ability = support.Abilities[0];
            Assert.Equal(SupportAbilityKind.InitialParam, ability.Kind);
            Assert.Equal(ParamKind.Singing, ability.Param);
            Assert.Equal(15, ability.ValueAtLv1);
            Assert.Equal(65, ability.ValueAtMax);
        }

        [Fact]
        public void Create_RealMaster_Tables()
        {
            Assert.Equal(new[] { 1, 1, 2, 3, 3 }, Catalog.CommonDeckCardIds.ToArray());
            Assert.Equal(10, Catalog.GetOfferWeight(Rarity.SSR));
            Assert.Equal(30, Catalog.GetOfferWeight(Rarity.N));
            Assert.Equal(30, Catalog.GetMaxLevel(Rarity.R, 2));
            Assert.Equal(60, Catalog.GetMaxLevel(Rarity.SSR, 4));
            Assert.Equal(30, Catalog.GetExamRankParamAll(ExamKind.Final, 1));
            Assert.Equal(5, Catalog.GetExamRankParamAll(ExamKind.Mid, 3));
            Assert.Equal(0, Catalog.GetExamRankParamAll(ExamKind.Mid, 4));
            Assert.Equal(225, Catalog.ScoreBonusA);
            Assert.Equal(190, Catalog.GetScoreBonusB(1));
            Assert.Equal(150, Catalog.GetScoreBonusB(2));
            Assert.Equal(120, Catalog.GetScoreBonusB(3));
            Assert.Equal(7, Catalog.EvaluationScoreBands.Count);
            Assert.Equal(0, Catalog.EvaluationScoreBands[0].MinScore);
            Assert.Equal(13, Catalog.EvaluationRanks.Count);
            Assert.Equal(ProduceRank.F, Catalog.EvaluationRanks[0].Rank);
            Assert.Equal(ProduceRank.SSPlus, Catalog.EvaluationRanks[12].Rank);

            var pattern = Catalog.GetExamPattern(1);
            Assert.Equal(new[] { 4, 3, 2 }, pattern.GetTurnCounts(ExamKind.Mid, Plan.Sense));
            Assert.Equal(new[] { 5, 4, 3 }, pattern.GetTurnCounts(ExamKind.Final, Plan.Sense));
            Assert.Equal(new[] { 5, 3, 3 }, pattern.GetTurnCounts(ExamKind.Final, Plan.Logic));
            Assert.Equal(1500, pattern.FirstTurnSecondRatePerTenThousand);
        }

        [Fact]
        public void GetScenario_Unknown_Throws()
        {
            Assert.Throws<KeyNotFoundException>(() => Catalog.GetScenario(99999));
            Assert.Throws<KeyNotFoundException>(() => Catalog.GetIdol(99999));
            Assert.Throws<KeyNotFoundException>(() => Catalog.GetSupportCard(99999));
            Assert.Throws<KeyNotFoundException>(() => Catalog.GetExamPattern(99999));
        }

        [Fact]
        public void Create_DuplicateScenario_Throws()
        {
            var rows = TestProduceMaster.LoadRows();
            rows.Scenarios = rows.Scenarios.Concat(new[] { rows.Scenarios.First(x => x.ScenarioId == 1) }).ToList();

            AssertThrowsContaining(rows, "Scenario 1", "重複");
        }

        [Fact]
        public void Create_LastWeekNotFinalExam_Throws()
        {
            var rows = TestProduceMaster.LoadRows();
            ChangeScenario1LastWeek(rows);

            AssertThrowsContaining(rows, "FinalExam");
        }

        [Fact]
        public void Create_RestStartWeekZero_Throws()
        {
            var rows = TestProduceMaster.LoadRows();
            rows.Scenarios = rows.Scenarios
                .Select(s => s.ScenarioId == 1 ? new ScenarioRow(s.ScenarioId, s.Name, s.Difficulty, s.WeekCount, s.ParamCap, s.RetryCount, 0, s.ClearDrinkRatePerTenThousand, s.LessonClearPt, s.FinishingClearPt) : s)
                .ToArray();

            AssertThrowsContaining(rows, "Scenario 1", "RestStartWeek");
        }

        [Fact]
        public void Create_RealMaster_DrinksAndItems()
        {
            Assert.Equal(new[] { 1, 2, 3, 4, 101, 102, 103, 104, 201, 202, 203, 204 }, Catalog.DrinkIds.ToArray());
            Assert.Equal(new[] { 1, 2, 101, 102, 201, 202, 301, 302, 303, 304 }, Catalog.ProduceItemIds.ToArray());

            var cafeMocha = Catalog.GetDrink(104);
            Assert.Equal(Plan.Sense, cafeMocha.Plan);
            var persistent = Assert.Single(cafeMocha.Effects);
            Assert.Equal(EffectOp.AddPersistent, persistent.Op);
            Assert.Equal(PersistentTrigger.TurnEnd, persistent.Trigger);
            Assert.Equal(StatusKind.Focus, Assert.Single(persistent.Children).Status);

            var bottle = Catalog.GetProduceItem(2);
            Assert.Equal(Plan.Free, bottle.Plan);
            Assert.Equal(PersistentTrigger.TurnStart, bottle.Trigger);
            Assert.Equal(2, bottle.LimitPerLesson);
            Assert.True(bottle.InExamPool);
            var condition = Assert.Single(bottle.Conditions);
            Assert.Equal(ConditionSubject.HpPercent, condition.Subject);
            Assert.Equal(Comparator.LessOrEqual, condition.Comparator);
            Assert.Equal(50, condition.Value);

            Assert.Empty(Catalog.GetProduceItem(1).Conditions);
            Assert.Equal(new[] { 301, 302, 303, 304 }, new[] { 1, 2, 3, 4 }.Select(x => Catalog.GetIdol(x).UniqueItemId).ToArray());
            Assert.All(new[] { 1, 2, 3, 4 }, x => Assert.Equal(5000, Catalog.GetScenario(x).ClearDrinkRatePerTenThousand));
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(10001)]
        public void Create_ClearDrinkRateOutOfRange_Throws(int rate)
        {
            var rows = TestProduceMaster.LoadRows();
            rows.Scenarios = rows.Scenarios
                .Select(s => s.ScenarioId == 1 ? new ScenarioRow(s.ScenarioId, s.Name, s.Difficulty, s.WeekCount, s.ParamCap, s.RetryCount, s.RestStartWeek, rate, s.LessonClearPt, s.FinishingClearPt) : s)
                .ToArray();

            AssertThrowsContaining(rows, "Scenario 1", "ClearDrinkRatePerTenThousand");
        }

        [Fact]
        public void Create_UnknownUniqueItem_Throws()
        {
            var rows = TestProduceMaster.LoadRows();
            rows.ProduceItems = rows.ProduceItems.Where(x => x.ProduceItemId != 301).ToList();

            AssertThrowsContaining(rows, "Idol 1", "UniqueItemId");
        }

        [Theory]
        [InlineData(EffectOp.ScheduleEffect, "未対応の効果")]
        [InlineData(EffectOp.CreateCard, "未対応の効果")]
        public void Create_DrinkWithUnsupportedOp_Throws(EffectOp op, string word)
        {
            var rows = TestProduceMaster.LoadRows();
            AddEffect(rows, 900001, op, PersistentTrigger.Nothing, 0);
            rows.Drinks = rows.Drinks.Concat(new[] { new DrinkRow(900, Plan.Free, 900001) }).ToList();

            AssertThrowsContaining(rows, "Drink 900", word);
        }

        [Fact]
        public void Create_DrinkWithMissingEffectGroup_Throws()
        {
            var rows = TestProduceMaster.LoadRows();
            rows.Drinks = rows.Drinks.Concat(new[] { new DrinkRow(900, Plan.Free, 900001) }).ToList();

            AssertThrowsContaining(rows, "Drink 900", "効果グループ 900001 がない");
        }

        [Fact]
        public void Create_ItemWithPersistent_Throws()
        {
            var rows = TestProduceMaster.LoadRows();
            AddEffect(rows, 900001, EffectOp.AddPersistent, PersistentTrigger.TurnEnd, 500021);
            AddItem(rows, PersistentTrigger.TurnEnd, 0);

            AssertThrowsContaining(rows, "ProduceItem 900", "AddPersistent は置けない");
        }

        [Fact]
        public void Create_LessonStartItemDrawsCards_Throws()
        {
            var rows = TestProduceMaster.LoadRows();
            AddEffect(rows, 900001, EffectOp.DrawCards, PersistentTrigger.Nothing, 0);
            AddItem(rows, PersistentTrigger.LessonStart, 0);

            AssertThrowsContaining(rows, "ProduceItem 900", "ゾーンを操作");
        }

        [Theory]
        [InlineData(PersistentTrigger.Nothing)]
        [InlineData(PersistentTrigger.EveryNTurns)]
        public void Create_ItemWithInvalidTrigger_Throws(PersistentTrigger trigger)
        {
            var rows = TestProduceMaster.LoadRows();
            AddEffect(rows, 900001, EffectOp.AddShield, PersistentTrigger.Nothing, 0);
            AddItem(rows, trigger, 0);

            AssertThrowsContaining(rows, "ProduceItem 900", "トリガーが不正");
        }

        [Fact]
        public void Create_DrinkOrItemPlanNothing_Throws()
        {
            var rows = TestProduceMaster.LoadRows();
            rows.Drinks = rows.Drinks.Select(x => x.DrinkId == 1 ? new DrinkRow(1, Plan.Nothing, x.EffectGroupId) : x).ToList();
            rows.ProduceItems = rows.ProduceItems
                .Select(x => x.ProduceItemId == 1 ? new ProduceItemRow(1, Plan.Nothing, x.Trigger, x.ConditionGroupId, x.EffectGroupId, x.LimitPerLesson, x.InExamPool) : x)
                .ToList();

            AssertThrowsContaining(rows, "Drink 1: Plan が Nothing", "ProduceItem 1: Plan が Nothing");
        }

        [Fact]
        public void Create_ItemWithNegativeLimit_Throws()
        {
            var rows = TestProduceMaster.LoadRows();
            rows.ProduceItems = rows.ProduceItems
                .Select(x => x.ProduceItemId == 1 ? new ProduceItemRow(1, x.Plan, x.Trigger, x.ConditionGroupId, x.EffectGroupId, -1, x.InExamPool) : x)
                .ToList();

            AssertThrowsContaining(rows, "ProduceItem 1: LimitPerLesson が負");
        }

        [Fact]
        public void Create_ItemWithInvalidCondition_Throws()
        {
            var rows = TestProduceMaster.LoadRows();
            AddEffect(rows, 900001, EffectOp.AddShield, PersistentTrigger.Nothing, 0);
            AddItem(rows, PersistentTrigger.TurnEnd, 900001);
            rows.Conditions = rows.Conditions.Concat(new[] { new ConditionRow(900001, 1, ConditionSubject.Nothing, Comparator.GreaterOrEqual, 1) }).ToList();

            AssertThrowsContaining(rows, "ProduceItem 900: 条件");
        }

        [Fact]
        public void Create_ItemWithMissingConditionGroup_Throws()
        {
            var rows = TestProduceMaster.LoadRows();
            AddEffect(rows, 900001, EffectOp.AddShield, PersistentTrigger.Nothing, 0);
            AddItem(rows, PersistentTrigger.TurnEnd, 900001);

            AssertThrowsContaining(rows, "ProduceItem 900", "条件グループ 900001 がない");
        }

        [Fact]
        public void Create_UnsupportedActionSlot_Throws()
        {
            var rows = TestProduceMaster.LoadRows();
            AddUnsupportedSlot(rows);

            AssertThrowsContaining(rows, "未対応");
        }

        [Fact]
        public void Create_IdolExamOrderNotPermutation_Throws()
        {
            var rows = TestProduceMaster.LoadRows();
            rows.Idols = rows.Idols.Select(x => x.IdolId != 1 ? x : WithIdol(x, secondParam: ParamKind.Singing)).ToList();

            AssertThrowsContaining(rows, "Idol 1", "審査の順");
        }

        [Fact]
        public void Create_MissingOfferWeight_Throws()
        {
            var rows = TestProduceMaster.LoadRows();
            rows.OfferRarityWeights = rows.OfferRarityWeights.Where(x => x.Rarity != Rarity.SSR).ToList();

            AssertThrowsContaining(rows, "OfferRarityWeight");
        }

        [Fact]
        public void Create_ExamPatternFirstTurnsTooSmall_Throws()
        {
            var rows = TestProduceMaster.LoadRows();
            rows.ExamPatterns = rows.ExamPatterns.Select(x => x.ExamPatternId != 1 ? x : new ExamPatternRow(
                x.ExamPatternId, x.FirstPercent, x.SecondPercent, x.ThirdPercent, 1, x.MidSecondTurns, x.MidThirdTurns,
                x.FinalSenseFirstTurns, x.FinalSenseSecondTurns, x.FinalSenseThirdTurns,
                x.FinalLogicFirstTurns, x.FinalLogicSecondTurns, x.FinalLogicThirdTurns, x.FirstTurnSecondRatePerTenThousand)).ToList();

            AssertThrowsContaining(rows, "ExamPattern 1");
        }

        [Fact]
        public void Create_UnknownUniqueCard_Throws()
        {
            var rows = TestProduceMaster.LoadRows();
            rows.Idols = rows.Idols.Select(x => x.IdolId != 1 ? x : WithIdol(x, uniqueCardId: 99999)).ToList();

            AssertThrowsContaining(rows, "Idol 1", "UniqueCardId");
        }

        [Fact]
        public void Create_MultipleProblems_ReportsAll()
        {
            var rows = TestProduceMaster.LoadRows();
            ChangeScenario1LastWeek(rows);
            AddUnsupportedSlot(rows);

            AssertThrowsContaining(rows, "FinalExam", "未対応");
        }

        [Fact]
        public void Create_ConsultAndOuting_MatchesSpec()
        {
            var consult = Catalog.Consult;
            Assert.Equal(new[] { 50, 80, 150, 200 }, new[] { Rarity.N, Rarity.R, Rarity.SR, Rarity.SSR }.Select(consult.GetCardPt).ToArray());
            Assert.Equal(50, consult.GetDrinkPt(Plan.Free));
            Assert.Equal(80, consult.GetDrinkPt(Plan.Sense));
            Assert.Equal(new[] { 1, 2, 3 }, Catalog.GetOutingEventIds(OutingGroup.BeforeMidExam).ToArray());
            Assert.Equal(new[] { 4, 5, 6 }, Catalog.GetOutingEventIds(OutingGroup.AfterMidExam).ToArray());
            var option = Catalog.GetOutingEvent(3).Options[1];
            Assert.Equal(50, option.PtCost);
            Assert.Equal(20, option.HpRecoverPercent);
            Assert.Equal(OutingEffect.RemoveCard, option.Effect);
        }

        [Fact]
        public void Create_TwoConsultSettings_Throws()
        {
            var rows = TestProduceMaster.LoadRows();
            rows.ConsultSettings = rows.ConsultSettings.Concat(rows.ConsultSettings).ToList();

            AssertThrowsContaining(rows, "ConsultSetting: 1 行でなければならない");
        }

        [Fact]
        public void Create_ConsultSettingOutOfRange_Throws()
        {
            var rows = TestProduceMaster.LoadRows();
            rows.ConsultSettings = new[] { new ConsultSettingRow(1, 50, 80, 150, 200, 50, 80, 101, 100, 100, 25) };

            AssertThrowsContaining(rows, "ConsultSetting: 値が範囲外");
        }

        [Fact]
        public void Create_OutingOptionWithoutEvent_Throws()
        {
            var rows = TestProduceMaster.LoadRows();
            rows.OutingOptions = rows.OutingOptions.Concat(new[] { new OutingOptionRow(99, 1, 0, 0, OutingEffect.Nothing) }).ToList();

            AssertThrowsContaining(rows, "OutingOption 99/1: OutingEvent がない");
        }

        [Fact]
        public void Create_OutingEventWithoutOption_Throws()
        {
            var rows = TestProduceMaster.LoadRows();
            rows.OutingOptions = rows.OutingOptions.Where(x => x.OutingEventId != 1).ToList();

            AssertThrowsContaining(rows, "OutingEvent 1: Group か選択肢がない");
        }

        [Fact]
        public void Create_OutingEventWithoutFreeOption_Throws()
        {
            var rows = TestProduceMaster.LoadRows();
            rows.OutingOptions = rows.OutingOptions.Where(x => !(x.OutingEventId == 1 && x.Order == 1)).ToList();

            AssertThrowsContaining(rows, "OutingEvent 1: 必ず選べる選択肢が 1 つでない");
        }

        [Fact]
        public void Create_OutingGroupWithoutEvent_Throws()
        {
            var rows = TestProduceMaster.LoadRows();
            rows.OutingEvents = rows.OutingEvents.Where(x => x.Group != OutingGroup.AfterMidExam).ToList();

            AssertThrowsContaining(rows, "OutingEvent: AfterMidExam のイベントがない");
        }

        [Fact]
        public void Create_SupplySlotWithoutSetting_Throws()
        {
            var rows = TestProduceMaster.LoadRows();
            rows.SupplySettings = rows.SupplySettings.Where(x => x.ScenarioId != 2 || x.Week != 2).ToList();

            AssertThrowsContaining(rows, "Scenario 2 week 2: SupplySetting がない");
        }

        [Fact]
        public void Create_SupplySettingWithoutSlot_Throws()
        {
            var rows = TestProduceMaster.LoadRows();
            rows.SupplySettings = rows.SupplySettings.Concat(new[] { new SupplySettingRow(2, 1, 40, 60) }).ToList();

            AssertThrowsContaining(rows, "Scenario 2 week 1: Supply の枠がないのに SupplySetting がある");
        }

        [Fact]
        public void Create_SupplyRangeInvalid_Throws()
        {
            var rows = TestProduceMaster.LoadRows();
            rows.SupplySettings = rows.SupplySettings
                .Select(x => x.ScenarioId == 2 && x.Week == 2 ? new SupplySettingRow(2, 2, 60, 40) : x)
                .ToList();

            AssertThrowsContaining(rows, "SupplySetting 2/2: 範囲が不正");
        }

        [Fact]
        public void Create_NullArguments_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ProduceCatalog.Create(null, new Lesson.TestCardCatalog()));
            Assert.Throws<ArgumentNullException>(() => ProduceCatalog.Create(TestProduceMaster.LoadRows(), null));
        }

        private static void AssertOption(ClassOptionDefinition option, int hpCost, int paramGain, bool givesCard)
        {
            Assert.Equal(hpCost, option.HpCost);
            Assert.Equal(paramGain, option.ParamGain);
            Assert.Equal(givesCard, option.GivesCard);
        }

        private static void AssertThrowsContaining(ProduceMasterRows rows, params string[] words)
        {
            var exception = Assert.Throws<InvalidOperationException>(() => TestProduceMaster.Create(rows));
            foreach (var word in words)
            {
                Assert.Contains(word, exception.Message);
            }
        }

        private static void ChangeScenario1LastWeek(ProduceMasterRows rows)
        {
            rows.ScenarioWeeks = rows.ScenarioWeeks.Select(x => x.ScenarioId == 1 && x.Week == 3
                ? new ScenarioWeekRow(x.ScenarioId, x.Week, WeekKind.Action, x.TurnsSense, x.TurnsLogic, x.ClearTarget, x.PerfectTarget, x.ExamEarlyEndScore, x.RivalBaseScore)
                : x).ToList();
        }

        private static void AddUnsupportedSlot(ProduceMasterRows rows)
        {
            rows.WeekActionSlots = rows.WeekActionSlots.Concat(new[] { new WeekActionSlotRow(2, 2, 3, (ActionKind)99) }).ToList();
        }

        private static void AddEffect(ProduceMasterRows rows, int groupId, EffectOp op, PersistentTrigger trigger, int refEffectGroupId)
        {
            rows.Effects = rows.Effects
                .Concat(new[] { new EffectRow(groupId, 1, op, StatusKind.Nothing, trigger, 1, 0, 0, 0, 0, refEffectGroupId, 0) })
                .ToList();
        }

        // 効果のグループは 900001
        private static void AddItem(ProduceMasterRows rows, PersistentTrigger trigger, int conditionGroupId)
        {
            rows.ProduceItems = rows.ProduceItems
                .Concat(new[] { new ProduceItemRow(900, Plan.Free, trigger, conditionGroupId, 900001, 0, true) })
                .ToList();
        }

        private static IdolRow WithIdol(IdolRow x, ParamKind? secondParam = null, int? uniqueCardId = null)
        {
            return new IdolRow(
                x.IdolId, x.Name, x.Rarity, x.Plan, x.Recommend, x.MaxHp,
                x.InitialSinging, x.InitialRhythm, x.InitialExpression,
                x.BonusSingingPerThousand, x.BonusRhythmPerThousand, x.BonusExpressionPerThousand,
                x.ExamPatternId, x.FirstParam, secondParam ?? x.SecondParam, x.ThirdParam, uniqueCardId ?? x.UniqueCardId, x.UniqueItemId);
        }
    }
}
