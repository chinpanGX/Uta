using System.Collections.Generic;
using System.Linq;
using Uta.Shared.Domain.Lesson;
using Uta.Shared.Domain.Produce;
using Xunit;
using static Uta.Shared.Domain.Tests.Produce.ProduceEngineConsultTests;

namespace Uta.Shared.Domain.Tests.Produce
{
    /// <summary>おでかけ（produce.md 3.10）。</summary>
    public class ProduceEngineOutingTests
    {
        private static (ProduceEngine, ProduceState, TestRandomStreamSource) At(int eventId, int pt = 1000)
        {
            var engine = new ProduceEngine(Catalog);
            var streams = new TestRandomStreamSource(1);
            var state = Edit(StartAt(engine, streams, 4, pt), x => x.OutingEventId = eventId);
            return (engine, state, streams);
        }

        private static ProduceCommand Choose(ProduceEngine engine, ProduceState state, int optionIndex)
        {
            return ProduceCommand.ChooseOuting(Slot(engine, state, WeekChoiceKind.Outing), optionIndex);
        }

        [Theory]
        [InlineData(4, new[] { 1, 2, 3 })]
        [InlineData(7, new[] { 4, 5, 6 })]
        public void Event_DrawnFromGroupOfWeek(int week, int[] expected)
        {
            var engine = new ProduceEngine(Catalog);
            var seen = new SortedSet<int>();
            for (ulong seed = 1; seed <= 100; seed++)
            {
                seen.Add(StartAt(engine, new TestRandomStreamSource(seed), week, 0).OutingEventId);
            }

            Assert.Equal(expected, seen);
        }

        [Theory]
        [InlineData(10, 16)]
        [InlineData(28, 30)]
        public void Recover_PercentOfMaxHp_UpToMax(int hp, int expected)
        {
            var (engine, state, streams) = At(1);
            state = Edit(state, x => x.Hp = hp);

            Accept(engine, state, streams, Choose(engine, state, 0));

            Assert.Equal(expected, state.Hp);
            Assert.Equal((5, 1000), (state.Week, state.ProducePt));
        }

        [Fact]
        public void NotEnoughPt_NotSelectable_ExactPtSelectable()
        {
            var (engine, state, streams) = At(1, 49);
            Assert.False(engine.GetOutingOptions(state)[1].Selectable);
            AssertRejected(engine, state, streams, Choose(engine, state, 1), ProduceApplyResultKind.InvalidArgument);
            AssertRejected(engine, state, streams, Choose(engine, state, 3), ProduceApplyResultKind.InvalidArgument);
            AssertRejected(engine, state, streams, Choose(engine, state, -1), ProduceApplyResultKind.InvalidArgument);

            state = Edit(state, x => x.ProducePt = 50);
            Assert.True(engine.GetOutingOptions(state)[1].Selectable);
        }

        [Fact]
        public void Drink_GainsDrink()
        {
            var (engine, state, streams) = At(1);

            Accept(engine, state, streams, Choose(engine, state, 1));

            Assert.Single(state.Drinks);
            Assert.Equal((5, 950), (state.Week, state.ProducePt));
        }

        [Fact]
        public void CardOffer_EntersCardOffer()
        {
            var (engine, state, streams) = At(2);

            Accept(engine, state, streams, Choose(engine, state, 1));

            Assert.Equal(ProducePhase.CardOffer, state.Phase);
            Assert.Equal(3, state.OfferCards.Count);
        }

        [Theory]
        [InlineData(1, 2, OutingEffect.EnhanceCard)]
        [InlineData(3, 1, OutingEffect.RemoveCard)]
        [InlineData(2, 2, OutingEffect.ChangeCard)]
        public void CardEffect_StopsInCardSelect(int eventId, int option, OutingEffect effect)
        {
            var (engine, state, streams) = At(eventId);
            Assert.Equal(effect, engine.GetOutingOptions(state)[option].Effect);

            Accept(engine, state, streams, Choose(engine, state, option));

            Assert.Equal((ProducePhase.CardSelect, 4, option), (state.Phase, state.Week, state.OutingOptionIndex));
            Assert.NotEmpty(engine.GetSelectableCards(state));
            AssertRejected(engine, state, streams, ProduceCommand.CardSelectPick(9999), ProduceApplyResultKind.InvalidArgument);

            var target = engine.GetSelectableCards(state)[0];
            Accept(engine, state, streams, ProduceCommand.CardSelectPick(target));
            Assert.Equal((5, -1), (state.Week, state.OutingOptionIndex));
            Assert.DoesNotContain(state.Deck, x => x.InstanceId == target && !x.Enhanced);
        }

        [Fact]
        public void Decline_DoesNotRefundPt()
        {
            var (engine, state, streams) = At(3);
            var deck = state.Deck.Count;
            Accept(engine, state, streams, Choose(engine, state, 1));

            Accept(engine, state, streams, ProduceCommand.CardSelectDecline());

            Assert.Equal((5, 950, deck), (state.Week, state.ProducePt, state.Deck.Count));
        }

        [Fact]
        public void Change_SameRarityOtherCard_KeepsEnhancedWithNewId()
        {
            var (engine, state, streams) = At(2);
            var target = engine.GetChangeableCards(state)[0];
            state = Edit(state, x => x.Deck.Single(c => c.InstanceId == target).Enhanced = true);
            var before = state.Deck.Single(x => x.InstanceId == target).CardId;
            var newId = state.NextInstanceId;
            Accept(engine, state, streams, Choose(engine, state, 2));

            Accept(engine, state, streams, ProduceCommand.CardSelectPick(target));

            Assert.DoesNotContain(state.Deck, x => x.InstanceId == target);
            var card = state.Deck.Last();
            Assert.Equal((newId, true), (card.InstanceId, card.Enhanced));
            Assert.NotEqual(before, card.CardId);
            Assert.Equal(Catalog.Cards.Get(before).Rarity, Catalog.Cards.Get(card.CardId).Rarity);
            Assert.Equal(newId + 1, state.NextInstanceId);
        }

        [Fact]
        public void NoTarget_NotSelectable()
        {
            var (engine, state, streams) = At(1);
            state = Edit(
                state,
                x =>
                {
                    foreach (var card in x.Deck)
                    {
                        card.Enhanced = true;
                    }
                });

            Assert.False(engine.GetOutingOptions(state)[2].Selectable);
            AssertRejected(engine, state, streams, Choose(engine, state, 2), ProduceApplyResultKind.InvalidArgument);
        }

        [Fact]
        public void Event_SameSeed_Same()
        {
            var engine = new ProduceEngine(Catalog);
            for (ulong seed = 1; seed <= 20; seed++)
            {
                Assert.Equal(
                    StartAt(engine, new TestRandomStreamSource(seed), 4, 0).OutingEventId,
                    StartAt(engine, new TestRandomStreamSource(seed), 4, 0).OutingEventId);
            }
        }
    }
}
