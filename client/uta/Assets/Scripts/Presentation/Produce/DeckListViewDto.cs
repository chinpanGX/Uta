using System;
using System.Collections.Generic;

namespace Uta.Client.Presentation.Produce
{
    /// <summary>山札・捨札・除外の一覧のモーダルの表示の値。</summary>
    public sealed class DeckListViewDto
    {
        public DeckListViewDto(IReadOnlyList<DeckSectionHeaderRowViewDto> sections)
        {
            Sections = sections ?? throw new ArgumentNullException(nameof(sections));
        }

        public IReadOnlyList<DeckSectionHeaderRowViewDto> Sections { get; }
    }
}
