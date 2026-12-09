using System;
using System.Collections.Generic;

namespace Uta.Client.Presentation.Produce
{
    /// <summary>一覧の 1 つの区分。Header は見出しの行（DeckSectionHeaderRowView）、Rows はその下のカードの行（DeckCardRowView）の文字。</summary>
    public sealed class DeckSectionHeaderRowViewDto
    {
        public DeckSectionHeaderRowViewDto(string header, IReadOnlyList<string> rows)
        {
            Header = header;
            Rows = rows ?? throw new ArgumentNullException(nameof(rows));
        }

        public string Header { get; }
        public IReadOnlyList<string> Rows { get; }
    }
}
