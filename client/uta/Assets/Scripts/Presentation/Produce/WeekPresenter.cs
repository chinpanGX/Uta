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
    [AssetAddress(nameof(WeekPage))]
    public sealed class WeekPresenter : IPresenter
    {
        private readonly IWeekView weekView;
        private readonly ProduceSessionState produceSessionState;
        private readonly WeekDtoFactory weekDtoFactory;
        private readonly IProduceUseCase produceUseCase;
        private readonly ProduceFlow produceFlow;
        private readonly ProduceMenu produceMenu;
        private readonly DialogOpener dialogOpener;
        private readonly IScreenNavigator screenNavigator;
        private bool running;
        private bool disposed;

        [Inject]
        public WeekPresenter(WeekPage weekPage, ProduceSessionState produceSessionState, WeekDtoFactory weekDtoFactory, IProduceUseCase produceUseCase,
            ProduceFlow produceFlow, ProduceMenu produceMenu, DialogOpener dialogOpener, IScreenNavigator screenNavigator)
            : this((IWeekView)weekPage, produceSessionState, weekDtoFactory, produceUseCase, produceFlow, produceMenu, dialogOpener, screenNavigator)
        {
        }

        public WeekPresenter(IWeekView weekView, ProduceSessionState produceSessionState, WeekDtoFactory weekDtoFactory, IProduceUseCase produceUseCase,
            ProduceFlow produceFlow, ProduceMenu produceMenu, DialogOpener dialogOpener, IScreenNavigator screenNavigator)
        {
            this.weekView = weekView;
            this.produceSessionState = produceSessionState;
            this.weekDtoFactory = weekDtoFactory;
            this.produceUseCase = produceUseCase;
            this.produceFlow = produceFlow;
            this.produceMenu = produceMenu;
            this.dialogOpener = dialogOpener;
            this.screenNavigator = screenNavigator;
        }

        public UniTask InitializeAsync()
        {
            weekView.ActionClicked += OnActionClicked;
            weekView.MenuClicked += OnMenuClicked;
            Refresh();
            return UniTask.CompletedTask;
        }

        public void DidPopEnter()
        {
            Refresh();
        }

        public void Dispose()
        {
            disposed = true;
            weekView.ActionClicked -= OnActionClicked;
            weekView.MenuClicked -= OnMenuClicked;
        }

        public async UniTask ChooseActionAsync(int slotIndex)
        {
            if (running)
            {
                return;
            }

            running = true;
            try
            {
                var state = produceSessionState.Current;
                ProduceWeekAction action = null;
                if (state != null)
                {
                    foreach (var a in state.WeekActions)
                    {
                        if (a.SlotIndex == slotIndex)
                        {
                            action = a;
                            break;
                        }
                    }
                }

                if (action == null || !action.Selectable)
                {
                    return;
                }

                switch (action.Kind)
                {
                    case WeekChoiceKind.Lesson:
                    {
                        var i = await dialogOpener.ChooseAsync("どのレッスンにしますか？", new[] { "歌唱", "律動", "表現", "やめる" });
                        if (disposed || i < 0 || i > 2)
                        {
                            return;
                        }

                        var param = i == 0 ? ParamKind.Singing : i == 1 ? ParamKind.Rhythm : ParamKind.Expression;
                        var kind = await produceUseCase.ChooseWeekActionAsync(slotIndex, -1, param);
                        if (disposed)
                        {
                            return;
                        }

                        await produceFlow.HandleStepAsync(kind);
                        break;
                    }
                    case WeekChoiceKind.Class:
                        await screenNavigator.PushPageAsync<ClassPresenter, WeekSlotArgs>(new WeekSlotArgs(slotIndex), playAnimation: false);
                        break;
                    case WeekChoiceKind.Supply:
                        await screenNavigator.PushPageAsync<SupplyPresenter, WeekSlotArgs>(new WeekSlotArgs(slotIndex), playAnimation: false);
                        break;
                    case WeekChoiceKind.Rest:
                    {
                        if (await dialogOpener.ConfirmAsync("休みます。よろしいですか？") != DialogResult.Positive)
                        {
                            return;
                        }

                        if (disposed)
                        {
                            return;
                        }

                        var kind = await produceUseCase.ChooseWeekActionAsync(slotIndex, -1, ParamKind.Nothing);
                        if (disposed)
                        {
                            return;
                        }

                        if (kind == ProduceStepResultKind.Succeeded)
                        {
                            var text = weekDtoFactory.ChangeText(produceSessionState.Previous, produceSessionState.Current);
                            if (text != "")
                            {
                                await dialogOpener.ShowInfoAsync(text);
                                if (disposed)
                                {
                                    return;
                                }
                            }
                        }

                        // 以後は View・screenNavigator に触らない（自分のページが閉じられる）
                        await produceFlow.HandleStepAsync(kind);
                        break;
                    }
                }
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

        public async UniTask OpenMenuAsync()
        {
            if (running)
            {
                return;
            }

            running = true;
            try
            {
                await produceMenu.ShowAsync();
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

        private void Refresh()
        {
            var state = produceSessionState.Current;
            if (state == null)
            {
                return;
            }

            weekView.Set(weekDtoFactory.Create(state));
        }

        private void OnActionClicked(int slotIndex)
        {
            ChooseActionAsync(slotIndex).Forget();
        }

        private void OnMenuClicked()
        {
            OpenMenuAsync().Forget();
        }
    }
}
