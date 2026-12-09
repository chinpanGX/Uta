using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Uta.Client.Presentation.Common;

namespace Uta.Client.Presentation.Produce
{
    /// <summary>試験結果の順位表の行（Prefab ExamRankingRow のルート）。</summary>
    [DisallowMultipleComponent]
    public sealed class ExamRankingRowView : MonoBehaviour
    {
        [SerializeField] private Image background;
        [SerializeField] private TMP_Text text;

        public void Set(ExamRankingRowViewDto dto)
        {
            if (dto == null)
            {
                throw new ArgumentNullException(nameof(dto));
            }

            text.text = dto.Text ?? "";
            text.color = dto.IsPlayer ? UiTheme.Accent : UiTheme.Text;
        }
    }
}
