using System;
using TMPro;
using UnityEngine;
using Uta.Client.Presentation.Common;
using Uta.Client.Presentation.Common.Parts;

namespace Uta.Client.Presentation.Produce
{
    /// <summary>プロデュースの最終評価のページ（Prefab ProduceResultPage のルート）。</summary>
    public sealed class ProduceResultPage : PageBase, IProduceResultView
    {
        [SerializeField] private TMP_Text rankText;
        [SerializeField] private TMP_Text linesText;
        [SerializeField] private ButtonView homeButton;

        public event Action HomeClicked;

        private void Awake()
        {
            homeButton.Button.onClick.AddListener(() => HomeClicked?.Invoke());
        }

        public void Set(ProduceResultViewDto dto)
        {
            if (dto == null)
            {
                throw new ArgumentNullException(nameof(dto));
            }

            rankText.text = dto.Rank;
            linesText.text = string.Join("\n", dto.Lines);
        }
    }
}
