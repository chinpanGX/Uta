using System;
using UnityEngine;
using Uta.Client.Presentation.Common;

namespace Uta.Client.Presentation.Produce
{
    /// <summary>ドリンクの整理のモーダル（Prefab DrinkOrganizeModal のルート）。</summary>
    public sealed class DrinkOrganizeModal : ModalBase, IDrinkOrganizeView
    {
        [SerializeField] private RectTransform drinkList;
        [SerializeField] private SkillCardRowView drinkRowPrefab; // Parts/SkillCardRow.prefab のアセットの参照

        public event Action<int> DrinkClicked;

        public void Set(DrinkOrganizeViewDto dto)
        {
            if (dto == null)
            {
                throw new ArgumentNullException(nameof(dto));
            }

            UiObjects.ClearChildren(drinkList);
            for (var i = 0; i < dto.Drinks.Count; i++)
            {
                var row = UiObjects.AddRow(drinkRowPrefab, drinkList, "Drink" + i);
                row.Set(dto.Drinks[i]);
                row.SetInteractable(true);
                var index = i;
                row.Button.onClick.AddListener(() => DrinkClicked?.Invoke(index));
            }
        }
    }
}
