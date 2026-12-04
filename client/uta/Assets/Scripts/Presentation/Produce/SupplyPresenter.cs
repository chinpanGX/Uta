using System;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityScreenNavigator;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Common;
using Uta.Shared.Domain.Lesson;
using Uta.Shared.Domain.Produce;
using VContainer;

namespace Uta.Client.Presentation.Produce
{
    [AssetAddress(nameof(SupplyPage))]
    public sealed class SupplyPresenter : IPresenter, IScreenWithArgs<WeekSlotArgs>
    {
        private readonly ISupplyView supplyView;
        private readonly WeekSlotArgs weekSlotArgs;
        private readonly IProduceUseCase produceUseCase;
        private readonly ProduceFlow produceFlow;
        private readonly DialogOpener dialogOpener;
        private readonly IScreenNavigator screenNavigator;
        private bool running;
        private bool disposed;

        [Inject]
        public SupplyPresenter(SupplyPage supplyPage, WeekSlotArgs weekSlotArgs, IProduceUseCase produceUseCase, ProduceFlow produceFlow, DialogOpener dialogOpener, IScreenNavigator screenNavigator)
            : this((ISupplyView)supplyPage, weekSlotArgs, produceUseCase, produceFlow, dialogOpener, screenNavigator)
        {
        }

        public SupplyPresenter(ISupplyView supplyView, WeekSlotArgs weekSlotArgs, IProduceUseCase produceUseCase, ProduceFlow produceFlow, DialogOpener dialogOpener, IScreenNavigator screenNavigator)
        {
            this.supplyView = supplyView;
            this.weekSlotArgs = weekSlotArgs;
            this.produceUseCase = produceUseCase;
            this.produceFlow = produceFlow;
            this.dialogOpener = dialogOpener;
            this.screenNavigator = screenNavigator;
        }

        public UniTask InitializeAsync()
        {
            supplyView.ReceiveClicked += OnReceiveClicked;
            supplyView.BackClicked += OnBackClicked;
            return UniTask.CompletedTask;
        }

        public void Dispose()
        {
            disposed = true;
            supplyView.ReceiveClicked -= OnReceiveClicked;
            supplyView.BackClicked -= OnBackClicked;
        }

        public async UniTask ReceiveAsync()
        {
            if (running)
            {
                return;
            }

            running = true;
            try
            {
                var kind = await produceUseCase.ChooseWeekActionAsync(weekSlotArgs.SlotIndex, -1, ParamKind.Nothing);
                if (disposed)
                {
                    return;
                }

                // このページは自分では閉じない。以後は View・screenNavigator に触らない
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

        public async UniTask BackAsync()
        {
            if (running)
            {
                return;
            }

            running = true;
            try
            {
                await screenNavigator.PopPageAsync(this, playAnimation: false);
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

        private void OnReceiveClicked()
        {
            ReceiveAsync().Forget();
        }

        private void OnBackClicked()
        {
            BackAsync().Forget();
        }
    }
}
