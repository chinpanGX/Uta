using System;
using System.Collections.Generic;
using System.Linq;
using Uta.Shared.Domain.Lesson;
using Uta.Shared.Domain.Produce;
using Uta.Shared.Domain.Rng;
using Xunit;

namespace Uta.Shared.Domain.Tests.Produce
{
    /// <summary>プロデュースのエンジンのドリンク（produce.md 3.6）。</summary>
    public class ProduceEngineDrinkTests
    {
        private static readonly ProduceCatalog Catalog = TestProduceMaster.Create();

        private static ProduceState Start(ProduceEngine engine, TestRandomStreamSource streams, int scenario = 1, int idol = 1)
        {
            return engine.Start(new ProduceStartInput(scenario, idol, 1, new SupportCardInput[0]), streams);
        }

        private static void Accept(ProduceEngine engine, ProduceState state, TestRandomStreamSource streams, ProduceCommand command)
        {
            Assert.Equal(ProduceApplyResultKind.Accepted, engine.Apply(state, command, streams));
        }

        private static void AssertRejected(ProduceEngine engine, ProduceState state, TestRandomStreamSource streams, ProduceCommand command, ProduceApplyResultKind expected)
        {
            var before = ProduceStateComparer.Describe(state);
            Assert.Equal(expected, engine.Apply(state, command, streams));
            Assert.Equal(before, ProduceStateComparer.Describe(state));
        }

        // 保存用の写しを通して、状態の一部を差し替える
        private static ProduceState Edit(ProduceState state, Action<ProduceSnapshot> edit, ProduceCatalog catalog = null)
        {
            var snapshot = ProduceSnapshot.From(state, catalog ?? Catalog);
            edit(snapshot);
            return snapshot.ToState(catalog ?? Catalog);
        }

        // 初級の週 2（授業・支給・休む）
        private static ProduceState ToSupplyWeek(ProduceEngine engine, TestRandomStreamSource streams, int idol = 1)
        {
            var state = Start(engine, streams, 2, idol);
            Accept(engine, state, streams, ProduceCommand.ChooseLesson(0, ParamKind.Singing));
            while (state.Phase == ProducePhase.Lesson)
            {
                Accept(engine, state, streams, ProduceCommand.Skip());
            }

            Assert.Equal(2, state.Week);
            return state;
        }

        private static ProduceState StartLesson(ProduceEngine engine, TestRandomStreamSource streams, params int[] drinks)
        {
            var state = Edit(Start(engine, streams), x => x.Drinks = drinks);
            Accept(engine, state, streams, ProduceCommand.ChooseLesson(0, ParamKind.Singing));
            return state;
        }

        private static ProduceCatalog WithClearDrinkRate(int rate)
        {
            var rows = TestProduceMaster.LoadRows();
            rows.Scenarios = rows.Scenarios
                .Select(s => new ScenarioRow(s.ScenarioId, s.Name, s.Difficulty, s.WeekCount, s.ParamCap, s.RetryCount, s.RestStartWeek, rate, s.LessonClearPt, s.FinishingClearPt))
                .ToArray();
            return TestProduceMaster.Create(rows);
        }

        // 最初のレッスンを、クリア目標かパーフェクト目標の手前に届いた状態から終える
        private static ProduceState FinishFirstLesson(ProduceEngine engine, ProduceCatalog catalog, TestRandomStreamSource streams, int gained)
        {
            var state = Start(engine, streams);
            Accept(engine, state, streams, ProduceCommand.ChooseLesson(0, ParamKind.Singing));
            state = Edit(state, x => x.Lesson.ParamGained = gained, catalog);
            while (state.Phase == ProducePhase.Lesson)
            {
                Accept(engine, state, streams, ProduceCommand.Skip());
            }

            return state;
        }

        [Theory]
        [InlineData(1, new[] { 1, 2, 3, 4, 101, 102, 103, 104 })]
        [InlineData(2, new[] { 1, 2, 3, 4, 201, 202, 203, 204 })]
        public void Supply_GainsDrinkOfPlanOrFree(int idol, int[] candidates)
        {
            var engine = new ProduceEngine(Catalog);
            var seen = new SortedSet<int>();
            for (ulong seed = 1; seed <= 100; seed++)
            {
                var streams = new TestRandomStreamSource(seed);
                var state = ToSupplyWeek(engine, streams, idol);
                Accept(engine, state, streams, ProduceCommand.ChooseOther(1));

                seen.Add(Assert.Single(state.Drinks));
                Assert.Equal(0, state.PendingDrinkId);
                Assert.Equal(ProducePhase.CardOffer, state.Phase);
            }

            Assert.Equal(candidates, seen);
        }

        [Fact]
        public void Supply_DrawsDrinkBeforeOffer()
        {
            var engine = new ProduceEngine(Catalog);
            var streams = new TestRandomStreamSource(1);
            var state = ToSupplyWeek(engine, streams);
            var before = streams.Requests.Count;

            Accept(engine, state, streams, ProduceCommand.ChooseOther(1));

            Assert.Equal(
                new[]
                {
                    new RandomStreamKey(RandomStreamKind.Week, 2, 0),
                    new RandomStreamKey(RandomStreamKind.Week, 2, 0),
                    new RandomStreamKey(RandomStreamKind.Offer, 2, 0),
                },
                streams.Requests.Skip(before).ToArray());
        }

        [Fact]
        public void Supply_NoCandidate_GainsNothingAndDrawsNothing()
        {
            var rows = TestProduceMaster.LoadRows();
            rows.Drinks = rows.Drinks.Where(x => x.Plan == Plan.Logic).ToArray();
            var engine = new ProduceEngine(TestProduceMaster.Create(rows));
            var streams = new TestRandomStreamSource(1);
            var state = ToSupplyWeek(engine, streams);
            var before = streams.Requests.Count;

            Accept(engine, state, streams, ProduceCommand.ChooseOther(1));

            Assert.Empty(state.Drinks);
            Assert.Equal(
                new[] { new RandomStreamKey(RandomStreamKind.Week, 2, 0), new RandomStreamKey(RandomStreamKind.Offer, 2, 0) },
                streams.Requests.Skip(before).ToArray());
            Assert.Equal(ProducePhase.CardOffer, state.Phase);
        }

        [Fact]
        public void Class_DoesNotGainDrink()
        {
            var engine = new ProduceEngine(Catalog);
            var streams = new TestRandomStreamSource(1);
            var state = ToSupplyWeek(engine, streams);

            Accept(engine, state, streams, ProduceCommand.ChooseClass(0, 0));

            Assert.Empty(state.Drinks);
        }

        [Theory]
        [InlineData(0, 25, 0)]
        [InlineData(10000, 25, 1)]
        [InlineData(10000, 24, 0)]
        public void LessonClear_GainsDrinkByRate(int rate, int gained, int drinkCount)
        {
            var catalog = WithClearDrinkRate(rate);
            var engine = new ProduceEngine(catalog);
            var streams = new TestRandomStreamSource(1);

            var state = FinishFirstLesson(engine, catalog, streams, gained);

            Assert.Equal(drinkCount, state.Drinks.Count);
            Assert.Equal(gained >= 25 ? ProducePhase.CardOffer : ProducePhase.WeekSelect, state.Phase);

            // 率が 0 でも、クリアしたら率の判定を引く
            Assert.Equal(gained >= 25, streams.Requests.Contains(new RandomStreamKey(RandomStreamKind.Week, 1, 0)));
        }

        [Fact]
        public void Supply_FourthDrink_EntersOrganizeWithOffersKept()
        {
            var engine = new ProduceEngine(Catalog);
            var streams = new TestRandomStreamSource(1);
            var state = Edit(ToSupplyWeek(engine, streams), x => x.Drinks = new[] { 1, 2, 3 });

            Accept(engine, state, streams, ProduceCommand.ChooseOther(1));

            Assert.Equal(ProducePhase.DrinkOrganize, state.Phase);
            Assert.Equal(new[] { 1, 2, 3 }, state.Drinks);
            Assert.NotEqual(0, state.PendingDrinkId);
            Assert.Equal(3, state.OfferCards.Count);
            AssertRejected(engine, state, streams, ProduceCommand.OfferPick(0), ProduceApplyResultKind.UnexpectedPhase);
            AssertRejected(engine, state, streams, ProduceCommand.UseDrink(0), ProduceApplyResultKind.UnexpectedPhase);
            AssertRejected(engine, state, streams, ProduceCommand.ChooseOther(1), ProduceApplyResultKind.UnexpectedPhase);
            AssertRejected(engine, state, streams, ProduceCommand.DiscardDrink(-1), ProduceApplyResultKind.InvalidArgument);
            AssertRejected(engine, state, streams, ProduceCommand.DiscardDrink(4), ProduceApplyResultKind.InvalidArgument);
        }

        [Fact]
        public void FinishingClear_FourthDrink_OrganizeAfterRecovery()
        {
            var catalog = WithClearDrinkRate(10000);
            var engine = new ProduceEngine(catalog);
            var streams = new TestRandomStreamSource(1);
            var state = FinishFirstLesson(engine, catalog, streams, 0);
            Accept(engine, state, streams, ProduceCommand.ChooseLesson(0, ParamKind.Singing));
            Assert.Equal(LessonKind.Finishing, state.Lesson.Setup.Kind);

            // 最後のターン、クリア目標（75）に届いた状態から終える
            state = Edit(
                state,
                x =>
                {
                    x.Drinks = new[] { 1, 2, 3 };
                    x.Lesson.Turn = x.Lesson.MaxTurns;
                    x.Lesson.ParamGained = 75;
                    x.Lesson.Hp = 3;
                },
                catalog);
            var lesson = state.Lesson;
            Accept(engine, state, streams, ProduceCommand.Skip());

            Assert.Equal(ProducePhase.DrinkOrganize, state.Phase);
            Assert.Equal(new[] { 1, 2, 3 }, state.Drinks);
            Assert.NotEqual(0, state.PendingDrinkId);
            Assert.NotEmpty(state.OfferCards);
            Assert.Null(state.Lesson);
            Assert.Equal(LessonEngine.GetResult(lesson).Hp + ProduceFormulas.RestAmount(state.MaxHp), state.Hp);
        }

        [Fact]
        public void UseDrink_ReachesPerfect_FinishesLesson()
        {
            var catalog = WithClearDrinkRate(10000);
            var engine = new ProduceEngine(catalog);
            var streams = new TestRandomStreamSource(1);
            var state = Start(engine, streams);
            Accept(engine, state, streams, ProduceCommand.ChooseLesson(0, ParamKind.Singing));
            state = Edit(
                state,
                x =>
                {
                    x.Drinks = new[] { 1, 2, 3 };
                    x.Lesson.ParamGained = 49;
                    x.Lesson.Hp = 10;
                },
                catalog);

            Accept(engine, state, streams, ProduceCommand.UseDrink(0));

            // 使った枠が先に空くので、クリア報酬のドリンクは 3 つ目に入る
            Assert.Equal(new[] { 2, 3 }, state.Drinks.Take(2));
            Assert.Equal(3, state.Drinks.Count);
            Assert.Equal(0, state.PendingDrinkId);
            Assert.Equal(ProducePhase.CardOffer, state.Phase);

            // ターン 1 で終わったので、残り 4 ターン × 2 回復する
            Assert.Equal(18, state.Hp);
        }

        [Theory]
        [InlineData(0, new[] { 2, 3, 104 })]
        [InlineData(1, new[] { 1, 3, 104 })]
        [InlineData(2, new[] { 1, 2, 104 })]
        [InlineData(3, new[] { 1, 2, 3 })]
        public void Organize_Discard_KeepsThreeAndGoesToCardOffer(int slot, int[] expected)
        {
            var engine = new ProduceEngine(Catalog);
            var streams = new TestRandomStreamSource(1);
            var state = Edit(
                ToSupplyWeek(engine, streams),
                x =>
                {
                    x.Phase = ProducePhase.DrinkOrganize;
                    x.Drinks = new[] { 1, 2, 3 };
                    x.PendingDrinkId = 104;
                    x.OfferCards = new[] { 101, 102 };
                });

            Accept(engine, state, streams, ProduceCommand.DiscardDrink(slot));

            Assert.Equal(expected, state.Drinks);
            Assert.Equal(0, state.PendingDrinkId);
            Assert.Equal(ProducePhase.CardOffer, state.Phase);
            Assert.Equal(new[] { 101, 102 }, state.OfferCards);
            Assert.Equal(2, state.Week);
        }

        [Fact]
        public void Organize_NoOffers_GoesToNextWeek()
        {
            var engine = new ProduceEngine(Catalog);
            var streams = new TestRandomStreamSource(1);
            var state = Edit(
                ToSupplyWeek(engine, streams),
                x =>
                {
                    x.Phase = ProducePhase.DrinkOrganize;
                    x.Drinks = new[] { 1, 2, 3 };
                    x.PendingDrinkId = 104;
                });

            Accept(engine, state, streams, ProduceCommand.DiscardDrink(3));

            Assert.Equal(3, state.Week);
            Assert.Equal(ProducePhase.WeekSelect, state.Phase);
        }

        [Fact]
        public void Discard_InWeekSelect_RemovesSlotAndKeepsPhase()
        {
            var engine = new ProduceEngine(Catalog);
            var streams = new TestRandomStreamSource(1);
            var state = Edit(Start(engine, streams), x => x.Drinks = new[] { 1, 2, 3 });

            Accept(engine, state, streams, ProduceCommand.DiscardDrink(1));

            Assert.Equal(new[] { 1, 3 }, state.Drinks);
            Assert.Equal(ProducePhase.WeekSelect, state.Phase);
            Assert.Equal(1, state.Week);
            Assert.Empty(streams.Requests);
            Assert.Equal(OperationKind.DiscardDrink, Assert.Single(state.Operations).Command.Kind);
            AssertRejected(engine, state, streams, ProduceCommand.DiscardDrink(2), ProduceApplyResultKind.InvalidArgument);
            AssertRejected(engine, state, streams, ProduceCommand.DiscardDrink(-1), ProduceApplyResultKind.InvalidArgument);
        }

        [Fact]
        public void Discard_InLesson_DoesNotTouchLesson()
        {
            var engine = new ProduceEngine(Catalog);
            var streams = new TestRandomStreamSource(1);
            var state = StartLesson(engine, streams, 1, 2);
            var lesson = LessonStateComparer.Describe(state.Lesson);

            Accept(engine, state, streams, ProduceCommand.DiscardDrink(0));

            Assert.Equal(new[] { 2 }, state.Drinks);
            Assert.Equal(lesson, LessonStateComparer.Describe(state.Lesson));
        }

        [Fact]
        public void Discard_Finished_UnexpectedPhase()
        {
            var engine = new ProduceEngine(Catalog);
            var streams = new TestRandomStreamSource(1);
            var state = Edit(Start(engine, streams), x => x.Drinks = new[] { 1 });
            ProduceBot.Run(engine, Catalog, state, streams, playCards: false);

            AssertRejected(engine, state, streams, ProduceCommand.DiscardDrink(0), ProduceApplyResultKind.UnexpectedPhase);
        }

        [Fact]
        public void UseDrink_AppliesEffectAndRemovesSlot()
        {
            var engine = new ProduceEngine(Catalog);
            var streams = new TestRandomStreamSource(1);

            // ほうじ茶（元気+7）
            var state = StartLesson(engine, streams, 1, 2, 3);
            var turn = state.Lesson.Turn;
            var usesLeft = state.Lesson.UsesLeft;

            Accept(engine, state, streams, ProduceCommand.UseDrink(1));

            Assert.Equal(7, state.Lesson.Shield);
            Assert.Equal(new[] { 1, 3 }, state.Drinks);
            Assert.Equal(turn, state.Lesson.Turn);
            Assert.Equal(usesLeft, state.Lesson.UsesLeft);
            Assert.Equal(OperationKind.UseDrink, state.Operations.Last().Command.Kind);
            AssertRejected(engine, state, streams, ProduceCommand.UseDrink(2), ProduceApplyResultKind.InvalidArgument);
            AssertRejected(engine, state, streams, ProduceCommand.UseDrink(-1), ProduceApplyResultKind.InvalidArgument);
        }

        [Fact]
        public void UseDrink_OutsideLesson_UnexpectedPhase()
        {
            var engine = new ProduceEngine(Catalog);
            var streams = new TestRandomStreamSource(1);
            var state = Edit(Start(engine, streams), x => x.Drinks = new[] { 1 });

            AssertRejected(engine, state, streams, ProduceCommand.UseDrink(0), ProduceApplyResultKind.UnexpectedPhase);
        }

        [Fact]
        public void ExamRetry_RestoresDrinksUsedAndDiscarded()
        {
            var engine = new ProduceEngine(Catalog);
            var streams = new TestRandomStreamSource(1);
            var state = Edit(Start(engine, streams), x => x.Drinks = new[] { 1, 2, 3 });
            ProduceBot.RunUntil(engine, Catalog, state, streams, s => s.Phase == ProducePhase.Exam, playCards: false);
            Assert.Equal(new[] { 1, 2, 3 }, state.ExamBackup.Drinks);

            Accept(engine, state, streams, ProduceCommand.UseDrink(0));
            ProduceBot.RunUntil(engine, Catalog, state, streams, s => s.Phase == ProducePhase.ExamResult, playCards: false);
            Accept(engine, state, streams, ProduceCommand.DiscardDrink(0));
            Assert.Equal(new[] { 3 }, state.Drinks);

            Accept(engine, state, streams, ProduceCommand.ExamRetry());

            Assert.Equal(new[] { 1, 2, 3 }, state.Drinks);
        }
    }
}
