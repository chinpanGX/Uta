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
    [AssetAddress(nameof(ClassPage))]
    public sealed class ClassPresenter : IPresenter, IScreenWithArgs<WeekSlotArgs>
    {
        private readonly IClassView classView;
        private readonly WeekSlotArgs weekSlotArgs;
        private readonly ProduceSessionState produceSessionState;
        private readonly ClassDtoFactory classDtoFactory;
        private readonly IProduceUseCase produceUseCase;
        private readonly ProduceFlow produceFlow;
        private readonly DialogOpener dialogOpener;
        private readonly IScreenNavigator screenNavigator;
        private bool running;
        private bool disposed;

        [Inject]
        public ClassPresenter(ClassPage classPage, WeekSlotArgs weekSlotArgs, ProduceSessionState produceSessionState, ClassDtoFactory classDtoFactory,
            IProduceUseCase produceUseCase, ProduceFlow produceFlow, DialogOpener dialogOpener, IScreenNavigator screenNavigator)
            : this((IClassView)classPage, weekSlotArgs, produceSessionState, classDtoFactory, produceUseCase, produceFlow, dialogOpener, screenNavigator)
        {
        }

        public ClassPresenter(IClassView classView, WeekSlotArgs weekSlotArgs, ProduceSessionState produceSessionState, ClassDtoFactory classDtoFactory,
            IProduceUseCase produceUseCase, ProduceFlow produceFlow, DialogOpener dialogOpener, IScreenNavigator screenNavigator)
        {
            this.classView = classView;
            this.weekSlotArgs = weekSlotArgs;
            this.produceSessionState = produceSessionState;
            this.classDtoFactory = classDtoFactory;
            this.produceUseCase = produceUseCase;
            this.produceFlow = produceFlow;
            this.dialogOpener = dialogOpener;
            this.screenNavigator = screenNavigator;
        }

        public UniTask InitializeAsync()
        {
            classView.OptionClicked += OnOptionClicked;
            classView.BackClicked += OnBackClicked;
            classView.Set(classDtoFactory.Create(produceSessionState.Current));
            return UniTask.CompletedTask;
        }

        public void Dispose()
        {
            disposed = true;
            classView.OptionClicked -= OnOptionClicked;
            classView.BackClicked -= OnBackClicked;
        }

        public async UniTask ChooseOptionAsync(int index)
        {
            if (running)
            {
                return;
            }

            running = true;
            try
            {
                var state = produceSessionState.Current;
                ProduceClassOption option = null;
                if (state != null)
                {
                    foreach (var o in state.ClassOptions)
                    {
                        if (o.Index == index)
                        {
                            option = o;
                            break;
                        }
                    }
                }

                if (option == null || !option.Selectable)
                {
                    return;
                }

                if (await dialogOpener.ConfirmAsync(classDtoFactory.ConfirmText(option)) != DialogResult.Positive)
                {
                    return;
                }

                if (disposed)
                {
                    return;
                }

                var kind = await produceUseCase.ChooseWeekActionAsync(weekSlotArgs.SlotIndex, option.Index, ParamKind.Nothing);
                if (disposed)
                {
                    return;
                }

                if (kind == ProduceStepResultKind.Succeeded)
                {
                    var text = classDtoFactory.ChangeText(produceSessionState.Previous, produceSessionState.Current);
                    if (text != "")
                    {
                        await dialogOpener.ShowInfoAsync(text);
                        if (disposed)
                        {
                            return;
                        }
                    }
                }

                // このページは自分では閉じない。HandleStepAsync の ShowCurrentAsync が閉じる。以後は View・screenNavigator に触らない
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

        private void OnOptionClicked(int index)
        {
            ChooseOptionAsync(index).Forget();
        }

        private void OnBackClicked()
        {
            BackAsync().Forget();
        }
    }
}
