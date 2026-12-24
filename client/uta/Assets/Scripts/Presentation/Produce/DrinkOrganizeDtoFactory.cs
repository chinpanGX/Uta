using System;
using System.Collections.Generic;
using Uta.Client.Application.Produce;

namespace Uta.Client.Presentation.Produce
{
    /// <summary>ドリンクの整理のモーダルの表示の値と文字を作る。状態を持たず、通信・遷移・View に触れない。</summary>
    public sealed class DrinkOrganizeDtoFactory
    {
        private readonly DrinkDtoFactory drinkDtoFactory;

        public DrinkOrganizeDtoFactory(DrinkDtoFactory drinkDtoFactory)
        {
            this.drinkDtoFactory = drinkDtoFactory;
        }

        /// <summary>持っているものを枠の順に、最後に 4 つ目を並べる。state が null なら ArgumentNullException。</summary>
        public DrinkOrganizeViewDto Create(ProduceStateResult state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            var drinks = new List<SkillCardRowViewDto>();
            foreach (var id in state.Drinks)
            {
                drinks.Add(drinkDtoFactory.Create(id));
            }

            if (state.PendingDrinkId != 0)
            {
                var row = drinkDtoFactory.Create(state.PendingDrinkId);
                drinks.Add(new SkillCardRowViewDto(row.Title + "（今回の獲得）", row.Costs, row.Description));
            }

            return new DrinkOrganizeViewDto(drinks);
        }

        /// <summary>row が null なら ArgumentNullException。</summary>
        public string DiscardConfirmText(SkillCardRowViewDto row)
        {
            if (row == null)
            {
                throw new ArgumentNullException(nameof(row));
            }

            return row.Title + " を捨てます。よろしいですか？";
        }
    }
}
