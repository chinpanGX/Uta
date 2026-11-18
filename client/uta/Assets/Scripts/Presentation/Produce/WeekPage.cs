using System;
using TMPro;
using UnityEngine;
using Uta.Client.Presentation.Common;
using Uta.Client.Presentation.Common.Parts;

namespace Uta.Client.Presentation.Produce
{
    /// <summary>週の行動選択のページ（Prefab WeekPage のルート）。</summary>
    public sealed class WeekPage : PageBase, IWeekView
    {
        [SerializeField] private HeaderView header; // titleText に週の文字
        [SerializeField] private ButtonView menuButton;
        [SerializeField] private TMP_Text nextExamText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private RectTransform actionList; // 行動のボタンを実行時に並べる親
        [SerializeField] private ButtonView actionButtonPrefab; // Parts/Button.prefab のアセットの参照

        public event Action<int> ActionClicked;
        public event Action MenuClicked;

        private void Awake()
        {
            // header の BackButton は Prefab で非アクティブ。購読しない
            menuButton.Button.onClick.AddListener(() => MenuClicked?.Invoke());
        }

        public void Set(WeekViewDto dto)
        {
            if (dto == null)
            {
                throw new ArgumentNullException(nameof(dto));
            }

            header.SetTitle(dto.WeekText);
            nextExamText.text = dto.NextExamText;
            statusText.text = string.Join("\n", dto.StatusLines);
            UiObjects.ClearChildren(actionList);
            foreach (var a in dto.Actions)
            {
                var button = UiObjects.AddRow(actionButtonPrefab, actionList, "Action" + a.SlotIndex);
                button.SetLabel(a.Label);
                button.SetInteractable(a.Enabled);
                var slot = a.SlotIndex;
                button.Button.onClick.AddListener(() => ActionClicked?.Invoke(slot));
            }
        }
    }
}
