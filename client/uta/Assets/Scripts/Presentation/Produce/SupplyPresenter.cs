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
        private readonly ProduceSessionState produceSessionState;
        private readonly DrinkDtoFactory drinkDtoFactory;
        private bool running;
        private bool disposed;

        [Inject]
        public SupplyPresenter(SupplyPage supplyPage, WeekSlotArgs weekSlotArgs, IProduceUseCase produceUseCase, ProduceFlow produceFlow, DialogOpener dialogOpener, IScreenNavigator screenNavigator, ProduceSessionState produceSessionState, DrinkDtoFactory drinkDtoFactory)
            : this((ISupplyView)supplyPage, weekSlotArgs, produceUseCase, produceFlow, dialogOpener, screenNavigator, produceSessionState, drinkDtoFactory)
        {
        }

        public SupplyPresenter(ISupplyView supplyView, WeekSlotArgs weekSlotArgs, IProduceUseCase produceUseCase, ProduceFlow produceFlow, DialogOpener dialogOpener, IScreenNavigator screenNavigator, ProduceSessionState produceSessionState, DrinkDtoFactory drinkDtoFactory)
        {
            this.supplyView = supplyView;
            this.weekSlotArgs = weekSlotArgs;
            this.produceUseCase = produceUseCase;
            this.produceFlow = produceFlow;
            this.dialogOpener = dialogOpener;
            this.screenNavigator = screenNavigator;
            this.produceSessionState = produceSessionState;
            this.drinkDtoFactory = drinkDtoFactory;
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
                var before = produceSessionState.Current;
                var kind = await produceUseCase.ChooseWeekActionAsync(weekSlotArgs.SlotIndex, -1, ParamKind.Nothing);
                if (disposed)
                {
                    return;
                }

                if (kind == ProduceStepResultKind.Succeeded)
                {
                    var text = drinkDtoFactory.GainedText(before, produceSessionState.Current);
                    if (text != "")
                    {
                        await dialogOpener.ShowInfoAsync(text);
                        if (disposed)
                        {
                            return;
                        }
                    }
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
