using System;
using UnityEngine;
using Uta.Client.Presentation.Common;
using Uta.Client.Presentation.Common.Parts;

namespace Uta.Client.Presentation.Produce
{
    /// <summary>支給のページ（Prefab SupplyPage のルート）。</summary>
    public sealed class SupplyPage : PageBase, ISupplyView
    {
        [SerializeField] private HeaderView header;
        [SerializeField] private ButtonView receiveButton;

        public event Action ReceiveClicked;
        public event Action BackClicked;

        private void Awake()
        {
            receiveButton.Button.onClick.AddListener(() => ReceiveClicked?.Invoke());
            header.BackButton.Button.onClick.AddListener(() => BackClicked?.Invoke());
        }
    }
}
