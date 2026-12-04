using NUnit.Framework;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Common;
using Uta.Shared.Domain.Lesson;

namespace Uta.Client.Tests
{
    public sealed class DisplayTextCardTests
    {
        [Test]
        public void CardTitle_Enhanced_HasPlus()
        {
            Assert.AreEqual("テストカード+ [SR] アクティブ", DisplayText.CardTitle("テストカード", true, Rarity.SR, CardType.Active));
        }

        [Test]
        public void CardTitle_NotEnhanced_NoPlus()
        {
            Assert.AreEqual("テストカード [SR] アクティブ", DisplayText.CardTitle("テストカード", false, Rarity.SR, CardType.Active));
        }

        [Test]
        public void Costs_TwoCosts_JoinedInOrder()
        {
            var costs = new[] { new CostDef(CostKind.Consume, 4), new CostDef(CostKind.HpDirect, 2) };

            Assert.AreEqual("消費 4、体力消費 2", DisplayText.Costs(costs));
        }

        [Test]
        public void Costs_Empty_IsNoCost()
        {
            Assert.AreEqual("コストなし", DisplayText.Costs(new CostDef[0]));
        }

        [Test]
        public void Change_OnlyNonZeroInOrder()
        {
            Assert.AreEqual("歌唱 +40\n表現 +15\n体力 -8", DisplayText.Change(new ProduceChange(40, 0, 15, -8)));
        }

        [Test]
        public void Change_AllZero_Empty()
        {
            Assert.AreEqual("", DisplayText.Change(new ProduceChange(0, 0, 0, 0)));
        }
    }
}
