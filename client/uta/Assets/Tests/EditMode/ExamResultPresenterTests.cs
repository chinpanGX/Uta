using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Common;
using Uta.Client.Presentation.Produce;
using Uta.Shared.Domain.Produce;

namespace Uta.Client.Tests
{
    public sealed class ExamResultPresenterTests
    {
        private sealed class FakeExamResultView : IExamResultView
        {
            private readonly CallLog log;

            public FakeExamResultView(CallLog log)
            {
                this.log = log;
            }

            public event Action RetryClicked;
            public event Action NextClicked;

            public void Set(ExamResultViewDto dto)
            {
                log.Add("Set:" + dto.Title + "," + dto.Outcome + "," + (dto.RetryLabel ?? "") + "," + dto.NextLabel);
            }

            public void RaiseRetryClicked()
            {
                RetryClicked?.Invoke();
            }

            public void RaiseNextClicked()
            {
                NextClicked?.Invoke();
            }
        }

        private const string RetryConfirm = "Confirm:試験を最初からやり直します。体力・デッキ・ドリンクは試験の開始前に戻ります。よろしいですか？";
        private const string EndConfirm = "Confirm:プロデュースを終了します。評価と報酬を受け取ります。よろしいですか？";

        private CallLog log;
        private ProduceSessionState session;
        private FakeProduceUseCase produce;
        private FakeDialogOpener dialogs;
        private FakeProduceFlow flow;
        private FakeExamResultView view;

        [SetUp]
        public void SetUp()
        {
            log = new CallLog();
            session = new ProduceSessionState();
            produce = new FakeProduceUseCase(log, session);
            dialogs = new FakeDialogOpener(log);
            flow = new FakeProduceFlow(log);
            view = new FakeExamResultView(log);
        }

        private static ProduceStateResult State(ProducePhase phase = ProducePhase.ExamResult, bool passed = true, bool withResult = true)
        {
            var result = withResult ? new ProduceExamResult(ExamKind.Mid, 0, 1388, 2, new[] { 1440, 1170, 900 }, passed) : null;
            return LessonTestData.State(phase, examResult: result, examRetryLeft: 2);
        }

        private ExamResultPresenter CreatePresenter(ProduceStateResult state)
        {
            session.Set(state);
            return new ExamResultPresenter(view, session, new ExamResultDtoFactory(), LessonTestData.Items(), produce, flow, dialogs);
        }

        private List<string> After(int count)
        {
            return log.Entries.GetRange(count, log.Entries.Count - count);
        }

        private bool Has(string prefix)
        {
            return log.Entries.Exists(e => e.StartsWith(prefix));
        }

        [UnityTest]
        public IEnumerator Initialize_SetsDto() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(State());

            await presenter.InitializeAsync();

            Assert.AreEqual(new[] { "Set:中間試験 結果（1 回目）,合格！,再挑戦（残り 2）,次へ" }, log.Entries);
        });

        [UnityTest]
        public IEnumerator Retry_Confirmed_DecidesTrueThenHandlesStep() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(State());
            await presenter.InitializeAsync();
            var count = log.Entries.Count;

            await presenter.RetryAsync();

            Assert.AreEqual(new[] { RetryConfirm, "DecideExamRetry:True", "Flow.HandleStep:Succeeded" }, After(count));
        });

        [UnityTest]
        public IEnumerator Retry_Declined_DoesNothing() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(State());
            await presenter.InitializeAsync();
            dialogs.ConfirmResults.Enqueue(DialogResult.Negative);

            await presenter.RetryAsync();

            Assert.IsFalse(Has("DecideExamRetry:"));
        });

        [UnityTest]
        public IEnumerator Retry_NotAvailable_DoesNothing() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(State(ProducePhase.WeekSelect));
            await presenter.InitializeAsync();
            var count = log.Entries.Count;

            await presenter.RetryAsync();

            Assert.AreEqual(count, log.Entries.Count);
        });

        [UnityTest]
        public IEnumerator Next_RetryAvailablePassed_DecidesFalseWithoutConfirm() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(State());
            await presenter.InitializeAsync();
            var count = log.Entries.Count;

            await presenter.NextAsync();

            Assert.AreEqual(new[] { "DecideExamRetry:False", "Flow.HandleStep:Succeeded" }, After(count));
        });

        [UnityTest]
        public IEnumerator Next_RetryAvailableFailed_ConfirmsThenDecidesFalse() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(State(passed: false));
            await presenter.InitializeAsync();
            var count = log.Entries.Count;

            await presenter.NextAsync();

            Assert.AreEqual(new[] { EndConfirm, "DecideExamRetry:False", "Flow.HandleStep:Succeeded" }, After(count));
        });

        [UnityTest]
        public IEnumerator Next_RetryAvailableFailedDeclined_DoesNothing() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(State(passed: false));
            await presenter.InitializeAsync();
            dialogs.ConfirmResults.Enqueue(DialogResult.Negative);

            await presenter.NextAsync();

            Assert.IsFalse(Has("DecideExamRetry:"));
        });

        [UnityTest]
        public IEnumerator Next_NoRetry_MarksShownAndShowsCurrent() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(State(ProducePhase.WeekSelect));
            await presenter.InitializeAsync();
            var count = log.Entries.Count;

            await presenter.NextAsync();

            Assert.AreEqual(new[] { "MarkExamResultShown", "Flow.ShowCurrent" }, After(count));
            Assert.IsTrue(session.ExamResultShown);
            Assert.IsFalse(Has("DecideExamRetry:"));
        });

        private static ProduceStateResult StateWithItems(ProducePhase phase, params int[] produceItems)
        {
            var result = new ProduceExamResult(ExamKind.Mid, 0, 1388, 2, new[] { 1440, 1170, 900 }, true);
            return LessonTestData.State(phase, examResult: result, examRetryLeft: 2, produceItems: produceItems);
        }

        [UnityTest]
        public IEnumerator Next_DeclinesRetry_ShowsGainedItem() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(StateWithItems(ProducePhase.ExamResult, 1));
            await presenter.InitializeAsync();
            var count = log.Entries.Count;
            produce.StepResults.Enqueue(() =>
            {
                session.Set(StateWithItems(ProducePhase.WeekSelect, 1, 2));
                return UniTask.FromResult(ProduceStepResultKind.Succeeded);
            });

            await presenter.NextAsync();

            Assert.AreEqual(new[] { "DecideExamRetry:False", "Info:育成アイテム「常駐アイテム」を獲得\n常駐の説明", "Flow.HandleStep:Succeeded" }, After(count));
        });

        [UnityTest]
        public IEnumerator Next_NoRetry_ShowsGainedItem() => UniTask.ToCoroutine(async () =>
        {
            session.Set(StateWithItems(ProducePhase.Exam, 1));
            var presenter = CreatePresenter(StateWithItems(ProducePhase.WeekSelect, 1, 2));
            await presenter.InitializeAsync();
            var count = log.Entries.Count;

            await presenter.NextAsync();

            Assert.AreEqual(new[] { "MarkExamResultShown", "Info:育成アイテム「常駐アイテム」を獲得\n常駐の説明", "Flow.ShowCurrent" }, After(count));
        });

        [UnityTest]
        public IEnumerator Next_NoResult_MarksShownAndShowsCurrent() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(State(withResult: false));
            await presenter.InitializeAsync();
            Assert.AreEqual(new[] { "Set:試験結果,結果がありません。,,次へ" }, log.Entries);
            var count = log.Entries.Count;

            await presenter.NextAsync();

            Assert.AreEqual(new[] { "MarkExamResultShown", "Flow.ShowCurrent" }, After(count));
        });

        [UnityTest]
        public IEnumerator Retry_Exception_ShowsError() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(State());
            await presenter.InitializeAsync();
            var count = log.Entries.Count;
            produce.StepResults.Enqueue(() => throw new InvalidOperationException("FakeProduceUseCase: no state result"));
            LogAssert.Expect(LogType.Exception, new Regex("FakeProduceUseCase: no state result"));

            await presenter.RetryAsync();

            Assert.AreEqual(new[] { RetryConfirm, "DecideExamRetry:True", "Info:エラーが発生しました: FakeProduceUseCase: no state result" }, After(count));
        });

        [Test]
        public void Dispose_Unsubscribes()
        {
            var presenter = CreatePresenter(State());
            presenter.InitializeAsync();
            var count = log.Entries.Count;

            presenter.Dispose();
            view.RaiseNextClicked();

            Assert.AreEqual(count, log.Entries.Count);
        }
    }
}
