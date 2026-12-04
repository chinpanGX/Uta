using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Produce;
using Uta.Shared.Domain.Lesson;
using Uta.Shared.Domain.Produce;

namespace Uta.Client.Tests
{
    public sealed class ClassPresenterTests
    {
        private sealed class FakeClassView : IClassView
        {
            private readonly CallLog log;

            public FakeClassView(CallLog log)
            {
                this.log = log;
            }

            public event Action<int> OptionClicked;
            public event Action BackClicked;

            public void Set(ClassViewDto dto)
            {
                var rows = new List<string>();
                foreach (var o in dto.Options)
                {
                    rows.Add(o.Index + "/" + o.Label + "/" + o.Enabled);
                }

                log.Add("Set:" + dto.Header + "|" + string.Join(",", rows));
            }

            public void RaiseOptionClicked(int index)
            {
                OptionClicked?.Invoke(index);
            }

            public void RaiseBackClicked()
            {
                BackClicked?.Invoke();
            }
        }

        private const string ConfirmEntry = "Confirm:体力 8: 歌唱 +40 / スキルカード 1 枚 を選びます。よろしいですか？";

        private CallLog log;
        private ProduceSessionState session;
        private FakeProduceUseCase produce;
        private FakeDialogOpener dialogs;
        private FakeScreenNavigator navigator;
        private FakeProduceFlow flow;
        private FakeClassView view;

        [SetUp]
        public void SetUp()
        {
            log = new CallLog();
            session = new ProduceSessionState();
            produce = new FakeProduceUseCase(log, session);
            dialogs = new FakeDialogOpener(log);
            navigator = new FakeScreenNavigator(log);
            flow = new FakeProduceFlow(log);
            view = new FakeClassView(log);
        }

        private static ProduceStateResult State(bool selectable = true)
        {
            return TestProduce.StateResult(classOptions: new List<ProduceClassOption>
            {
                new ProduceClassOption(0, 8, ParamKind.Singing, 40, true, selectable),
            });
        }

        private ClassPresenter CreatePresenter(ProduceStateResult state = null)
        {
            session.Set(state ?? State());
            return new ClassPresenter(view, new WeekSlotArgs(2), session, new ClassDtoFactory(), produce, flow, dialogs, navigator);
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
            var presenter = CreatePresenter();

            await presenter.InitializeAsync();

            Assert.AreEqual(new[] { "Set:授業　体力 30 / 30|0/体力 8: 歌唱 +40 / スキルカード 1 枚/True" }, log.Entries);
        });

        [UnityTest]
        public IEnumerator ChooseOption_Confirmed_ShowsChangeThenHandlesStepWithoutPop() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter();
            await presenter.InitializeAsync();
            var count = log.Entries.Count;
            produce.StepResults.Enqueue(() =>
            {
                session.Set(TestProduce.StateResult(ProducePhase.CardOffer, singing: 140, hp: 22));
                return UniTask.FromResult(ProduceStepResultKind.Succeeded);
            });

            await presenter.ChooseOptionAsync(0);

            Assert.AreEqual(new[] { ConfirmEntry, "ChooseWeekAction:2,0,Nothing", "Info:歌唱 +40\n体力 -8", "Flow.HandleStep:Succeeded" }, After(count));
            Assert.IsFalse(Has("PopPage:"));
        });

        [UnityTest]
        public IEnumerator ChooseOption_Rejected_HandlesStepAndStays() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter();
            await presenter.InitializeAsync();
            produce.StepResults.Enqueue(() => UniTask.FromResult(ProduceStepResultKind.Rejected));

            await presenter.ChooseOptionAsync(0);

            CollectionAssert.Contains(log.Entries, "Flow.HandleStep:Rejected");
            Assert.IsFalse(Has("Info:"));
            Assert.IsFalse(Has("PopPage:"));
        });

        [UnityTest]
        public IEnumerator ChooseOption_Recovered_NoChangeDialog() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter();
            await presenter.InitializeAsync();
            var count = log.Entries.Count;
            produce.StepResults.Enqueue(() =>
            {
                session.Set(TestProduce.StateResult(singing: 140));
                return UniTask.FromResult(ProduceStepResultKind.Recovered);
            });

            await presenter.ChooseOptionAsync(0);

            Assert.AreEqual(new[] { ConfirmEntry, "ChooseWeekAction:2,0,Nothing", "Flow.HandleStep:Recovered" }, After(count));
            Assert.IsFalse(Has("Info:"));
        });

        [UnityTest]
        public IEnumerator ChooseOption_Disabled_DoesNothing() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(State(selectable: false));
            await presenter.InitializeAsync();
            var count = log.Entries.Count;

            await presenter.ChooseOptionAsync(0);

            Assert.AreEqual(count, log.Entries.Count);
        });

        [UnityTest]
        public IEnumerator ChooseOption_Exception_ShowsError() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter();
            await presenter.InitializeAsync();
            var count = log.Entries.Count;
            produce.StepResults.Enqueue(() => throw new InvalidOperationException("FakeProduceUseCase: no state result"));
            LogAssert.Expect(LogType.Exception, new Regex("FakeProduceUseCase: no state result"));

            await presenter.ChooseOptionAsync(0);

            Assert.AreEqual(new[] { ConfirmEntry, "ChooseWeekAction:2,0,Nothing", "Info:エラーが発生しました: FakeProduceUseCase: no state result" }, After(count));
            Assert.IsFalse(Has("Flow.HandleStep:"));
            Assert.IsFalse(Has("PopPage:"));
        });

        [UnityTest]
        public IEnumerator Back_PopsSelf() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter();
            await presenter.InitializeAsync();
            var count = log.Entries.Count;

            await presenter.BackAsync();

            Assert.AreEqual(new[] { "PopPage:ClassPresenter" }, After(count));
        });
    }
}
