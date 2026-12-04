using System;
using System.Collections;
using System.Text.RegularExpressions;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Produce;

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
        private FakeProduceUseCase produce;
        private FakeDialogOpener dialogs;
        private FakeScreenNavigator navigator;
        private FakeProduceFlow flow;

        [SetUp]
        public void SetUp()
        {
            log = new CallLog();
            produce = new FakeProduceUseCase(log, new ProduceSessionState());
            dialogs = new FakeDialogOpener(log);
            navigator = new FakeScreenNavigator(log);
            flow = new FakeProduceFlow(log);
        }

        private SupplyPresenter CreatePresenter()
        {
            return new SupplyPresenter(new FakeSupplyView(), new WeekSlotArgs(3), produce, flow, dialogs, navigator);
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
