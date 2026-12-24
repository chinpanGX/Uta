using NUnit.Framework;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Produce;
using Uta.Shared.Domain.Produce;

namespace Uta.Client.Tests
{
    public sealed class ProduceItemDtoFactoryTests
    {
        private static ProduceStateResult State(int[] produceItems, int[] remainingCounts = null)
        {
            var lesson = remainingCounts == null ? null : LessonTestData.Lesson(produceItemRemainingCounts: remainingCounts);
            return LessonTestData.State(ProducePhase.Lesson, lesson, produceItems: produceItems);
        }

        [Test]
        public void CreateSection_InLesson_ShowsRemaining()
        {
            var section = LessonTestData.Items().CreateSection(State(new[] { 1, 2 }, new[] { 2, -1 }));
            Assert.AreEqual("育成アイテム 2 個", section.Header);
            CollectionAssert.AreEqual(new[] { "テストアイテム　残り 2 回\nアイテムの説明", "常駐アイテム　回数制限なし\n常駐の説明" }, section.Rows);
        }

        [Test]
        public void CreateSection_None_ReturnsNull()
        {
            Assert.IsNull(LessonTestData.Items().CreateSection(State(new int[0])));
        }

        [Test]
        public void GainedText_Added_ReturnsLast()
        {
            var text = LessonTestData.Items().GainedText(State(new[] { 1 }), State(new[] { 1, 2 }));
            Assert.AreEqual("育成アイテム「常駐アイテム」を獲得\n常駐の説明", text);
        }

        [Test]
        public void GainedText_SameOrNull_ReturnsEmpty()
        {
            Assert.AreEqual("", LessonTestData.Items().GainedText(State(new[] { 1 }), State(new[] { 1 })));
            Assert.AreEqual("", LessonTestData.Items().GainedText(null, State(new[] { 1 })));
        }

        [Test]
        public void TriggeredText_Decreased_ReturnsName()
        {
            var text = LessonTestData.Items().TriggeredText(State(new[] { 1, 2 }, new[] { 2, -1 }), State(new[] { 1, 2 }, new[] { 1, -1 }));
            Assert.AreEqual("テストアイテム", text);
        }

        [Test]
        public void TriggeredText_NoDecrease_ReturnsEmpty()
        {
            Assert.AreEqual("", LessonTestData.Items().TriggeredText(State(new[] { 1 }, new[] { 2 }), State(new[] { 1 }, new[] { 2 })));
        }

        [Test]
        public void TriggeredText_NoLesson_ReturnsEmpty()
        {
            Assert.AreEqual("", LessonTestData.Items().TriggeredText(State(new[] { 1 }, new[] { 2 }), State(new[] { 1 })));
        }
    }
}
