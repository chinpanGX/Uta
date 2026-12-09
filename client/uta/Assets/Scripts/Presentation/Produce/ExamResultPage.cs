using System;
using TMPro;
using UnityEngine;
using Uta.Client.Presentation.Common;
using Uta.Client.Presentation.Common.Parts;

namespace Uta.Client.Presentation.Produce
{
    /// <summary>試験結果のページ（Prefab ExamResultPage のルート）。</summary>
    public sealed class ExamResultPage : PageBase, IExamResultView
    {
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private RectTransform rankingContent; // 縦スクロールの Content
        [SerializeField] private ExamRankingRowView rankingRowPrefab; // Parts/ExamRankingRow.prefab
        [SerializeField] private TMP_Text outcomeText;
        [SerializeField] private ButtonView retryButton;
        [SerializeField] private ButtonView nextButton;

        public event Action RetryClicked;
        public event Action NextClicked;

        private void Awake()
        {
            retryButton.Button.onClick.AddListener(() => RetryClicked?.Invoke());
            nextButton.Button.onClick.AddListener(() => NextClicked?.Invoke());
        }

        public void Set(ExamResultViewDto dto)
        {
            if (dto == null)
            {
                throw new ArgumentNullException(nameof(dto));
            }

            titleText.text = dto.Title;
            UiObjects.ClearChildren(rankingContent);
            for (var i = 0; i < dto.Ranking.Count; i++)
            {
                UiObjects.AddRow(rankingRowPrefab, rankingContent, "Rank" + i).Set(dto.Ranking[i]);
            }

            outcomeText.text = dto.Outcome;
            retryButton.gameObject.SetActive(dto.RetryLabel != null);
            if (dto.RetryLabel != null)
            {
                retryButton.SetLabel(dto.RetryLabel);
            }

            nextButton.SetLabel(dto.NextLabel);
        }
    }
}
