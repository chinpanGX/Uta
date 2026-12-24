using System;

namespace Uta.Client.Presentation.Produce
{
    public interface IDrinkOrganizeView
    {
        void Set(DrinkOrganizeViewDto dto);
        event Action<int> DrinkClicked; // 枠番号
    }
}
