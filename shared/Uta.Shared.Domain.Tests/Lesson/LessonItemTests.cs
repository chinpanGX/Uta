using System.Collections.Generic;
using System.Linq;
using Uta.Shared.Domain.Lesson;
using Xunit;
using static Uta.Shared.Domain.Tests.Lesson.TestCards;

namespace Uta.Shared.Domain.Tests.Lesson
{
    /// <summary>育成アイテムの発動（produce.md 3.7）。</summary>
    public sealed class LessonItemTests
    {
        private static readonly ConditionDef[] NoConditions = new ConditionDef[0];

        private static readonly LessonEngine Engine = new LessonEngine(new TestCardCatalog());

        private static LessonItem Item(int id, PersistentTrigger trigger, EffectDef effect, int remaining = PersistentEffect.Unlimited, params ConditionDef[] conditions)
        {
            return new LessonItem(id, trigger, conditions, new[] { effect }, remaining);
        }

        private static LessonState NewLesson(int cardId, LessonSetup setup, params LessonItem[] items)
        {
            return new LessonState(setup, TestStates.Deck(Enumerable.Repeat(cardId, 9)), 30, 30, items);
        }

        [Fact]
        public void Start_LessonStartItem_FiresOnce()
        {
            var state = NewLesson(Phase1Cards.F01, TestStates.NormalLesson, Item(1, PersistentTrigger.LessonStart, Shield(5)));

            Engine.Start(state, TestStates.NewRandom());

            Assert.Equal(5, state.Shield);
            Assert.Equal(PersistentEffect.Unlimited, state.Items[0].RemainingCount);
        }

        [Fact]
        public void Start_LessonStartItemReachesPerfect_StaysFinished()
        {
            var state = NewLesson(Phase1Cards.F01, TestStates.NormalLesson, Item(1, PersistentTrigger.LessonStart, Param(80)));

            Engine.Start(state, TestStates.NewRandom());

            Assert.True(state.IsFinished);
            Assert.Equal(80, state.ParamGained);
            Assert.Equal(0, state.Turn);
        }

        [Fact]
        public void TurnEnd_LimitedItem_StopsAtZero()
        {
            var state = NewLesson(Phase1Cards.F01, TestStates.NormalLesson, Item(1, PersistentTrigger.TurnEnd, Shield(3), 2));
            var random = TestStates.NewRandom();
            Engine.Start(state, random);

            var shields = new List<int>();
            var remaining = new List<int>();
            for (var i = 0; i < 3; i++)
            {
                Engine.Apply(state, LessonCommand.Skip(), random);
                shields.Add(state.Shield);
                remaining.Add(state.Items[0].RemainingCount);
            }

            Assert.Equal(new[] { 3, 6, 6 }, shields);
            Assert.Equal(new[] { 1, 0, 0 }, remaining);
        }

        [Fact]
        public void TurnEnd_ConditionNotMet_DoesNotFireNorConsumeCount()
        {
            var item = Item(1, PersistentTrigger.TurnEnd, Shield(3), 1, AtLeast(ConditionSubject.Focus, 5));
            var state = NewLesson(Phase1Cards.F01, TestStates.NormalLesson, item);
            var random = TestStates.NewRandom();
            Engine.Start(state, random);

            Engine.Apply(state, LessonCommand.Skip(), random);

            Assert.Equal(0, state.Shield);
            Assert.Equal(1, state.Items[0].RemainingCount);
        }

        [Fact]
        public void SameTrigger_ItemsFireInOrderBeforePersistents()
        {
            // SetShield は上書きなので、最後の値で順番が分かる: アイテム1（4）→ アイテム2（7）→ 持続効果（半分の 3）
            var persistent = new PersistentEffect(PersistentTrigger.TurnEnd, new[] { ScaleShield(50) }, PersistentEffect.Unlimited, PersistentEffect.Unlimited, 0, false);
            var s = TestStates.PlayerState(new[] { Phase1Cards.F01 }, new[] { 1 }, new int[0], 30, persistents: new[] { persistent });
            var state = WithItems(s, Item(1, PersistentTrigger.TurnEnd, SetShield(4)), Item(2, PersistentTrigger.TurnEnd, SetShield(7)));

            Engine.Apply(state, LessonCommand.Skip(), TestStates.NewRandom());

            Assert.Equal(3, state.Shield);
        }

        [Fact]
        public void LaterItem_ConditionSeesEarlierItemEffect()
        {
            var s = TestStates.PlayerState(new[] { Phase1Cards.F01 }, new[] { 1 }, new int[0], 30);
            var state = WithItems(
                s,
                Item(1, PersistentTrigger.TurnEnd, Status(StatusKind.Focus, 5)),
                Item(2, PersistentTrigger.TurnEnd, Shield(3), 1, AtLeast(ConditionSubject.Focus, 5)));

            Engine.Apply(state, LessonCommand.Skip(), TestStates.NewRandom());

            Assert.Equal(3, state.Shield);
        }

        [Theory]
        [InlineData(PersistentTrigger.OnActiveCardUse, 3)]
        [InlineData(PersistentTrigger.AfterActiveCardUse, 3)]
        [InlineData(PersistentTrigger.OnCardUse, 3)]
        [InlineData(PersistentTrigger.OnMentalCardUse, 0)]
        [InlineData(PersistentTrigger.AfterMentalCardUse, 0)]
        public void ActiveCardUse_FiresMatchingTriggerOnly(PersistentTrigger trigger, int impression)
        {
            // 使用数を 2 にして、ターンを終わらせない
            var s = TestStates.PlayerState(new[] { Phase1Cards.F01 }, new[] { 1 }, new int[0], 30, usesLeft: 2);
            var state = WithItems(s, Item(1, trigger, Impression(3)));

            Engine.Apply(state, LessonCommand.UseCard(1), TestStates.NewRandom());

            Assert.Equal(impression, state.Statuses.Get(StatusKind.Impression));
        }

        [Fact]
        public void PerfectByItem_LaterItemsDoNotFire()
        {
            var s = TestStates.PlayerState(new[] { Phase1Cards.F01 }, new[] { 1 }, new int[0], 30, paramGained: 79);
            var state = WithItems(s, Item(1, PersistentTrigger.TurnEnd, Param(1)), Item(2, PersistentTrigger.TurnEnd, Shield(3), 1));

            Engine.Apply(state, LessonCommand.Skip(), TestStates.NewRandom());

            Assert.True(state.IsFinished);
            Assert.Equal(0, state.Shield);
            Assert.Equal(1, state.Items[1].RemainingCount);
        }

        [Fact]
        public void UseDrink_AppliesEffectsWithoutConsumingUsesOrTurn()
        {
            var s = TestStates.PlayerState(new[] { Phase1Cards.F01 }, new[] { 1 }, new int[0], 30);
            var state = WithItems(s, Item(1, PersistentTrigger.OnCardUse, Shield(3)), Item(2, PersistentTrigger.AfterCardUse, Shield(3)));

            var result = Engine.UseDrink(state, new[] { Param(10) }, TestStates.NewRandom());

            Assert.Equal(LessonApplyResultKind.Accepted, result);
            Assert.Equal(10, state.ParamGained);
            Assert.Equal(0, state.Shield);
            Assert.Equal(1, state.UsesLeft);
            Assert.Equal(1, state.Turn);
            Assert.Equal(LessonPhase.Player, state.Phase);
            Assert.Equal(new[] { 1 }, state.Zones.Hand);
        }

        [Fact]
        public void UseDrink_EffectConditionsAreJudgedBeforeEffects()
        {
            var state = TestStates.PlayerState(new[] { Phase1Cards.F01 }, new[] { 1 }, new int[0], 30);

            Engine.UseDrink(state, new[] { Status(StatusKind.Focus, 3), If(Shield(3), AtLeast(ConditionSubject.Focus, 3)) }, TestStates.NewRandom());

            Assert.Equal(3, state.Statuses.Get(StatusKind.Focus));
            Assert.Equal(0, state.Shield);
        }

        [Fact]
        public void UseDrink_Persistent_LastsUntilLessonEnd()
        {
            var state = NewLesson(Phase1Cards.F01, TestStates.NormalLesson);
            var random = TestStates.NewRandom();
            Engine.Start(state, random);
            var drink = new[] { new EffectDef(EffectOp.AddPersistent, trigger: PersistentTrigger.TurnEnd, children: new[] { Status(StatusKind.Focus, 1) }) };

            Engine.UseDrink(state, drink, random);
            Engine.Apply(state, LessonCommand.Skip(), random);
            Engine.Apply(state, LessonCommand.Skip(), random);

            Assert.Equal(2, state.Statuses.Get(StatusKind.Focus));
        }

        [Fact]
        public void UseDrink_ReachesPerfect_FinishesLesson()
        {
            var state = TestStates.PlayerState(new[] { Phase1Cards.F01 }, new[] { 1 }, new int[0], 30, paramGained: 75);

            Engine.UseDrink(state, new[] { Param(10), Shield(3) }, TestStates.NewRandom());

            Assert.True(state.IsFinished);
            Assert.Equal(80, state.ParamGained);
            Assert.Equal(0, state.Shield);
        }

        [Fact]
        public void UseDrink_ExamEarlyEndScoreReached_StaysInPlayerPhase()
        {
            var exam = new LessonSetup(LessonKind.MidExam, ParamKind.Nothing, 2, 0, 0, new ExamSetup(new[] { new ExamTurn(ParamKind.Singing, 100), new ExamTurn(ParamKind.Singing, 100) }, 10));
            var state = TestStates.PlayerState(new[] { Phase1Cards.F01 }, new[] { 1 }, new int[0], 30, setup: exam);

            Engine.UseDrink(state, new[] { Param(10) }, TestStates.NewRandom());

            Assert.Equal(10, state.ParamGained);
            Assert.Equal(LessonPhase.Player, state.Phase);
        }

        [Fact]
        public void UseDrink_NotStarted_Rejected()
        {
            var state = NewLesson(Phase1Cards.F01, TestStates.NormalLesson);

            Assert.Equal(LessonApplyResultKind.NotPlayerPhase, Engine.UseDrink(state, new[] { Param(10) }, TestStates.NewRandom()));
            Assert.Equal(0, state.ParamGained);
        }

        [Fact]
        public void Describe_ItemsOnlyWhenPresent()
        {
            var s = TestStates.PlayerState(new[] { Phase1Cards.F01 }, new[] { 1 }, new int[0], 30);

            Assert.DoesNotContain(LessonStateComparer.Describe(s), l => l.StartsWith("item.", System.StringComparison.Ordinal));
            Assert.Contains("item.0=7,2", LessonStateComparer.Describe(WithItems(s, new LessonItem(7, PersistentTrigger.TurnEnd, NoConditions, new[] { Shield(1) }, 2))));
        }

        private static LessonState WithItems(LessonState s, params LessonItem[] items)
        {
            return new LessonState(
                s.Setup, s.Deck, s.Zones, s.Statuses, s.ParamBonuses, s.Scheduled, s.Persistents, s.LessonEnhanced,
                s.Turn, s.Phase, s.Hp, s.MaxHp, s.Shield, s.UsesLeft, s.ParamGained, s.NextGrantOrder, items);
        }
    }
}
