using System.Collections.Generic;
using Uta.Client.Application.Produce;

namespace Uta.Client.Presentation.Produce
{
    /// <summary>育成アイテム・山札・捨札・除外の一覧のモーダルの表示の値と文字を作る。</summary>
    public sealed class DeckListDtoFactory
    {
        private readonly LessonCardDtoFactory lessonCardDtoFactory;

        private readonly ProduceItemDtoFactory produceItemDtoFactory;

        public DeckListDtoFactory(LessonCardDtoFactory lessonCardDtoFactory, ProduceItemDtoFactory produceItemDtoFactory)
        {
            this.lessonCardDtoFactory = lessonCardDtoFactory;
            this.produceItemDtoFactory = produceItemDtoFactory;
        }

        public DeckListViewDto Create(ProduceStateResult state)
        {
            if (state == null || state.Lesson == null)
            {
                return new DeckListViewDto(new[] { new DeckSectionHeaderRowViewDto("レッスン中ではありません", new List<string>()) });
            }

            var lesson = state.Lesson;
            var sections = new List<DeckSectionHeaderRowViewDto>
            {
                Section(state, "手札", new List<int>(lesson.Hand)),
                Section(state, "山札", Sorted(lesson.DrawPile)),
                Section(state, "捨札", Sorted(lesson.Discard)),
                Section(state, "除外", Sorted(lesson.Exiled)),
            };
            // 山札が長いと下まで送らないと見えないので、先頭に置く
            var items = produceItemDtoFactory.CreateSection(state);
            if (items != null)
            {
                sections.Insert(0, items);
            }

            return new DeckListViewDto(sections);
        }

        private static List<int> Sorted(IReadOnlyList<int> source)
        {
            var list = new List<int>(source);
            list.Sort();
            return list;
        }

        private DeckSectionHeaderRowViewDto Section(ProduceStateResult state, string name, List<int> ids)
        {
            var rows = new List<string>();
            foreach (var id in ids)
            {
                var card = lessonCardDtoFactory.Create(state, id);
                rows.Add($"{card.Title}　{card.Costs}\n{card.Description}");
            }

            if (rows.Count == 0)
            {
                rows.Add("（なし）");
            }

            return new DeckSectionHeaderRowViewDto($"{name} {ids.Count} 枚", rows);
        }
    }
}
