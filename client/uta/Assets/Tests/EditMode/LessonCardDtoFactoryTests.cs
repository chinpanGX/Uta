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

            Assert.That(dto.Title, Is.EqualTo("テストカード [SR] アクティブ"));
            Assert.That(dto.Costs, Is.EqualTo("消費 4"));
            Assert.That(dto.Description, Is.EqualTo("通常の説明"));
        }

        [Test]
        public void Create_DeckEnhanced_UsesEnhancedFace()
        {
            var dto = LessonTestData.Cards().Create(LessonTestData.State(), 3);

            Assert.That(dto.Title, Is.EqualTo("テストカード+ [SR] アクティブ"));
            Assert.That(dto.Costs, Is.EqualTo("消費 3"));
            Assert.That(dto.Description, Is.EqualTo("強化の説明"));
        }

        [Test]
        public void Create_LessonEnhanced_UsesEnhancedFace()
        {
            var state = LessonTestData.State(lesson: LessonTestData.Lesson(lessonEnhanced: new[] { 1 }));

            Assert.That(LessonTestData.Cards().Create(state, 1).Title, Is.EqualTo("テストカード+ [SR] アクティブ"));
        }

        [Test]
        public void Create_NotInDeck_Placeholder()
        {
            var dto = LessonTestData.Cards().Create(LessonTestData.State(), 99);

            Assert.That(dto.Title, Is.EqualTo("カード？"));
            Assert.That(dto.Costs, Is.EqualTo(""));
            Assert.That(dto.Description, Is.EqualTo(""));
        }
    }
}
