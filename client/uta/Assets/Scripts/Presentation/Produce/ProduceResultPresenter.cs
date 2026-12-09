using System;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityScreenNavigator;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Common;
using VContainer;

namespace Uta.Client.Presentation.Produce
{
    [AssetAddress(nameof(ProduceResultPage))]
    public sealed class ProduceResultPresenter : IPresenter
    {
        private readonly IProduceResultView produceResultView;
        private readonly ProduceSessionState produceSessionState;
        private readonly ProduceResultDtoFactory produceResultDtoFactory;
        private readonly IProduceUseCase produceUseCase;
        private readonly ProduceFlow produceFlow;
        private readonly DialogOpener dialogOpener;
        private bool running;

        [Inject]
        public ProduceResultPresenter(ProduceResultPage produceResultPage, ProduceSessionState produceSessionState, ProduceResultDtoFactory produceResultDtoFactory,
            IProduceUseCase produceUseCase, ProduceFlow produceFlow, DialogOpener dialogOpener)
            : this((IProduceResultView)produceResultPage, produceSessionState, produceResultDtoFactory, produceUseCase, produceFlow, dialogOpener)
        {
        }

        public ProduceResultPresenter(IProduceResultView produceResultView, ProduceSessionState produceSessionState, ProduceResultDtoFactory produceResultDtoFactory,
            IProduceUseCase produceUseCase, ProduceFlow produceFlow, DialogOpener dialogOpener)
        {
            this.produceResultView = produceResultView;
            this.produceSessionState = produceSessionState;
            this.produceResultDtoFactory = produceResultDtoFactory;
            this.produceUseCase = produceUseCase;
            this.produceFlow = produceFlow;
            this.dialogOpener = dialogOpener;
        }

        public UniTask InitializeAsync()
        {
            produceResultView.HomeClicked += OnHomeClicked;
            produceResultView.Set(produceResultDtoFactory.Create(produceSessionState.Current));
            return UniTask.CompletedTask;
        }

        public void Dispose()
        {
            produceResultView.HomeClicked -= OnHomeClicked;
        }

        public async UniTask GoHomeAsync()
        {
            if (running)
            {
                return;
            }

            running = true;
            try
            {
                produceUseCase.ClearSession();
                await produceFlow.ExitToHomeAsync();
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

        private void OnHomeClicked()
        {
            GoHomeAsync().Forget();
        }
    }
}
