using System;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityScreenNavigator;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Common;
using Uta.Shared.Domain.Produce;
using VContainer;

namespace Uta.Client.Presentation.Produce
{
    [AssetAddress(nameof(LessonPage))]
    public sealed class LessonPresenter : IPresenter
    {
        private readonly ILessonView lessonView;
        private readonly ProduceSessionState produceSessionState;
        private readonly LessonDtoFactory lessonDtoFactory;
        private readonly IProduceUseCase produceUseCase;
        private readonly ProduceFlow produceFlow;
        private readonly ProduceMenu produceMenu;
        private readonly DialogOpener dialogOpener;
        private readonly IScreenNavigator screenNavigator;
        private LessonViewDto dto;
        private int? lessonStartHp;
        private bool running;
        private bool disposed;

        [Inject]
        public LessonPresenter(LessonPage lessonPage, ProduceSessionState produceSessionState, LessonDtoFactory lessonDtoFactory, IProduceUseCase produceUseCase,
            ProduceFlow produceFlow, ProduceMenu produceMenu, DialogOpener dialogOpener, IScreenNavigator screenNavigator)
            : this((ILessonView)lessonPage, produceSessionState, lessonDtoFactory, produceUseCase, produceFlow, produceMenu, dialogOpener, screenNavigator)
        {
        }

        public LessonPresenter(ILessonView lessonView, ProduceSessionState produceSessionState, LessonDtoFactory lessonDtoFactory, IProduceUseCase produceUseCase,
            ProduceFlow produceFlow, ProduceMenu produceMenu, DialogOpener dialogOpener, IScreenNavigator screenNavigator)
        {
            this.lessonView = lessonView;
            this.produceSessionState = produceSessionState;
            this.lessonDtoFactory = lessonDtoFactory;
            this.produceUseCase = produceUseCase;
            this.produceFlow = produceFlow;
            this.produceMenu = produceMenu;
            this.dialogOpener = dialogOpener;
            this.screenNavigator = screenNavigator;
        }

        public UniTask InitializeAsync()
        {
            lessonView.CardClicked += OnCardClicked;
            lessonView.SkipClicked += OnSkipClicked;
            lessonView.MenuClicked += OnMenuClicked;
            lessonView.PilesClicked += OnPilesClicked;
            lessonView.DrinksClicked += OnDrinksClicked;
            Refresh();
            lessonView.SetLastResult("");
            return UniTask.CompletedTask;
        }

        public void Dispose()
        {
            disposed = true;
            lessonView.CardClicked -= OnCardClicked;
            lessonView.SkipClicked -= OnSkipClicked;
            lessonView.MenuClicked -= OnMenuClicked;
            lessonView.PilesClicked -= OnPilesClicked;
            lessonView.DrinksClicked -= OnDrinksClicked;
        }

        public async UniTask UseCardAsync(int instanceId)
        {
            if (running)
            {
                return;
            }

            running = true;
            try
            {
                LessonHandRowViewDto row = null;
                if (dto != null)
                {
                    foreach (var h in dto.Hand)
                    {
                        if (h.InstanceId == instanceId)
                        {
                            row = h;
                            break;
                        }
                    }
                }

                if (row == null || !row.Enabled)
                {
                    return;
                }

                if (await dialogOpener.ConfirmAsync(lessonDtoFactory.UseConfirmText(row), "使用", "やめる") != DialogResult.Positive)
                {
                    return;
                }

                if (disposed)
                {
                    return;
                }

                await StepAsync(() => produceUseCase.UseCardAsync(instanceId), "そのカードは使えません。");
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

        public async UniTask SkipAsync()
        {
            if (running)
            {
                return;
            }

            running = true;
            try
            {
                await StepAsync(() => produceUseCase.SkipLessonTurnAsync(), "その操作はできません。");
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

        /// <summary>ドリンクを 1 つ選び、使うか捨てる。</summary>
        public async UniTask OpenDrinksAsync()
        {
            if (running)
            {
                return;
            }

            running = true;
            try
            {
                if (dto == null || !dto.DrinksEnabled)
                {
                    return;
                }

                var state = produceSessionState.Current;
                var labels = lessonDtoFactory.ChooseDrinkLabels(state);
                var slotIndex = await dialogOpener.ChooseAsync(lessonDtoFactory.ChooseDrinkText(state), labels);
                if (disposed || slotIndex < 0 || slotIndex >= state.Drinks.Count)
                {
                    return;
                }

                var name = labels[slotIndex];
                var choice = await dialogOpener.ChooseAsync("「" + name + "」をどうしますか？", new[] { "使う", "捨てる", "やめる" });
                if (disposed)
                {
                    return;
                }

                if (choice == 0)
                {
                    await StepAsync(() => produceUseCase.UseDrinkAsync(slotIndex), "そのドリンクは使えません。", "「" + name + "」を使用", true);
                }
                else if (choice == 1)
                {
                    if (await dialogOpener.ConfirmAsync(name + " を捨てます。よろしいですか？") != DialogResult.Positive || disposed)
                    {
                        return;
                    }

                    await StepAsync(() => produceUseCase.DiscardDrinkAsync(slotIndex), "その操作はできません。", "「" + name + "」を捨てた");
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

        public async UniTask OpenPilesAsync()
        {
            if (running)
            {
                return;
            }

            running = true;
            try
            {
                // 閉じるのを待たない。モーダルが自分で閉じる
                await screenNavigator.PushModalAsync<DeckListPresenter>(playAnimation: false);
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
            if (state == null || state.Lesson == null)
            {
                return;
            }

            if (lessonStartHp == null && state.Lesson.Turn <= 1)
            {
                lessonStartHp = state.Hp;
            }

            dto = lessonDtoFactory.Create(state);
            lessonView.Set(dto);
        }

        /// <param name="action">「直前の結果」の先頭に出す文。無ければ ""</param>
        private async UniTask StepAsync(Func<UniTask<ProduceStepResultKind>> operation, string rejectedText, string action = "", bool usedDrink = false)
        {
            var before = produceSessionState.Current;
            if (before == null || before.Lesson == null)
            {
                return;
            }

            var wasExam = before.Lesson.IsExam;
            var kind = await operation();
            if (disposed)
            {
                return;
            }

            var after = produceSessionState.Current;
            var stillHere = after != null
                && (after.Phase == ProducePhase.Lesson || after.Phase == ProducePhase.Exam)
                && after.ExamResult == null
                && after.Lesson != null;

            if (kind == ProduceStepResultKind.Rejected)
            {
                await dialogOpener.ShowInfoAsync(rejectedText);
                if (disposed)
                {
                    return;
                }

                Refresh();
                return;
            }

            if (kind == ProduceStepResultKind.Failed)
            {
                return;
            }

            if (kind == ProduceStepResultKind.Succeeded && after != null && !wasExam && (after.Lesson == null || after.Lesson.IsExam))
            {
                var text = lessonDtoFactory.LessonEndText(before, after, lessonStartHp, usedDrink);
                lessonStartHp = null;
                await dialogOpener.ShowInfoAsync(text);
                if (disposed)
                {
                    return;
                }

                if (stillHere)
                {
                    Refresh();
                    lessonView.SetLastResult("");
                }
                else
                {
                    await produceFlow.HandleStepAsync(kind);
                }

                return;
            }

            if (stillHere && kind == ProduceStepResultKind.Succeeded)
            {
                Refresh();
                lessonView.SetLastResult(lessonDtoFactory.StepResultText(before, after, action));
                return;
            }

            if (stillHere && kind == ProduceStepResultKind.Recovered)
            {
                Refresh();
                lessonView.SetLastResult("");
                return;
            }

            await produceFlow.HandleStepAsync(kind);
        }

        private void OnCardClicked(int instanceId)
        {
            UseCardAsync(instanceId).Forget();
        }

        private void OnSkipClicked()
        {
            SkipAsync().Forget();
        }

        private void OnMenuClicked()
        {
            OpenMenuAsync().Forget();
        }

        private void OnPilesClicked()
        {
            OpenPilesAsync().Forget();
        }

        private void OnDrinksClicked()
        {
            OpenDrinksAsync().Forget();
        }
    }
}
