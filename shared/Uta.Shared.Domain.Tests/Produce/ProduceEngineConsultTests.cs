using System;
using System.Collections.Generic;
using System.Linq;
using Uta.Shared.Domain.Lesson;
using Uta.Shared.Domain.Produce;
using Xunit;

namespace Uta.Shared.Domain.Tests.Produce
{
    /// <summary>相談（produce.md 3.9）。</summary>
    public class ProduceEngineConsultTests
    {
        internal static readonly ProduceCatalog Catalog = CreateEventCatalog();

        // 使う週の枠を、相談・おでかけのある形に替えたマスタ
        private static ProduceCatalog CreateEventCatalog()
        {
            var rows = TestProduceMaster.LoadRows();
            SetSlots(rows, 2, 4, ActionKind.Supply, ActionKind.Outing, ActionKind.Consult);
            SetSlots(rows, 2, 7, ActionKind.Outing, ActionKind.Consult);
            SetSlots(rows, 3, 3, ActionKind.Supply, ActionKind.Outing);
            SetSlots(rows, 3, 5, ActionKind.Supply, ActionKind.Outing, ActionKind.Consult);
            return TestProduceMaster.Create(rows);
        }

        private static void SetSlots(ProduceMasterRows rows, int scenario, int week, params ActionKind[] kinds)
        {
            rows.WeekActionSlots = rows.WeekActionSlots
                .Where(x => x.ScenarioId != scenario || x.Week != week)
                .Concat(kinds.Select((kind, i) => new WeekActionSlotRow(scenario, week, i + 1, kind)))
                .ToArray();
        }

        internal static void Accept(ProduceEngine engine, ProduceState state, TestRandomStreamSource streams, ProduceCommand command)
        {
            Assert.Equal(ProduceApplyResultKind.Accepted, engine.Apply(state, command, streams));
        }

        internal static void AssertRejected(ProduceEngine engine, ProduceState state, TestRandomStreamSource streams, ProduceCommand command, ProduceApplyResultKind expected)
        {
            var before = ProduceStateComparer.Describe(state);
            var requests = streams.Requests.Count;
            Assert.Equal(expected, engine.Apply(state, command, streams));
            Assert.Equal(before, ProduceStateComparer.Describe(state));
            Assert.Equal(requests, streams.Requests.Count);
        }

        internal static ProduceState Edit(ProduceState state, Action<ProduceSnapshot> edit)
        {
            var snapshot = ProduceSnapshot.From(state, Catalog);
            edit(snapshot);
            return snapshot.ToState(Catalog);
        }

        // 前の週のカードの選択肢を断って、指定の週を始める
        internal static ProduceState ToWeek(ProduceEngine engine, TestRandomStreamSource streams, ProduceState state, int week)
        {
            state = Edit(
                state,
                x =>
                {
                    x.Week = week - 1;
                    x.Phase = ProducePhase.CardOffer;
                    x.OfferCards = new[] { Catalog.Cards.CardIds[0] };
                    x.ClassOptionParams = new int[0];
                });
            Accept(engine, state, streams, ProduceCommand.OfferDecline());
            return state;
        }

        internal static ProduceState StartAt(ProduceEngine engine, TestRandomStreamSource streams, int week, int pt)
        {
            var state = engine.Start(new ProduceStartInput(2, 1, 1, new SupportCardInput[0]), streams);
            return ToWeek(engine, streams, Edit(state, x => x.ProducePt = pt), week);
        }

        internal static int Slot(ProduceEngine engine, ProduceState state, WeekChoiceKind kind)
        {
            return engine.GetWeekChoices(state).Single(x => x.Kind == kind).SlotIndex;
        }

        internal static void EnterConsult(ProduceEngine engine, ProduceState state, TestRandomStreamSource streams)
        {
            Accept(engine, state, streams, ProduceCommand.ChooseOther(Slot(engine, state, WeekChoiceKind.Consult)));
            Assert.Equal(ProducePhase.Consult, state.Phase);
        }

        private static (ProduceEngine, ProduceState, TestRandomStreamSource) InConsult(int pt = 1000)
        {
            var engine = new ProduceEngine(Catalog);
            var streams = new TestRandomStreamSource(1);
            var state = StartAt(engine, streams, 4, pt);
            EnterConsult(engine, state, streams);
            return (engine, state, streams);
        }

        [Fact]
        public void Items_FourCardsAndFourDrinks_NoDuplicate()
        {
            var (engine, state, _) = InConsult();

            var items = engine.GetConsultItems(state);

            Assert.Equal(Enumerable.Range(0, 8).ToArray(), items.Select(x => x.Index).ToArray());
            Assert.Equal(4, items.Where(x => !x.IsDrink).Select(x => x.ItemId).Distinct().Count());
            Assert.Equal(4, items.Where(x => x.IsDrink).Select(x => x.ItemId).Distinct().Count());
            Assert.Single(items, x => x.Discounted);
        }

        [Fact]
        public void Discount_RoundsDown()
        {
            var (engine, state, _) = InConsult();
            var rare = Catalog.Cards.CardIds.First(x => Catalog.Cards.Get(x).Rarity == Rarity.R);
            state = Edit(
                state,
                x =>
                {
                    x.ConsultCards = new[] { rare };
                    x.ConsultDiscountIndex = 0;
                });

            Assert.Equal(56, engine.GetConsultItems(state)[0].Price);
        }

        [Fact]
        public void Exchange_AddsCardOnce()
        {
            var (engine, state, streams) = InConsult();
            var item = engine.GetConsultItems(state)[0];
            var instanceId = state.NextInstanceId;

            Accept(engine, state, streams, ProduceCommand.ConsultExchange(0));

            var card = state.Deck.Last();
            Assert.Equal((instanceId, item.ItemId, false), (card.InstanceId, card.CardId, card.Enhanced));
            Assert.Equal(1000 - item.Price, state.ProducePt);
            Assert.True(engine.GetConsultItems(state)[0].Sold);
            Assert.Equal(ProducePhase.Consult, state.Phase);
            AssertRejected(engine, state, streams, ProduceCommand.ConsultExchange(0), ProduceApplyResultKind.InvalidArgument);
            AssertRejected(engine, state, streams, ProduceCommand.ConsultExchange(8), ProduceApplyResultKind.InvalidArgument);
            AssertRejected(engine, state, streams, ProduceCommand.ConsultExchange(-1), ProduceApplyResultKind.InvalidArgument);
        }

        [Fact]
        public void NotEnoughPt_Rejected_ExactPtAccepted()
        {
            var (engine, state, streams) = InConsult(0);
            var price = engine.GetConsultItems(state)[0].Price;
            state = Edit(state, x => x.ProducePt = price - 1);
            AssertRejected(engine, state, streams, ProduceCommand.ConsultExchange(0), ProduceApplyResultKind.InvalidArgument);
            AssertRejected(engine, state, streams, ProduceCommand.ConsultEnhance(engine.GetEnhanceableCards(state)[0]), ProduceApplyResultKind.InvalidArgument);

            state = Edit(state, x => x.ProducePt = price);
            Accept(engine, state, streams, ProduceCommand.ConsultExchange(0));
            Assert.Equal(0, state.ProducePt);
        }

        [Fact]
        public void FourthDrink_OrganizeThenBackToConsult()
        {
            var (engine, state, streams) = InConsult();
            state = Edit(state, x => x.Drinks = new[] { 1, 2, 3 });

            Accept(engine, state, streams, ProduceCommand.ConsultExchange(state.ConsultCards.Count));
            Assert.Equal(ProducePhase.DrinkOrganize, state.Phase);
            Accept(engine, state, streams, ProduceCommand.DiscardDrink(0));

            Assert.Equal(ProducePhase.Consult, state.Phase);
            Assert.Equal(3, state.Drinks.Count);
        }

        [Fact]
        public void Enhance_OncePerConsult()
        {
            var (engine, state, streams) = InConsult();
            var targets = engine.GetEnhanceableCards(state);

            Accept(engine, state, streams, ProduceCommand.ConsultEnhance(targets[0]));

            Assert.True(state.Deck.Single(x => x.InstanceId == targets[0]).Enhanced);
            Assert.Equal(900, state.ProducePt);
            AssertRejected(engine, state, streams, ProduceCommand.ConsultEnhance(targets[1]), ProduceApplyResultKind.InvalidArgument);
        }

        [Fact]
        public void Enhance_CostRisesAndCarriesOver()
        {
            var (engine, state, streams) = InConsult();
            Assert.Equal(100, engine.GetConsultEnhanceCost(state));
            Accept(engine, state, streams, ProduceCommand.ConsultEnhance(engine.GetEnhanceableCards(state)[0]));
            Assert.Equal(125, engine.GetConsultEnhanceCost(state));
            Accept(engine, state, streams, ProduceCommand.ConsultFinish());

            state = ToWeek(engine, streams, state, 7);
            EnterConsult(engine, state, streams);
            Accept(engine, state, streams, ProduceCommand.ConsultEnhance(engine.GetEnhanceableCards(state)[0]));

            Assert.Equal(775, state.ProducePt);
            Assert.Equal(150, engine.GetConsultEnhanceCost(state));
        }

        [Fact]
        public void EnhanceAndRemove_CountedSeparately()
        {
            var (engine, state, streams) = InConsult();
            var deck = state.Deck.Count;

            Accept(engine, state, streams, ProduceCommand.ConsultEnhance(engine.GetEnhanceableCards(state)[0]));
            Assert.Equal(100, engine.GetConsultRemoveCost(state));
            Accept(engine, state, streams, ProduceCommand.ConsultRemove(engine.GetRemovableCards(state)[0]));

            Assert.Equal((1, 1), (state.ConsultEnhanceCount, state.ConsultRemoveCount));
            Assert.Equal(deck - 1, state.Deck.Count);
            Assert.Equal(800, state.ProducePt);
            AssertRejected(engine, state, streams, ProduceCommand.ConsultRemove(engine.GetRemovableCards(state)[0]), ProduceApplyResultKind.InvalidArgument);
        }

        [Fact]
        public void Remove_FirstUniqueCardRejected_SecondAccepted()
        {
            var (engine, state, streams) = InConsult();
            var uniqueCardId = Catalog.GetIdol(1).UniqueCardId;
            var first = state.Deck.Single(x => x.CardId == uniqueCardId).InstanceId;
            var second = state.NextInstanceId;
            state = Edit(
                state,
                x =>
                {
                    x.Deck = x.Deck.Concat(new[] { new CardInstanceSnapshot { InstanceId = second, CardId = uniqueCardId } }).ToArray();
                    x.NextInstanceId = second + 1;
                });

            AssertRejected(engine, state, streams, ProduceCommand.ConsultRemove(first), ProduceApplyResultKind.InvalidArgument);
            Accept(engine, state, streams, ProduceCommand.ConsultRemove(second));

            Assert.Contains(state.Deck, x => x.InstanceId == first);
            Assert.DoesNotContain(state.Deck, x => x.InstanceId == second);
        }

        [Fact]
        public void Enhance_EnhancedCard_Rejected()
        {
            var (engine, state, streams) = InConsult();
            var target = engine.GetEnhanceableCards(state)[0];
            state = Edit(state, x => x.Deck.Single(c => c.InstanceId == target).Enhanced = true);

            Assert.DoesNotContain(target, engine.GetEnhanceableCards(state));
            AssertRejected(engine, state, streams, ProduceCommand.ConsultEnhance(target), ProduceApplyResultKind.InvalidArgument);
        }

        [Fact]
        public void Finish_GoesToNextWeek()
        {
            var (engine, state, streams) = InConsult();

            Accept(engine, state, streams, ProduceCommand.ConsultFinish());

            Assert.Equal((5, ProducePhase.WeekSelect, false), (state.Week, state.Phase, state.InConsult));
            Assert.Empty(state.ConsultCards);
            Assert.Empty(state.ConsultDrinks);
            Assert.Equal(0, state.OutingEventId);
        }

        [Fact]
        public void OutsideConsult_UnexpectedPhase()
        {
            var engine = new ProduceEngine(Catalog);
            var streams = new TestRandomStreamSource(1);
            var state = StartAt(engine, streams, 4, 1000);
            var commands = new[]
            {
                ProduceCommand.ConsultExchange(0),
                ProduceCommand.ConsultEnhance(1),
                ProduceCommand.ConsultRemove(1),
                ProduceCommand.ConsultFinish(),
                ProduceCommand.CardSelectPick(1),
                ProduceCommand.CardSelectDecline(),
            };

            foreach (var command in commands)
            {
                AssertRejected(engine, state, streams, command, ProduceApplyResultKind.UnexpectedPhase);
            }

            Assert.Throws<InvalidOperationException>(() => engine.GetConsultItems(state));
        }
    }
}
