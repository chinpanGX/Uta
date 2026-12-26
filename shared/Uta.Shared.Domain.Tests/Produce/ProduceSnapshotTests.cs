using System;
using System.Collections.Generic;
using System.Linq;
using Uta.Shared.Domain.Lesson;
using Uta.Shared.Domain.Produce;
using Uta.Shared.Domain.Tests.Lesson;
using Xunit;

namespace Uta.Shared.Domain.Tests.Produce
{
    public class ProduceSnapshotTests
    {
        private static readonly ProduceCatalog Catalog = TestProduceMaster.Create();

        private static ProduceStartInput Input(int scenario, int idol)
        {
            var supports = scenario == 2 && idol == 1
                ? new[] { new SupportCardInput(1, 5, 0) }
                : new SupportCardInput[0];
            return new ProduceStartInput(scenario, idol, 1, supports);
        }

        private static ProduceState RoundTrip(ProduceState state)
        {
            return ProduceSnapshot.From(state, Catalog).ToState(Catalog);
        }

        private static void AssertSameState(ProduceState expected, ProduceState actual)
        {
            Assert.Empty(ProduceStateComparer.Diff(expected, actual));
        }

        public static IEnumerable<object[]> Cases()
        {
            foreach (var seed in new[] { 1, 2, 3 })
            {
                foreach (var idol in new[] { 1, 2 })
                {
                    yield return new object[] { 1, idol, seed };
                }

                foreach (var idol in new[] { 1, 2, 3, 4 })
                {
                    yield return new object[] { 2, idol, seed };
                }
            }
        }

        public static IEnumerable<object[]> RetryCases()
        {
            foreach (var c in Cases())
            {
                yield return new[] { c[0], c[1], c[2], false };
                yield return new[] { c[0], c[1], c[2], true };
            }
        }

        [Fact]
        public void RoundTrip_ConsultPhases_SameState()
        {
            var catalog = ProduceEngineConsultTests.Catalog;
            var engine = new ProduceEngine(catalog);
            var streams = new TestRandomStreamSource(1);
            var consult = ProduceEngineConsultTests.StartAt(engine, streams, 4, 1000);
            ProduceEngineConsultTests.EnterConsult(engine, consult, streams);
            ProduceEngineConsultTests.Accept(engine, consult, streams, ProduceCommand.ConsultExchange(0));

            var select = ProduceEngineConsultTests.Edit(ProduceEngineConsultTests.StartAt(engine, streams, 4, 1000), x => x.OutingEventId = 3);
            var slot = ProduceEngineConsultTests.Slot(engine, select, WeekChoiceKind.Outing);
            ProduceEngineConsultTests.Accept(engine, select, streams, ProduceCommand.ChooseOuting(slot, 1));
            Assert.Equal(ProducePhase.CardSelect, select.Phase);

            foreach (var state in new[] { consult, select })
            {
                AssertSameState(state, ProduceSnapshot.From(state, catalog).ToState(catalog));
            }
        }

        [Fact]
        public void From_ToState_AfterStart_SameState()
        {
            var engine = new ProduceEngine(Catalog);
            var streams = new TestRandomStreamSource(1);
            var state = engine.Start(Input(1, 1), streams);

            AssertSameState(state, RoundTrip(state));
        }

        [Theory]
        [MemberData(nameof(RetryCases))]
        public void RoundTrip_EveryOperation_SameState(int scenario, int idol, int seed, bool retryExam)
        {
            var engine = new ProduceEngine(Catalog);
            var streams = new TestRandomStreamSource((ulong)seed);
            var state = engine.Start(Input(scenario, idol), streams);
            AssertSameState(state, RoundTrip(state));

            var count = 0;
            while (state.Phase != ProducePhase.Finished)
            {
                var command = ProduceBot.Next(engine, Catalog, state, true, retryExam);
                Assert.Equal(ProduceApplyResultKind.Accepted, engine.Apply(state, command, streams));
                AssertSameState(state, RoundTrip(state));
                count++;
                Assert.True(count < 3000);
            }
        }

        [Theory]
        [InlineData(2, 1)]
        [InlineData(2, 2)]
        [InlineData(3, 3)]
        [InlineData(4, 4)]
        public void RoundTrip_UseDrinks_SameState(int scenario, int idol)
        {
            var engine = new ProduceEngine(Catalog);
            var streams = new TestRandomStreamSource(1);
            var state = engine.Start(new ProduceStartInput(scenario, idol, 1, new SupportCardInput[0]), streams);

            while (state.Phase != ProducePhase.Finished)
            {
                var command = ProduceBot.Next(engine, Catalog, state, useDrinks: true);
                Assert.Equal(ProduceApplyResultKind.Accepted, engine.Apply(state, command, streams));
                AssertSameState(state, RoundTrip(state));
            }

            Assert.Contains(state.Operations, x => x.Command.Kind == OperationKind.UseDrink);
        }

        [Theory]
        [MemberData(nameof(Cases))]
        public void Resume_EveryOperation_SameFinalState(int scenario, int idol, int seed)
        {
            var engine = new ProduceEngine(Catalog);

            var streamsA = new TestRandomStreamSource((ulong)seed);
            var a = engine.Start(Input(scenario, idol), streamsA);
            ProduceBot.Run(engine, Catalog, a, streamsA, playCards: true, retryExam: false);

            var streamsB = new TestRandomStreamSource((ulong)seed);
            var b = engine.Start(Input(scenario, idol), streamsB);
            while (b.Phase != ProducePhase.Finished)
            {
                var command = ProduceBot.Next(engine, Catalog, b, true, false);
                Assert.Equal(ProduceApplyResultKind.Accepted, engine.Apply(b, command, streamsB));
                b = RoundTrip(b);
            }

            AssertSameState(a, b);
            Assert.Equal(a.Operations.Count, b.Operations.Count);
        }

        [Fact]
        public void RoundTrip_FinishedState_KeepsResult()
        {
            var engine = new ProduceEngine(Catalog);
            var streams = new TestRandomStreamSource(1);
            var state = engine.Start(Input(1, 1), streams);
            ProduceBot.Run(engine, Catalog, state, streams, playCards: true, retryExam: false);

            Assert.NotNull(state.Result);
            var restored = RoundTrip(state);
            Assert.NotNull(restored.Result);
            AssertSameState(state, restored);
        }

        [Fact]
        public void RoundTrip_ExamResultPhase_KeepsBackupAndReports()
        {
            var engine = new ProduceEngine(Catalog);
            var streams = new TestRandomStreamSource(1);
            var state = engine.Start(Input(2, 1), streams);
            ProduceBot.RunUntil(engine, Catalog, state, streams, s => s.Phase == ProducePhase.ExamResult, retryExam: true);

            Assert.Equal(ProducePhase.ExamResult, state.Phase);
            Assert.NotNull(state.ExamBackup);
            Assert.NotNull(state.LastExam);
            var restored = RoundTrip(state);
            Assert.NotNull(restored.ExamBackup);
            Assert.NotNull(restored.LastExam);
            AssertSameState(state, restored);
        }

        [Fact]
        public void RoundTrip_LessonInProgress_KeepsZonesAndOrder()
        {
            var engine = new ProduceEngine(Catalog);
            var streams = new TestRandomStreamSource(1);
            var state = engine.Start(Input(1, 1), streams);
            ProduceBot.RunUntil(engine, Catalog, state, streams, s => s.Phase == ProducePhase.Lesson && s.Lesson.Turn >= 2);

            Assert.Equal(ProducePhase.Lesson, state.Phase);
            var restored = RoundTrip(state);
            AssertSameState(state, restored);
            Assert.Equal(state.Lesson.Zones.DrawPile.ToArray(), restored.Lesson.Zones.DrawPile.ToArray());
            Assert.Equal(state.Lesson.Zones.Hand.ToArray(), restored.Lesson.Zones.Hand.ToArray());
        }

        private static (ProduceCatalog Catalog, int CardId) FindPersistentCard(bool enhancedFace)
        {
            var catalog = TestProduceMaster.Create();
            foreach (var id in catalog.Cards.CardIds)
            {
                var def = catalog.Cards.Get(id);
                var face = enhancedFace ? def.Enhanced : def.Base;
                if (face != null && face.Effects.Any(e => e.Op == EffectOp.AddPersistent))
                {
                    return (catalog, id);
                }
            }

            throw new InvalidOperationException("持続効果のカードがありません。");
        }

        private static LessonState PersistentState(ProduceCatalog catalog, int cardId, bool enhanced)
        {
            var state = TestStates.PlayerState(new[] { cardId }, new[] { 1 }, new int[0], 30, usesLeft: 1, enhanced: enhanced ? new[] { 1 } : null);
            new LessonEngine(catalog.Cards).Apply(state, LessonCommand.UseCard(1), TestStates.NewRandom());
            Assert.Single(state.Persistents);
            return state;
        }

        [Fact]
        public void LessonSnapshot_Persistent_RoundTripsOrigin()
        {
            var (catalog, cardId) = FindPersistentCard(false);
            var state = PersistentState(catalog, cardId, false);

            var snapshot = LessonSnapshot.From(state, catalog);
            var restored = snapshot.ToState(catalog);

            Assert.Empty(LessonStateComparer.Diff(state, restored));
            Assert.Equal(cardId, snapshot.Persistents[0].OriginId);
            Assert.False(snapshot.Persistents[0].Enhanced);
        }

        [Fact]
        public void LessonSnapshot_PersistentOfEnhancedFace_RoundTripsOrigin()
        {
            var (catalog, cardId) = FindPersistentCard(true);
            var state = PersistentState(catalog, cardId, true);

            var snapshot = LessonSnapshot.From(state, catalog);
            var restored = snapshot.ToState(catalog);

            Assert.Empty(LessonStateComparer.Diff(state, restored));
            Assert.True(snapshot.Persistents[0].Enhanced);
        }

        [Fact]
        public void LessonSnapshot_Scheduled_Throws()
        {
            var catalog = TestProduceMaster.Create();
            var s = TestStates.PlayerState(new[] { catalog.Cards.CardIds[0] }, new[] { 1 }, new int[0], 30);
            var withScheduled = new LessonState(
                s.Setup,
                s.Deck,
                s.Zones,
                s.Statuses,
                s.ParamBonuses,
                new[] { new ScheduledEffect(1, new[] { new EffectDef(EffectOp.GainParam, value: 1) }, 0) },
                s.Persistents,
                s.LessonEnhanced,
                s.Turn,
                s.Phase,
                s.Hp,
                s.MaxHp,
                s.Shield,
                s.UsesLeft,
                s.ParamGained,
                s.NextGrantOrder);

            Assert.Throws<NotSupportedException>(() => LessonSnapshot.From(withScheduled, catalog));
        }

        private static (ProduceCatalog Catalog, int CardId, LessonSnapshot Snapshot) PersistentSnapshotSource()
        {
            var (catalog, cardId) = FindPersistentCard(false);
            var state = PersistentState(catalog, cardId, false);
            return (catalog, cardId, LessonSnapshot.From(state, catalog));
        }

        private static ProduceSnapshot StartSnapshot()
        {
            var engine = new ProduceEngine(Catalog);
            var state = engine.Start(Input(1, 1), new TestRandomStreamSource(1));
            return ProduceSnapshot.From(state, Catalog);
        }

        [Fact]
        public void RoundTrip_ConsultAndOuting_SameState()
        {
            var snapshot = StartSnapshot();
            snapshot.ProducePt = 200;
            snapshot.OutingEventId = 3;
            snapshot.OutingOptionIndex = 1;
            snapshot.ConsultCards = new[] { 1, 2 };
            snapshot.ConsultDrinks = new[] { 1 };
            snapshot.ConsultDiscountIndex = 0;
            snapshot.ConsultSoldIndexes = new[] { 2 };
            snapshot.InConsult = true;
            snapshot.ConsultEnhanced = true;
            snapshot.ConsultRemoved = true;
            snapshot.ConsultEnhanceCount = 3;
            snapshot.ConsultRemoveCount = 4;

            var state = snapshot.ToState(Catalog);

            var lines = ProduceStateComparer.Describe(state);
            Assert.Contains("producePt=200", lines);
            Assert.Contains("outing=3,1", lines);
            Assert.Contains("consult=1,2;1;0;2;111;3,4", lines);
            AssertSameState(state, RoundTrip(state));
        }

        [Fact]
        public void ToState_ProduceParametersWrongLength_Throws()
        {
            var snapshot = StartSnapshot();
            snapshot.Parameters = new int[2];
            Assert.ThrowsAny<ArgumentException>(() => snapshot.ToState(Catalog));
        }

        [Fact]
        public void ToState_ProduceArrayNull_Throws()
        {
            var snapshot = StartSnapshot();
            snapshot.Deck = null;
            Assert.ThrowsAny<ArgumentException>(() => snapshot.ToState(Catalog));
        }

        [Fact]
        public void ToState_ProduceDeckElementNull_Throws()
        {
            var snapshot = StartSnapshot();
            snapshot.Deck[0] = null;
            Assert.ThrowsAny<ArgumentException>(() => snapshot.ToState(Catalog));
        }

        [Fact]
        public void ToState_ExamBackupDeckNull_Throws()
        {
            var snapshot = StartSnapshot();
            snapshot.ExamBackup = new ExamBackupSnapshot { Parameters = new int[3], Hp = 1, Deck = null, NextInstanceId = 1 };
            Assert.ThrowsAny<ArgumentException>(() => snapshot.ToState(Catalog));
        }

        [Fact]
        public void ToState_ExamBackupParametersNull_Throws()
        {
            var snapshot = StartSnapshot();
            snapshot.ExamBackup = new ExamBackupSnapshot { Parameters = null, Hp = 1, Deck = new CardInstanceSnapshot[0], NextInstanceId = 1 };
            Assert.ThrowsAny<ArgumentException>(() => snapshot.ToState(Catalog));
        }

        [Fact]
        public void ToState_StatusValuesWrongLength_Throws()
        {
            var (catalog, _, snapshot) = PersistentSnapshotSource();
            snapshot.StatusValues = new int[1];
            Assert.ThrowsAny<ArgumentException>(() => snapshot.ToState(catalog));
        }

        [Fact]
        public void ToState_LessonArrayNull_Throws()
        {
            var (catalog, _, snapshot) = PersistentSnapshotSource();
            snapshot.Hand = null;
            Assert.ThrowsAny<ArgumentException>(() => snapshot.ToState(catalog));
        }

        [Fact]
        public void ToState_ExamTurnLengthsDiffer_Throws()
        {
            var (catalog, _, snapshot) = PersistentSnapshotSource();
            snapshot.ExamTurnParams = new[] { ParamKind.Singing };
            Assert.ThrowsAny<ArgumentException>(() => snapshot.ToState(catalog));
        }

        [Fact]
        public void ToState_EffectIndexOutOfRange_Throws()
        {
            var (catalog, _, snapshot) = PersistentSnapshotSource();
            snapshot.Persistents[0].EffectIndex = 999;
            Assert.ThrowsAny<ArgumentException>(() => snapshot.ToState(catalog));
        }

        [Fact]
        public void ToState_UnknownPersistentCardId_ThrowsArgumentException()
        {
            var (catalog, _, snapshot) = PersistentSnapshotSource();
            snapshot.Persistents[0].OriginId = int.MaxValue;
            Assert.Throws<ArgumentException>(() => snapshot.ToState(catalog));
        }

        [Fact]
        public void ToState_EffectIndexNegative_Throws()
        {
            var (catalog, _, snapshot) = PersistentSnapshotSource();
            snapshot.Persistents[0].EffectIndex = -1;
            Assert.ThrowsAny<ArgumentException>(() => snapshot.ToState(catalog));
        }

        [Fact]
        public void ToState_EffectIndexNotPersistent_Throws()
        {
            var (catalog, cardId, snapshot) = PersistentSnapshotSource();
            var effects = catalog.Cards.Get(cardId).Base.Effects;
            var index = -1;
            for (var i = 0; i < effects.Count; i++)
            {
                if (effects[i].Op != EffectOp.AddPersistent)
                {
                    index = i;
                    break;
                }
            }

            if (index < 0)
            {
                // 全部が持続効果のカードでは、範囲外の添字だけを確かめる
                index = effects.Count;
            }

            snapshot.Persistents[0].EffectIndex = index;
            Assert.ThrowsAny<ArgumentException>(() => snapshot.ToState(catalog));
        }

        [Fact]
        public void ToState_EnhancedWithoutEnhancedFace_Throws()
        {
            var (catalog, _, snapshot) = PersistentSnapshotSource();
            var noEnhanced = catalog.Cards.CardIds.First(id => catalog.Cards.Get(id).Enhanced == null);
            snapshot.Persistents[0].OriginId = noEnhanced;
            snapshot.Persistents[0].Enhanced = true;
            Assert.ThrowsAny<ArgumentException>(() => snapshot.ToState(catalog));
        }

        [Fact]
        public void LessonSnapshot_PersistentOfDrink_RoundTripsOrigin()
        {
            // カフェモカ（以降、ターン終了時、集中+1）
            var state = TestStates.PlayerState(new[] { 1 }, new[] { 1 }, new int[0], 30);
            new LessonEngine(Catalog.Cards).UseDrink(state, Catalog.GetDrink(104).Effects, TestStates.NewRandom());

            var snapshot = LessonSnapshot.From(state, Catalog);
            var restored = snapshot.ToState(Catalog);

            Assert.Empty(LessonStateComparer.Diff(state, restored));
            var persistent = Assert.Single(snapshot.Persistents);
            Assert.Equal(PersistentOriginKind.Drink, persistent.OriginKind);
            Assert.Equal(104, persistent.OriginId);
            Assert.False(persistent.Enhanced);
            Assert.Equal(0, persistent.EffectIndex);
            Assert.Same(Catalog.GetDrink(104).Effects[0].Children, Assert.Single(restored.Persistents).Effects);
        }

        private static LessonItem Item(int id, int remainingCount)
        {
            var item = Catalog.GetProduceItem(id);
            return new LessonItem(id, item.Trigger, item.Conditions, item.Effects, remainingCount);
        }

        [Fact]
        public void LessonSnapshot_Items_RoundTripRemainingCount()
        {
            var setup = new LessonSetup(LessonKind.Normal, ParamKind.Singing, 5, 25, 50);
            var state = new LessonState(
                setup,
                new[] { new CardInstance(1, 1, false) },
                30,
                30,
                new[] { Item(301, 0), Item(1, PersistentEffect.Unlimited) });

            var restored = LessonSnapshot.From(state, Catalog).ToState(Catalog);

            Assert.Empty(LessonStateComparer.Diff(state, restored));
            Assert.Equal(new[] { (301, 0), (1, -1) }, restored.Items.Select(x => (x.ItemId, x.RemainingCount)).ToArray());
            Assert.Same(Catalog.GetProduceItem(301).Effects, restored.Items[0].Effects);
        }

        [Fact]
        public void RoundTrip_DrinksAndItems_Kept()
        {
            var snapshot = StartSnapshot();
            snapshot.Drinks = new[] { 1, 1, 104 };
            snapshot.PendingDrinkId = 101;
            snapshot.ProduceItems = new[] { 301, 1 };
            snapshot.ExamBackup = new ExamBackupSnapshot { Parameters = new int[3], Hp = 1, NextInstanceId = 1, Drinks = new[] { 2 } };

            var state = snapshot.ToState(Catalog);

            Assert.Equal(new[] { 1, 1, 104 }, state.Drinks);
            Assert.Equal(101, state.PendingDrinkId);
            Assert.Equal(new[] { 301, 1 }, state.ProduceItems);
            Assert.Equal(new[] { 2 }, state.ExamBackup.Drinks);
            AssertSameState(state, RoundTrip(state));
        }

        [Fact]
        public void ToState_UnknownDrinkOrItemId_ThrowsArgumentException()
        {
            var drinks = StartSnapshot();
            drinks.Drinks = new[] { 999 };
            Assert.Throws<ArgumentException>(() => drinks.ToState(Catalog));

            var pending = StartSnapshot();
            pending.PendingDrinkId = 999;
            Assert.Throws<ArgumentException>(() => pending.ToState(Catalog));

            var items = StartSnapshot();
            items.ProduceItems = new[] { 999 };
            Assert.Throws<ArgumentException>(() => items.ToState(Catalog));

            var (catalog, _, lesson) = PersistentSnapshotSource();
            lesson.Items = new[] { new LessonItemSnapshot { ItemId = 999, RemainingCount = 1 } };
            Assert.Throws<ArgumentException>(() => lesson.ToState(catalog));

            var backup = StartSnapshot();
            backup.ExamBackup = new ExamBackupSnapshot { Parameters = new int[3], Hp = 1, NextInstanceId = 1, Drinks = new[] { 999 } };
            Assert.Throws<ArgumentException>(() => backup.ToState(Catalog));
        }

        [Theory]
        [InlineData(PersistentOriginKind.Nothing, 104)]
        [InlineData(PersistentOriginKind.Drink, 999)]
        public void ToState_InvalidPersistentOrigin_ThrowsArgumentException(PersistentOriginKind kind, int id)
        {
            var (catalog, _, snapshot) = PersistentSnapshotSource();
            snapshot.Persistents[0].OriginKind = kind;
            snapshot.Persistents[0].OriginId = id;
            Assert.Throws<ArgumentException>(() => snapshot.ToState(catalog));
        }

        [Fact]
        public void LessonSnapshot_From_WithOtherCatalogInstance_Throws()
        {
            var (catalog, cardId) = FindPersistentCard(false);
            var state = PersistentState(catalog, cardId, false);

            Assert.Throws<InvalidOperationException>(() => LessonSnapshot.From(state, TestProduceMaster.Create()));
        }
    }
}
