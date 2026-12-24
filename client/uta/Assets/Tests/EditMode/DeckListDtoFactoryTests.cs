using System;
using NUnit.Framework;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Produce;
using Uta.Shared.Domain.Lesson;
using Uta.Shared.Domain.Produce;

namespace Uta.Client.Tests
{
    public sealed class DeckListDtoFactoryTests
    {
        [Test]
        public void Create_FourSectionsInOrder()
        {
            var state = LessonTestData.State(ProducePhase.Lesson,
                LessonTestData.Lesson(hand: new[] { 2, 1 }, drawPile: new[] { 3, 1 }, exiled: new[] { 2 }));
            var dto = new DeckListDtoFactory(LessonTestData.Cards(), LessonTestData.Items()).Create(state);
            Assert.AreEqual(4, dto.Sections.Count);
            Assert.AreEqual("手札 2 枚", dto.Sections[0].Header);
            Assert.AreEqual("山札 2 枚", dto.Sections[1].Header);
            Assert.AreEqual("捨札 0 枚", dto.Sections[2].Header);
            Assert.AreEqual("除外 1 枚", dto.Sections[3].Header);
            Assert.AreEqual("不調カード [N] 不調　コストなし\n不調の説明", dto.Sections[0].Rows[0]);
            Assert.AreEqual(2, dto.Sections[0].Rows.Count);
            Assert.AreEqual("テストカード [SR] アクティブ　消費 4\n通常の説明", dto.Sections[1].Rows[0]);
            Assert.AreEqual("テストカード+ [SR] アクティブ　消費 3\n強化の説明", dto.Sections[1].Rows[1]);
            CollectionAssert.AreEqual(new[] { "（なし）" }, dto.Sections[2].Rows);
        }

        [Test]
        public void Create_WithItems_PutsItemsFirst()
        {
            var state = LessonTestData.State(ProducePhase.Lesson,
                LessonTestData.Lesson(produceItemRemainingCounts: new[] { 2 }), produceItems: new[] { 1 });
            var dto = new DeckListDtoFactory(LessonTestData.Cards(), LessonTestData.Items()).Create(state);
            Assert.AreEqual(5, dto.Sections.Count);
            Assert.AreEqual("育成アイテム 1 個", dto.Sections[0].Header);
            Assert.AreEqual("手札 0 枚", dto.Sections[1].Header);
        }

        [Test]
        public void Create_NoLesson_ShowsMessage()
        {
            var dto = new DeckListDtoFactory(LessonTestData.Cards(), LessonTestData.Items()).Create(LessonTestData.State(ProducePhase.WeekSelect));
            Assert.AreEqual(1, dto.Sections.Count);
            Assert.AreEqual("レッスン中ではありません", dto.Sections[0].Header);
            Assert.AreEqual(0, dto.Sections[0].Rows.Count);
        }
    }
}
