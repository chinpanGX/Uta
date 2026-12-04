using System;
using UnityEngine;
using Uta.Client.Presentation.Common;
using Uta.Client.Presentation.Common.Parts;

namespace Uta.Client.Presentation.Produce
{
    /// <summary>授業のページ（Prefab ClassPage のルート）。</summary>
    public sealed class ClassPage : PageBase, IClassView
    {
        [SerializeField] private HeaderView header;
        [SerializeField] private RectTransform optionList;
        [SerializeField] private ButtonView optionButtonPrefab; // Parts/Button.prefab のアセットの参照

        public event Action<int> OptionClicked;
        public event Action BackClicked;

        private void Awake()
        {
            header.BackButton.Button.onClick.AddListener(() => BackClicked?.Invoke());
        }

        public void Set(ClassViewDto dto)
        {
            if (dto == null)
            {
                throw new ArgumentNullException(nameof(dto));
            }

            header.SetTitle(dto.Header);
            UiObjects.ClearChildren(optionList);
            foreach (var o in dto.Options)
            {
                var button = UiObjects.AddRow(optionButtonPrefab, optionList, "Option" + o.Index);
                button.SetLabel(o.Label);
                button.SetInteractable(o.Enabled);
                var index = o.Index;
                button.Button.onClick.AddListener(() => OptionClicked?.Invoke(index));
            }
        }
    }
}
