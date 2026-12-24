using System;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityScreenNavigator;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Common;
using VContainer;

namespace Uta.Client.Presentation.Produce
{
    [AssetAddress(nameof(ExamResultPage))]
    public sealed class ExamResultPresenter : IPresenter
    {
        private readonly IExamResultView examResultView;
        private readonly ProduceSessionState produceSessionState;
        private readonly ExamResultDtoFactory examResultDtoFactory;
        private readonly ProduceItemDtoFactory produceItemDtoFactory;
        private readonly IProduceUseCase produceUseCase;
        private readonly ProduceFlow produceFlow;
        private readonly DialogOpener dialogOpener;
        private ExamResultViewDto dto;
        private bool running;
        private bool disposed;

        [Inject]
        public ExamResultPresenter(ExamResultPage examResultPage, ProduceSessionState produceSessionState, ExamResultDtoFactory examResultDtoFactory, ProduceItemDtoFactory produceItemDtoFactory,
            IProduceUseCase produceUseCase, ProduceFlow produceFlow, DialogOpener dialogOpener)
            : this((IExamResultView)examResultPage, produceSessionState, examResultDtoFactory, produceItemDtoFactory, produceUseCase, produceFlow, dialogOpener)
        {
        }

        public ExamResultPresenter(IExamResultView examResultView, ProduceSessionState produceSessionState, ExamResultDtoFactory examResultDtoFactory, ProduceItemDtoFactory produceItemDtoFactory,
            IProduceUseCase produceUseCase, ProduceFlow produceFlow, DialogOpener dialogOpener)
        {
            this.examResultView = examResultView;
            this.produceSessionState = produceSessionState;
            this.examResultDtoFactory = examResultDtoFactory;
            this.produceItemDtoFactory = produceItemDtoFactory;
            this.produceUseCase = produceUseCase;
            this.produceFlow = produceFlow;
            this.dialogOpener = dialogOpener;
        }

        public UniTask InitializeAsync()
        {
            examResultView.RetryClicked += OnRetryClicked;
            examResultView.NextClicked += OnNextClicked;
            dto = examResultDtoFactory.Create(produceSessionState.Current);
            examResultView.Set(dto);
            return UniTask.CompletedTask;
        }

        public void Dispose()
        {
            disposed = true;
            examResultView.RetryClicked -= OnRetryClicked;
            examResultView.NextClicked -= OnNextClicked;
        }

        public async UniTask RetryAsync()
        {
            if (running)
            {
                return;
            }

            running = true;
            try
            {
                if (dto == null || !dto.RetryAvailable)
                {
                    return;
                }

                if (await dialogOpener.ConfirmAsync("試験を最初からやり直します。体力・デッキ・ドリンクは試験の開始前に戻ります。よろしいですか？") != DialogResult.Positive)
                {
                    return;
                }

                if (disposed)
                {
                    return;
                }

                var kind = await produceUseCase.DecideExamRetryAsync(true);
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

        public async UniTask NextAsync()
        {
            if (running)
            {
                return;
            }

            running = true;
            try
            {
                if (dto == null)
                {
                    return;
                }

                if (dto.RetryAvailable)
                {
                    if (!dto.Passed
                        && await dialogOpener.ConfirmAsync("プロデュースを終了します。評価と報酬を受け取ります。よろしいですか？") != DialogResult.Positive)
                    {
                        return;
                    }

                    if (disposed)
                    {
                        return;
                    }

                    var before = produceSessionState.Current;
                    var kind = await produceUseCase.DecideExamRetryAsync(false);
                    if (disposed)
                    {
                        return;
                    }

                    if (kind == ProduceStepResultKind.Succeeded && !await ShowGainedItemAsync(before))
                    {
                        return;
                    }

                    await produceFlow.HandleStepAsync(kind);
                }
                else
                {
                    produceUseCase.MarkExamResultShown();

                    // 再挑戦が残っていないときは、試験を終えた操作の応答に、もう入っている
                    if (!await ShowGainedItemAsync(produceSessionState.Previous))
                    {
                        return;
                    }

                    await produceFlow.ShowCurrentAsync();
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

        /// <summary>育成アイテムを得ていれば知らせる。待つ間に画面が閉じたら false。</summary>
        private async UniTask<bool> ShowGainedItemAsync(ProduceStateResult before)
        {
            var text = produceItemDtoFactory.GainedText(before, produceSessionState.Current);
            if (text != "")
            {
                await dialogOpener.ShowInfoAsync(text);
            }

            return !disposed;
        }

        private void OnRetryClicked()
        {
            RetryAsync().Forget();
        }

        private void OnNextClicked()
        {
            NextAsync().Forget();
        }
    }
}
