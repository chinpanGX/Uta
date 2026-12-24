using System;
using System.Collections.Generic;

namespace Uta.Client.Presentation.Produce
{
    /// <summary>ドリンクの整理のモーダルの表示の値。Drinks の添字が、捨てるときに送る枠番号。</summary>
    public sealed class DrinkOrganizeViewDto
    {
        public DrinkOrganizeViewDto(IReadOnlyList<SkillCardRowViewDto> drinks)
        {
            Drinks = drinks ?? throw new ArgumentNullException(nameof(drinks));
        }

        public IReadOnlyList<SkillCardRowViewDto> Drinks { get; }
    }
}
