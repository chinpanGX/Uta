using NUnit.Framework;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Produce;
using Uta.Shared.Domain.Produce;

namespace Uta.Client.Tests
{
    public sealed class DrinkDtoFactoryTests
    {
        private static ProduceStateResult State(int[] drinks, int pendingDrinkId = 0)
        {
            return LessonTestData.State(ProducePhase.WeekSelect, drinks: drinks, pendingDrinkId: pendingDrinkId);
        }

        [Test]
        public void Create_ReturnsNamePlanDescription()
        {
            var row = LessonTestData.Drinks().Create(2);
            Assert.AreEqual("理論ドリンク", row.Title);
            Assert.AreEqual("理論", row.Costs);
            Assert.AreEqual("理論の説明", row.Description);
        }

        [Test]
        public void GainedText_Added_ReturnsLast()
        {
            var text = LessonTestData.Drinks().GainedText(State(new[] { 2 }), State(new[] { 2, 1 }));
            Assert.AreEqual("ドリンク「テストドリンク」を獲得\nドリンクの説明", text);
        }

        [Test]
        public void GainedText_Pending_ReturnsPending()
        {
            var text = LessonTestData.Drinks().GainedText(State(new[] { 1, 1, 1 }), State(new[] { 1, 1, 1 }, 2));
            Assert.AreEqual("ドリンク「理論ドリンク」を獲得\n理論の説明", text);
        }

        [Test]
        public void GainedText_SameCount_ReturnsEmpty()
        {
            Assert.AreEqual("", LessonTestData.Drinks().GainedText(State(new[] { 1 }), State(new[] { 1 })));
        }

        [Test]
        public void GainedText_UsedAndGained_ReturnsLast()
        {
            var text = LessonTestData.Drinks().GainedText(State(new[] { 1 }), State(new[] { 2 }), usedDrink: true);
            Assert.AreEqual("ドリンク「理論ドリンク」を獲得\n理論の説明", text);
        }

        [Test]
        public void GainedText_NullBefore_ReturnsEmpty()
        {
            Assert.AreEqual("", LessonTestData.Drinks().GainedText(null, State(new[] { 1 })));
        }
    }
}
