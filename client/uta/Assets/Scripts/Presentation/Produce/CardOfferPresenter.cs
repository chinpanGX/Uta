using System;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityScreenNavigator;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Common;
using VContainer;

namespace Uta.Client.Presentation.Produce
{
    [AssetAddress(nameof(CardOfferModal))]
    public sealed class CardOfferPresenter : IPresenter
    {
        private readonly ICardOfferView cardOfferView;
        private readonly ProduceSessionState produceSessionState;
        private readonly CardOfferDtoFactory cardOfferDtoFactory;
        private readonly IProduceUseCase produceUseCase;
        private readonly ProduceFlow produceFlow;
        private readonly DialogOpener dialogOpener;
        private CardOfferViewDto dto;
        private bool running;
        private bool disposed;

        [Inject]
        public CardOfferPresenter(CardOfferModal cardOfferModal, ProduceSessionState produceSessionState, CardOfferDtoFactory cardOfferDtoFactory,
            IProduceUseCase produceUseCase, ProduceFlow produceFlow, DialogOpener dialogOpener)
            : this((ICardOfferView)cardOfferModal, produceSessionState, cardOfferDtoFactory, produceUseCase, produceFlow, dialogOpener)
        {
        }

        public CardOfferPresenter(ICardOfferView cardOfferView, ProduceSessionState produceSessionState, CardOfferDtoFactory cardOfferDtoFactory,
            IProduceUseCase produceUseCase, ProduceFlow produceFlow, DialogOpener dialogOpener)
        {
            this.cardOfferView = cardOfferView;
            this.produceSessionState = produceSessionState;
            this.cardOfferDtoFactory = cardOfferDtoFactory;
            this.produceUseCase = produceUseCase;
            this.produceFlow = produceFlow;
            this.dialogOpener = dialogOpener;
        }

        public UniTask InitializeAsync()
        {
            cardOfferView.CardClicked += OnCardClicked;
            cardOfferView.DeclineClicked += OnDeclineClicked;
            dto = cardOfferDtoFactory.Create(produceSessionState.Current);
            cardOfferView.Set(dto);
            return UniTask.CompletedTask;
        }

        public void Dispose()
        {
            disposed = true;
            cardOfferView.CardClicked -= OnCardClicked;
            cardOfferView.DeclineClicked -= OnDeclineClicked;
        }

        public async UniTask PickAsync(int index)
        {
            if (running)
            {
                return;
            }

            running = true;
            try
            {
                if (dto == null || index < 0 || index >= dto.Cards.Count)
                {
                    return;
                }

                if (await dialogOpener.ConfirmAsync(cardOfferDtoFactory.PickConfirmText(dto.Cards[index])) != DialogResult.Positive)
                {
                    return;
                }

                if (disposed)
                {
                    return;
                }

                var kind = await produceUseCase.PickCardOfferAsync(index);
                if (disposed)
                {
                    return;
                }

                // モーダルは自分では閉じない（ShowCurrentAsync が閉じる）。以後は View に触らない
                await produceFlow.HandleStepAsync(kind);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                await dialogOpener.ShowInfoAsync("エラーが発生しました: " + e.Message);
            }
            finally
            {
                running = false;
            }
        }

        public async UniTask DeclineAsync()
        {
            if (running)
            {
                return;
            }

            running = true;
            try
            {
                if (await dialogOpener.ConfirmAsync("スキルカードを受け取りません。よろしいですか？") != DialogResult.Positive)
                {
                    return;
                }

                if (disposed)
                {
                    return;
                }

                var kind = await produceUseCase.DeclineCardOfferAsync();
                if (disposed)
                {
                    return;
                }

                await produceFlow.HandleStepAsync(kind);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                await dialogOpener.ShowInfoAsync("エラーが発生しました: " + e.Message);
            }
            finally
            {
                running = false;
            }
        }

        private void OnCardClicked(int index)
        {
            PickAsync(index).Forget();
        }

        private void OnDeclineClicked()
        {
            DeclineAsync().Forget();
        }
    }
}
