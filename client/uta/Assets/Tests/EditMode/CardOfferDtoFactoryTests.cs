using System.Collections.Generic;
using NUnit.Framework;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Produce;
using Uta.Shared.Domain.Lesson;

namespace Uta.Client.Tests
{
    public sealed class CardOfferDtoFactoryTests
    {
        private static ICardCatalog CreateCatalog()
        {
            var cards = new[]
            {
                new CardRow(1, Plan.Free, CardType.Active, Rarity.SR, 1, false, false, false),
                new CardRow(2, Plan.Free, CardType.Trouble, Rarity.N, 1, false, false, false),
            };
            var faces = new[]
            {
                new CardFaceRow(1, CardFaceKind.Normal, 10, 0),
                new CardFaceRow(1, CardFaceKind.Enhanced, 11, 0),
                new CardFaceRow(2, CardFaceKind.Normal, 12, 0),
            };
            var costs = new[]
            {
                new CardCostRow(1, CardFaceKind.Normal, 1, CostKind.Consume, 4),
                new CardCostRow(1, CardFaceKind.Enhanced, 1, CostKind.Consume, 3),
            };
            var effects = new[]
            {
                new EffectRow(10, 1, EffectOp.GainParam, StatusKind.Nothing, PersistentTrigger.Nothing, 9, 0, 0, 0, 0, 0, 0),
                new EffectRow(11, 1, EffectOp.GainParam, StatusKind.Nothing, PersistentTrigger.Nothing, 14, 0, 0, 0, 0, 0, 0),
                new EffectRow(12, 1, EffectOp.GainParam, StatusKind.Nothing, PersistentTrigger.Nothing, 0, 0, 0, 0, 0, 0, 0),
            };
            return CardCatalog.Create(cards, faces, costs, effects, new ConditionRow[0]);
        }

        private static CardOfferDtoFactory Build()
        {
            var db = TestMasterData.Build(b =>
            {
                b.Append(new[]
                {
                    new Uta.MasterData.Card { CardId = 1, Name = "テストカード", Plan = Uta.MasterData.Plan.Free, Type = Uta.MasterData.CardType.Active, Rarity = Uta.MasterData.Rarity.SR, UnlockLv = 1 },
                    new Uta.MasterData.Card { CardId = 2, Name = "不調カード", Plan = Uta.MasterData.Plan.Free, Type = Uta.MasterData.CardType.Trouble, Rarity = Uta.MasterData.Rarity.N, UnlockLv = 1 },
                });
                b.Append(new[]
                {
                    new Uta.MasterData.CardFace { CardId = 1, Face = Uta.MasterData.CardFaceKind.Normal, EffectGroupId = 10, Description = "通常の説明" },
                    new Uta.MasterData.CardFace { CardId = 1, Face = Uta.MasterData.CardFaceKind.Enhanced, EffectGroupId = 11, Description = "強化の説明" },
                    new Uta.MasterData.CardFace { CardId = 2, Face = Uta.MasterData.CardFaceKind.Normal, EffectGroupId = 12, Description = "不調の説明" },
                });
            });
            return new CardOfferDtoFactory(new SkillCardRowDtoFactory(CreateCatalog(), db));
        }

        private static ProduceStateResult State()
        {
            var deck = new List<ProduceDeckCard>();
            for (var i = 1; i <= 14; i++)
            {
                deck.Add(new ProduceDeckCard(i, 1, false));
            }

            return TestProduce.StateResult(deck: deck, cardOffers: new[] { 1, 2 });
        }

        [Test]
        public void Create_BuildsRowsAndDeckCount()
        {
            var dto = Build().Create(State());

            Assert.AreEqual(2, dto.Cards.Count);
            Assert.AreEqual(0, dto.Cards[0].Index);
            Assert.AreEqual("テストカード [SR] アクティブ", dto.Cards[0].Card.Title);
            Assert.AreEqual(1, dto.Cards[1].Index);
            Assert.AreEqual("デッキ 14 枚", dto.DeckCount);
        }

        [Test]
        public void PickConfirmText_AppendsQuestion()
        {
            var factory = Build();
            var dto = factory.Create(State());

            Assert.AreEqual("テストカード [SR] アクティブ を獲得します。よろしいですか？", factory.PickConfirmText(dto.Cards[0]));
        }
    }
}
