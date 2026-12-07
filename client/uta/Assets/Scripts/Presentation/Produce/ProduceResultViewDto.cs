using System;
using System.Collections.Generic;

namespace Uta.Client.Presentation.Produce
{
    /// <summary>プロデュース結果のページの表示の値。</summary>
    public sealed class ProduceResultViewDto
    {
        public ProduceResultViewDto(string rank, IReadOnlyList<string> lines)
        {
            Rank = rank;
            Lines = lines ?? throw new ArgumentNullException(nameof(lines));
        }

        public string Rank { get; }
        public IReadOnlyList<string> Lines { get; }
    }
}
