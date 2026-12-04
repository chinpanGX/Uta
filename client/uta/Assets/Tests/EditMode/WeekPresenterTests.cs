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
    public sealed class WeekPresenterTests
    {
        private sealed class FakeWeekView : IWeekView
        {
            private readonly CallLog log;

            public FakeWeekView(CallLog log)
            {
                this.log = log;
            }

            public event Action<int> ActionClicked;
            public event Action MenuClicked;

            public void Set(WeekViewDto dto)
            {
                var rows = new List<string>();
                foreach (var a in dto.Actions)
                {
                    rows.Add(a.SlotIndex + "/" + a.Label + "/" + a.Enabled);
                }

                log.Add("Set:" + dto.WeekText + "," + dto.NextExamText + "|" + string.Join(",", dto.StatusLines) + "|" + string.Join(",", rows));
            }

            public void RaiseActionClicked(int slotIndex)
            {
                ActionClicked?.Invoke(slotIndex);
            }

            public void RaiseMenuClicked()
            {
                MenuClicked?.Invoke();
            }
        }

        private sealed class FakeProduceMenu : ProduceMenu
        {
            private readonly CallLog log;

            public FakeProduceMenu(CallLog log) : base(null, null, null)
            {
                this.log = log;
            }

            public override UniTask ShowAsync()
            {
                log.Add("Menu.Show");
                return UniTask.CompletedTask;
            }
        }

        private const string ErrorInfo = "Info:エラーが発生しました: FakeProduceUseCase: no state result";

        private CallLog log;
        private ProduceSessionState session;
        private FakeProduceUseCase produce;
        private FakeDialogOpener dialogs;
        private FakeScreenNavigator navigator;
        private FakeProduceFlow flow;
        private FakeWeekView view;
        private WeekDtoFactory factory;

        [SetUp]
        public void SetUp()
        {
            log = new CallLog();
            session = new ProduceSessionState();
            produce = new FakeProduceUseCase(log, session);
            dialogs = new FakeDialogOpener(log);
            navigator = new FakeScreenNavigator(log);
            flow = new FakeProduceFlow(log);
            view = new FakeWeekView(log);
            var db = TestMasterData.Build(b =>
            {
                b.Append(new[]
                {
                    new Uta.MasterData.Scenario { ScenarioId = 1, Name = "テスト", Difficulty = Uta.MasterData.Difficulty.Beginner, WeekCount = 3, ParamCap = 1000, RetryCount = 1 },
                });
                b.Append(new[]
                {
                    new Uta.MasterData.ScenarioWeek { ScenarioId = 1, Week = 1, Kind = Uta.MasterData.WeekKind.Action },
                    new Uta.MasterData.ScenarioWeek { ScenarioId = 1, Week = 2, Kind = Uta.MasterData.WeekKind.Finishing, TurnsSense = 1, TurnsLogic = 1, ClearTarget = 1, PerfectTarget = 1 },
                    new Uta.MasterData.ScenarioWeek { ScenarioId = 1, Week = 3, Kind = Uta.MasterData.WeekKind.FinalExam, RivalBaseScore = 1 },
                });
            });
            factory = new WeekDtoFactory(db);
        }

        private WeekPresenter CreatePresenter(int slot, WeekChoiceKind kind, bool selectable = true, int hp = 30)
        {
            session.Set(TestProduce.StateResult(hp: hp, weekActions: new[] { new ProduceWeekAction(slot, kind, selectable) }));
            return new WeekPresenter(view, session, factory, produce, flow, new FakeProduceMenu(log), dialogs, navigator);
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
            var presenter = CreatePresenter(0, WeekChoiceKind.Lesson);

            await presenter.InitializeAsync();

            Assert.AreEqual(
                new[] { "Set:週 1 / 3,最終試験まで 2 週|歌唱 100 / 1000,律動 100 / 1000,表現 100 / 1000,体力 30 / 30,再挑戦 残り 1|0/レッスン/True" },
                log.Entries);
        });

        [UnityTest]
        public IEnumerator ChooseAction_Lesson_ChoosesParamAndHandlesStep() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(1, WeekChoiceKind.Lesson);
            await presenter.InitializeAsync();
            var count = log.Entries.Count;
            dialogs.ChooseResults.Enqueue(1);

            await presenter.ChooseActionAsync(1);

            Assert.AreEqual(
                new[] { "Choose:どのレッスンにしますか？:歌唱/律動/表現/やめる", "ChooseWeekAction:1,-1,Rhythm", "Flow.HandleStep:Succeeded" },
                After(count));
        });

        [UnityTest]
        public IEnumerator ChooseAction_LessonCancel_DoesNothing() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(1, WeekChoiceKind.Lesson);
            await presenter.InitializeAsync();
            dialogs.ChooseResults.Enqueue(3);

            await presenter.ChooseActionAsync(1);

            Assert.IsFalse(Has("ChooseWeekAction:"));
            Assert.IsFalse(Has("Flow.HandleStep:"));
        });

        [UnityTest]
        public IEnumerator ChooseAction_Class_PushesClassWithSlot() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(2, WeekChoiceKind.Class);
            await presenter.InitializeAsync();
            var count = log.Entries.Count;

            await presenter.ChooseActionAsync(2);

            Assert.AreEqual(new[] { "PushPage:ClassPresenter" }, After(count));
            Assert.AreEqual(2, ((WeekSlotArgs)navigator.Args[0]).SlotIndex);
        });

        [UnityTest]
        public IEnumerator ChooseAction_Supply_PushesSupplyWithSlot() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(3, WeekChoiceKind.Supply);
            await presenter.InitializeAsync();
            var count = log.Entries.Count;

            await presenter.ChooseActionAsync(3);

            Assert.AreEqual(new[] { "PushPage:SupplyPresenter" }, After(count));
            Assert.AreEqual(3, ((WeekSlotArgs)navigator.Args[0]).SlotIndex);
        });

        [UnityTest]
        public IEnumerator ChooseAction_RestConfirmed_ShowsChangeThenHandlesStep() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(1, WeekChoiceKind.Rest, hp: 10);
            await presenter.InitializeAsync();
            var count = log.Entries.Count;
            produce.StepResults.Enqueue(() =>
            {
                session.Set(TestProduce.StateResult(hp: 25));
                return UniTask.FromResult(ProduceStepResultKind.Succeeded);
            });

            await presenter.ChooseActionAsync(1);

            Assert.AreEqual(
                new[] { "Confirm:休みます。よろしいですか？", "ChooseWeekAction:1,-1,Nothing", "Info:体力 +15", "Flow.HandleStep:Succeeded" },
                After(count));
        });

        [UnityTest]
        public IEnumerator ChooseAction_RestRejected_NoChangeDialog() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(1, WeekChoiceKind.Rest);
            await presenter.InitializeAsync();
            var count = log.Entries.Count;
            produce.StepResults.Enqueue(() => UniTask.FromResult(ProduceStepResultKind.Rejected));

            await presenter.ChooseActionAsync(1);

            Assert.AreEqual(
                new[] { "Confirm:休みます。よろしいですか？", "ChooseWeekAction:1,-1,Nothing", "Flow.HandleStep:Rejected" },
                After(count));
        });

        [UnityTest]
        public IEnumerator ChooseAction_RestDeclined_DoesNothing() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(1, WeekChoiceKind.Rest);
            await presenter.InitializeAsync();
            dialogs.ConfirmResults.Enqueue(DialogResult.Negative);

            await presenter.ChooseActionAsync(1);

            Assert.IsFalse(Has("ChooseWeekAction:"));
            Assert.IsFalse(Has("Flow.HandleStep:"));
        });

        [UnityTest]
        public IEnumerator ChooseAction_NotSelectable_DoesNothing() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(1, WeekChoiceKind.Rest, selectable: false);
            await presenter.InitializeAsync();
            var count = log.Entries.Count;

            await presenter.ChooseActionAsync(1);

            Assert.AreEqual(count, log.Entries.Count);
        });

        [UnityTest]
        public IEnumerator ChooseAction_Exception_ShowsError() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(0, WeekChoiceKind.Lesson);
            await presenter.InitializeAsync();
            dialogs.ChooseResults.Enqueue(0);
            produce.StepResults.Enqueue(() => throw new InvalidOperationException("FakeProduceUseCase: no state result"));
            LogAssert.Expect(LogType.Exception, new Regex("FakeProduceUseCase: no state result"));

            await presenter.ChooseActionAsync(0);

            Assert.AreEqual(ErrorInfo, log.Entries[log.Entries.Count - 1]);
            Assert.IsFalse(Has("Flow.HandleStep:"));
        });

        [UnityTest]
        public IEnumerator OpenMenu_CallsMenu() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(0, WeekChoiceKind.Lesson);
            await presenter.InitializeAsync();
            var count = log.Entries.Count;

            await presenter.OpenMenuAsync();

            Assert.AreEqual(new[] { "Menu.Show" }, After(count));
        });

        [UnityTest]
        public IEnumerator DidPopEnter_RefreshesFromLatest() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(0, WeekChoiceKind.Lesson);
            await presenter.InitializeAsync();
            session.Set(TestProduce.StateResult(week: 2));

            presenter.DidPopEnter();

            Assert.IsTrue(log.Entries[log.Entries.Count - 1].StartsWith("Set:週 2 / 3,最終試験まで 1 週"));
        });

        [UnityTest]
        public IEnumerator Dispose_Unsubscribes() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(0, WeekChoiceKind.Lesson);
            await presenter.InitializeAsync();
            var count = log.Entries.Count;

            presenter.Dispose();
            view.RaiseActionClicked(0);
            view.RaiseMenuClicked();

            Assert.AreEqual(count, log.Entries.Count);
        });
    }
}
