using NUnit.Framework;
using Uta.Shared.Domain.Produce;

namespace Uta.Client.Tests
{
    public sealed class LessonCardDtoFactoryTests
    {
        [Test]
        public void Create_Normal_UsesNormalFace()
        {
            var dto = LessonTestData.Cards().Create(LessonTestData.State(), 1);

            Assert.AreEqual("テストカード [SR] アクティブ", dto.Title);
            Assert.AreEqual("消費 4", dto.Costs);
            Assert.AreEqual("通常の説明", dto.Description);
        }

        [Test]
        public void Create_DeckEnhanced_UsesEnhancedFace()
        {
            var dto = LessonTestData.Cards().Create(LessonTestData.State(), 3);

            Assert.AreEqual("テストカード+ [SR] アクティブ", dto.Title);
            Assert.AreEqual("消費 3", dto.Costs);
            Assert.AreEqual("強化の説明", dto.Description);
        }

        [Test]
        public void Create_LessonEnhanced_UsesEnhancedFace()
        {
            var state = LessonTestData.State(ProducePhase.Lesson, LessonTestData.Lesson(lessonEnhanced: new[] { 1 }));

            var dto = LessonTestData.Cards().Create(state, 1);

            Assert.AreEqual("テストカード+ [SR] アクティブ", dto.Title);
        }

        [Test]
        public void Create_NotInDeck_Placeholder()
        {
            var dto = LessonTestData.Cards().Create(LessonTestData.State(), 99);

            Assert.AreEqual("カード？", dto.Title);
            Assert.AreEqual("", dto.Costs);
            Assert.AreEqual("", dto.Description);
        }
    }
}
