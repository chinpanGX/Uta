using System;
using System.Collections;
using System.Text.RegularExpressions;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Produce;
using Uta.Shared.Domain.Produce;

namespace Uta.Client.Tests
{
    public sealed class SupplyPresenterTests
    {
        private sealed class FakeSupplyView : ISupplyView
        {
            public event Action ReceiveClicked;
            public event Action BackClicked;

            public void RaiseReceiveClicked()
            {
                ReceiveClicked?.Invoke();
            }

            public void RaiseBackClicked()
            {
                BackClicked?.Invoke();
            }
        }

        private CallLog log;
        private ProduceSessionState session;
        private FakeProduceUseCase produce;
        private FakeDialogOpener dialogs;
        private FakeScreenNavigator navigator;
        private FakeProduceFlow flow;

        [SetUp]
        public void SetUp()
        {
            log = new CallLog();
            session = new ProduceSessionState();
            produce = new FakeProduceUseCase(log, session);
            dialogs = new FakeDialogOpener(log);
            navigator = new FakeScreenNavigator(log);
            flow = new FakeProduceFlow(log);
        }

        private SupplyPresenter CreatePresenter()
        {
            return new SupplyPresenter(new FakeSupplyView(), new WeekSlotArgs(3), produce, flow, dialogs, navigator, session, LessonTestData.Drinks());
        }

        private bool Has(string prefix)
        {
            return log.Entries.Exists(e => e.StartsWith(prefix));
        }

        [UnityTest]
        public IEnumerator Receive_CallsActionAndHandlesStep() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter();
            await presenter.InitializeAsync();

            await presenter.ReceiveAsync();

            Assert.AreEqual(new[] { "ChooseWeekAction:3,-1,Nothing", "Flow.HandleStep:Succeeded" }, log.Entries);
            Assert.IsFalse(Has("PopPage:"));
        });

        private void EnqueueDrinkGained(ProduceStepResultKind kind)
        {
            session.Set(LessonTestData.State(ProducePhase.WeekSelect));
            produce.StepResults.Enqueue(() =>
            {
                session.Set(LessonTestData.State(ProducePhase.WeekSelect, drinks: new[] { 1 }));
                return UniTask.FromResult(kind);
            });
        }

        [UnityTest]
        public IEnumerator Receive_DrinkGained_ShowsInfoThenHandlesStep() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter();
            await presenter.InitializeAsync();
            EnqueueDrinkGained(ProduceStepResultKind.Succeeded);

            await presenter.ReceiveAsync();

            Assert.AreEqual(new[] { "ChooseWeekAction:3,-1,Nothing", "Info:ドリンク「テストドリンク」を獲得\nドリンクの説明", "Flow.HandleStep:Succeeded" }, log.Entries);
        });

        [UnityTest]
        public IEnumerator Receive_Recovered_DoesNotShowDrink() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter();
            await presenter.InitializeAsync();
            EnqueueDrinkGained(ProduceStepResultKind.Recovered);

            await presenter.ReceiveAsync();

            Assert.IsFalse(Has("Info:"));
        });

        [UnityTest]
        public IEnumerator Receive_Exception_ShowsError() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter();
            await presenter.InitializeAsync();
            produce.StepResults.Enqueue(() => throw new InvalidOperationException("FakeProduceUseCase: no state result"));
            LogAssert.Expect(LogType.Exception, new Regex("FakeProduceUseCase: no state result"));

            await presenter.ReceiveAsync();

            Assert.AreEqual(new[] { "ChooseWeekAction:3,-1,Nothing", "Info:エラーが発生しました: FakeProduceUseCase: no state result" }, log.Entries);
            Assert.IsFalse(Has("Flow.HandleStep:"));
        });

        [UnityTest]
        public IEnumerator Back_PopsSelf() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter();
            await presenter.InitializeAsync();

            await presenter.BackAsync();

            Assert.AreEqual(new[] { "PopPage:SupplyPresenter" }, log.Entries);
        });
    }
}
