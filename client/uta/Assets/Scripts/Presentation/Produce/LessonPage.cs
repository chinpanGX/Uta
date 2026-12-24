using System;
using TMPro;
using UnityEngine;
using Uta.Client.Presentation.Common;
using Uta.Client.Presentation.Common.Parts;

namespace Uta.Client.Presentation.Produce
{
    /// <summary>レッスン・試験のページ（Prefab LessonPage のルート）。</summary>
    public sealed class LessonPage : PageBase, ILessonView
    {
        [SerializeField] private HeaderView header; // titleText にレッスンの見出し
        [SerializeField] private TMP_Text turnText;
        [SerializeField] private ButtonView menuButton;
        [SerializeField] private TMP_Text progressText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text lastResultText;
        [SerializeField] private ButtonView pilesButton;
        [SerializeField] private ButtonView drinksButton;
        [SerializeField] private RectTransform handContent; // 縦スクロールの Content
        [SerializeField] private SkillCardRowView handRowPrefab; // Parts/SkillCardRow.prefab のアセットの参照
        [SerializeField] private ButtonView skipButton;

        public event Action<int> CardClicked;
        public event Action SkipClicked;
        public event Action MenuClicked;
        public event Action PilesClicked;
        public event Action DrinksClicked;

        private void Awake()
        {
            // header の BackButton は Prefab で非アクティブ。購読しない
            skipButton.Button.onClick.AddListener(() => SkipClicked?.Invoke());
            menuButton.Button.onClick.AddListener(() => MenuClicked?.Invoke());
            pilesButton.Button.onClick.AddListener(() => PilesClicked?.Invoke());
            drinksButton.Button.onClick.AddListener(() => DrinksClicked?.Invoke());
        }

        public void Set(LessonViewDto dto)
        {
            if (dto == null)
            {
                throw new ArgumentNullException(nameof(dto));
            }

            header.SetTitle(dto.Title);
            turnText.text = dto.TurnText;
            progressText.text = string.Join("\n", dto.ProgressLines);
            statusText.text = string.Join("\n", dto.StatusLines);
            pilesButton.SetLabel(dto.PilesLabel);
            drinksButton.SetLabel(dto.DrinksLabel);
            drinksButton.SetInteractable(dto.DrinksEnabled);
            UiObjects.ClearChildren(handContent);
            for (var i = 0; i < dto.Hand.Count; i++)
            {
                var h = dto.Hand[i];
                var row = UiObjects.AddRow(handRowPrefab, handContent, "Card" + i);
                row.Set(h.Card);
                row.SetInteractable(h.Enabled);
                var id = h.InstanceId;
                row.Button.onClick.AddListener(() => CardClicked?.Invoke(id));
            }
        }

        public void SetLastResult(string text)
        {
            lastResultText.text = text ?? "";
        }
    }
}
