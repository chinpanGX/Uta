using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Common;
using Uta.Shared.Domain.Lesson;

namespace Uta.Client.Presentation.Produce
{
    /// <summary>ドリンク 1 つの表示の値と、入手の文を作る。状態を持たない。</summary>
    public sealed class DrinkDtoFactory
    {
        private readonly Uta.MasterData.MemoryDatabase memoryDatabase;

        public DrinkDtoFactory(Uta.MasterData.MemoryDatabase memoryDatabase)
        {
            this.memoryDatabase = memoryDatabase;
        }

        /// <summary>スキルカードの行と同じ形。コストの欄にはプランの名前を入れる。無い ID は KeyNotFoundException のまま。</summary>
        public SkillCardRowViewDto Create(int drinkId)
        {
            var drink = memoryDatabase.DrinkTable.FindByDrinkId(drinkId);
            return new SkillCardRowViewDto(drink.Name, DisplayText.PlanName((Plan)(int)drink.Plan), drink.Description);
        }

        /// <summary>1 回の操作で得たドリンクの文。得ていなければ ""。</summary>
        /// <param name="usedDrink">その操作でドリンクを使ったか。使って報酬で得ると、持っている数が変わらないため</param>
        public string GainedText(ProduceStateResult before, ProduceStateResult after, bool usedDrink = false)
        {
            if (before == null || after == null)
            {
                return "";
            }

            var id = after.PendingDrinkId;
            var kept = before.Drinks.Count - (usedDrink ? 1 : 0);
            if (id == 0 && after.Drinks.Count > kept)
            {
                id = after.Drinks[after.Drinks.Count - 1];
            }

            if (id == 0)
            {
                return "";
            }

            var row = Create(id);
            return "ドリンク「" + row.Title + "」を獲得\n" + row.Description;
        }
    }
}
