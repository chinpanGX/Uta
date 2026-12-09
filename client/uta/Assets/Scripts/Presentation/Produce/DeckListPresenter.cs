using System;
using Cysharp.Threading.Tasks;
using UnityScreenNavigator;
using Uta.Client.Application.Produce;
using VContainer;

namespace Uta.Client.Presentation.Produce
{
    [AssetAddress(nameof(DeckListModal))]
    public sealed class DeckListPresenter : IPresenter
    {
        private readonly IDeckListView deckListView;
        private readonly ProduceSessionState produceSessionState;
        private readonly DeckListDtoFactory deckListDtoFactory;
        private readonly IScreenNavigator screenNavigator;
        private bool closed;
        private bool disposed;

        [Inject]
        public DeckListPresenter(DeckListModal deckListModal, ProduceSessionState produceSessionState, DeckListDtoFactory deckListDtoFactory, IScreenNavigator screenNavigator)
            : this((IDeckListView)deckListModal, produceSessionState, deckListDtoFactory, screenNavigator)
        {
        }

        public DeckListPresenter(IDeckListView deckListView, ProduceSessionState produceSessionState, DeckListDtoFactory deckListDtoFactory, IScreenNavigator screenNavigator)
        {
            this.deckListView = deckListView;
            this.produceSessionState = produceSessionState;
            this.deckListDtoFactory = deckListDtoFactory;
            this.screenNavigator = screenNavigator;
        }

        public UniTask InitializeAsync()
        {
            deckListView.CloseClicked += OnCloseClicked;
            deckListView.Set(deckListDtoFactory.Create(produceSessionState.Current));
            return UniTask.CompletedTask;
        }

        public void Dispose()
        {
            disposed = true;
            deckListView.CloseClicked -= OnCloseClicked;
        }

        public async UniTask CloseAsync()
        {
            if (closed || disposed)
            {
                return;
            }

            closed = true;
            await screenNavigator.PopModalAsync(this, playAnimation: false);
        }

        private void OnCloseClicked()
        {
            CloseAsync().Forget();
        }
    }
}
