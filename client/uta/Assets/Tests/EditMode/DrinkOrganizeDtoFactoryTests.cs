using System;
using NUnit.Framework;
using Uta.Client.Presentation.Produce;
using Uta.Shared.Domain.Produce;

namespace Uta.Client.Tests
{
    public sealed class DrinkOrganizeDtoFactoryTests
    {
        private static DrinkOrganizeDtoFactory Factory()
        {
            return new DrinkOrganizeDtoFactory(LessonTestData.Drinks());
        }

        [Test]
        public void Create_FourDrinks_PendingIsLast()
        {
            var dto = Factory().Create(LessonTestData.State(ProducePhase.DrinkOrganize, drinks: new[] { 1, 2, 1 }, pendingDrinkId: 2));
            Assert.AreEqual(4, dto.Drinks.Count);
            Assert.AreEqual("理論ドリンク（今回の獲得）", dto.Drinks[3].Title);
        }

        [Test]
        public void Create_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => Factory().Create(null));
        }

        [Test]
        public void DiscardConfirmText_ReturnsName()
        {
            Assert.AreEqual("テストドリンク を捨てます。よろしいですか？", Factory().DiscardConfirmText(LessonTestData.Drinks().Create(1)));
        }
    }
}
