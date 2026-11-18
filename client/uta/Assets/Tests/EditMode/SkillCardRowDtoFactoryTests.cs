using System.Collections.Generic;
using NUnit.Framework;
using Uta.Client.Presentation.Produce;
using Uta.Shared.Domain.Lesson;

namespace Uta.Client.Tests
{
    public sealed class SkillCardRowDtoFactoryTests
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

        private static SkillCardRowDtoFactory Build()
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
            return new SkillCardRowDtoFactory(CreateCatalog(), db);
        }

        [Test]
        public void Create_NotEnhanced_UsesNormalFace()
        {
            var dto = Build().Create(1, false);

            Assert.AreEqual("テストカード [SR] アクティブ", dto.Title);
            Assert.AreEqual("消費 4", dto.Costs);
            Assert.AreEqual("通常の説明", dto.Description);
        }

        [Test]
        public void Create_Enhanced_UsesEnhancedFace()
        {
            var dto = Build().Create(1, true);

            Assert.AreEqual("テストカード+ [SR] アクティブ", dto.Title);
            Assert.AreEqual("消費 3", dto.Costs);
            Assert.AreEqual("強化の説明", dto.Description);
        }

        [Test]
        public void Create_EnhancedWithoutFace_FallsBackToNormal()
        {
            var dto = Build().Create(2, true);

            Assert.AreEqual("不調の説明", dto.Description);
            Assert.AreEqual("コストなし", dto.Costs);
        }

        [Test]
        public void Create_UnknownCard_Throws()
        {
            Assert.Throws<KeyNotFoundException>(() => Build().Create(99, false));
        }
    }
}
