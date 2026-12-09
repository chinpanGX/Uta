using System.Collections.Generic;
using Uta.Client.Application.Produce;

namespace Uta.Client.Presentation.Produce
{
    /// <summary>山札・捨札・除外などの一覧のモーダルの表示の値を作る。状態を持たず、通信・遷移・View に触れない。</summary>
    public sealed class DeckListDtoFactory
    {
        private readonly LessonCardDtoFactory lessonCardDtoFactory;

        public DeckListDtoFactory(LessonCardDtoFactory lessonCardDtoFactory)
        {
            this.lessonCardDtoFactory = lessonCardDtoFactory;
        }

        public DeckListViewDto Create(ProduceStateResult state)
        {
            if (state == null || state.Lesson == null)
            {
                return new DeckListViewDto(new[]
                {
                    new DeckSectionHeaderRowViewDto("レッスン中ではありません", new List<string>()),
                });
            }

            var lesson = state.Lesson;
            var hand = new List<int>(lesson.Hand);
            var draw = new List<int>(lesson.DrawPile);
            draw.Sort();
            var discard = new List<int>(lesson.Discard);
            discard.Sort();
            var exiled = new List<int>(lesson.Exiled);
            exiled.Sort();

            var sections = new List<DeckSectionHeaderRowViewDto>
            {
                CreateSection(state, "手札", hand),
                CreateSection(state, "山札", draw),
                CreateSection(state, "捨札", discard),
                CreateSection(state, "除外", exiled),
            };
            return new DeckListViewDto(sections);
        }

        private DeckSectionHeaderRowViewDto CreateSection(ProduceStateResult state, string name, List<int> ids)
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
