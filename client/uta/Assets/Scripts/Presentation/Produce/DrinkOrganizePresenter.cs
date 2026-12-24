using System;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityScreenNavigator;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Common;
using VContainer;

namespace Uta.Client.Presentation.Produce
{
    [AssetAddress(nameof(DrinkOrganizeModal))]
    public sealed class DrinkOrganizePresenter : IPresenter
    {
        private readonly IDrinkOrganizeView drinkOrganizeView;
        private readonly ProduceSessionState produceSessionState;
        private readonly DrinkOrganizeDtoFactory drinkOrganizeDtoFactory;
        private readonly IProduceUseCase produceUseCase;
        private readonly ProduceFlow produceFlow;
        private readonly DialogOpener dialogOpener;
        private DrinkOrganizeViewDto dto;
        private bool running;
        private bool disposed;

        [Inject]
        public DrinkOrganizePresenter(DrinkOrganizeModal drinkOrganizeModal, ProduceSessionState produceSessionState,
            DrinkOrganizeDtoFactory drinkOrganizeDtoFactory, IProduceUseCase produceUseCase, ProduceFlow produceFlow, DialogOpener dialogOpener)
            : this((IDrinkOrganizeView)drinkOrganizeModal, produceSessionState, drinkOrganizeDtoFactory, produceUseCase, produceFlow, dialogOpener)
        {
        }

        public DrinkOrganizePresenter(IDrinkOrganizeView drinkOrganizeView, ProduceSessionState produceSessionState,
            DrinkOrganizeDtoFactory drinkOrganizeDtoFactory, IProduceUseCase produceUseCase, ProduceFlow produceFlow, DialogOpener dialogOpener)
        {
            this.drinkOrganizeView = drinkOrganizeView;
            this.produceSessionState = produceSessionState;
            this.drinkOrganizeDtoFactory = drinkOrganizeDtoFactory;
            this.produceUseCase = produceUseCase;
            this.produceFlow = produceFlow;
            this.dialogOpener = dialogOpener;
        }

        public UniTask InitializeAsync()
        {
            drinkOrganizeView.DrinkClicked += OnDrinkClicked;
            dto = drinkOrganizeDtoFactory.Create(produceSessionState.Current);
            drinkOrganizeView.Set(dto);
            return UniTask.CompletedTask;
        }

        public void Dispose()
        {
            disposed = true;
            drinkOrganizeView.DrinkClicked -= OnDrinkClicked;
        }

        public async UniTask DiscardAsync(int slotIndex)
        {
            if (running)
            {
                return;
            }

            running = true;
            try
            {
                if (dto == null || slotIndex < 0 || slotIndex >= dto.Drinks.Count)
                {
                    return;
                }

                if (await dialogOpener.ConfirmAsync(drinkOrganizeDtoFactory.DiscardConfirmText(dto.Drinks[slotIndex])) != DialogResult.Positive)
                {
                    return;
                }

                if (disposed)
                {
                    return;
                }

                var kind = await produceUseCase.DiscardDrinkAsync(slotIndex);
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

        private void OnDrinkClicked(int slotIndex)
        {
            DiscardAsync(slotIndex).Forget();
        }
    }
}
