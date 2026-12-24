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
using Uta.Shared.Domain.Lesson;
using Uta.Shared.Domain.Produce;

namespace Uta.Client.Tests
{
    public sealed class LessonPresenterTests
    {
        private sealed class FakeLessonView : ILessonView
        {
            private readonly CallLog log;

            public FakeLessonView(CallLog log)
            {
                this.log = log;
            }

            public event Action<int> CardClicked;
            public event Action SkipClicked;
            public event Action MenuClicked;
            public event Action PilesClicked;
            public event Action DrinksClicked;

            public LessonViewDto LastDto { get; private set; }

            public void Set(LessonViewDto dto)
            {
                LastDto = dto;
                log.Add("Set:" + dto.Title + "," + dto.TurnText);
            }

            public void SetLastResult(string text)
            {
                log.Add("SetLastResult:" + text);
            }

            public void RaiseSkipClicked()
            {
                SkipClicked?.Invoke();
            }

            public void RaiseCardClicked(int instanceId)
            {
                CardClicked?.Invoke(instanceId);
            }

            public void RaiseMenuClicked()
            {
                MenuClicked?.Invoke();
            }

            public void RaisePilesClicked()
            {
                PilesClicked?.Invoke();
            }

            public void RaiseDrinksClicked()
            {
                DrinksClicked?.Invoke();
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

        private const string ConfirmEntry = "Confirm:テストカード [SR] アクティブ\n消費 4\n通常の説明\n\n使用しますか？";
        private const string ErrorInfo = "Info:エラーが発生しました: FakeProduceUseCase: no state result";

        private CallLog log;
        private ProduceSessionState session;
        private FakeProduceUseCase produce;
        private FakeDialogOpener dialogs;
        private FakeProduceFlow flow;
        private FakeLessonView view;

        [SetUp]
        public void SetUp()
        {
            log = new CallLog();
            session = new ProduceSessionState();
            produce = new FakeProduceUseCase(log, session);
            dialogs = new FakeDialogOpener(log);
            flow = new FakeProduceFlow(log);
            view = new FakeLessonView(log);
        }

        private LessonPresenter CreatePresenter(ProduceStateResult state)
        {
            session.Set(state);
            return new LessonPresenter(view, session, new LessonDtoFactory(LessonTestData.Cards(), LessonTestData.Drinks(), LessonTestData.Items()), produce, flow, new FakeProduceMenu(log), dialogs, new FakeScreenNavigator(log));
        }

        private static ProduceStateResult Normal(int turn = 1, int paramGained = 0, int shield = 0, int hp = 18, int op = 1, bool[] usable = null, int rhythm = 200)
        {
            return LessonTestData.State(ProducePhase.Lesson,
                LessonTestData.Lesson(turn: turn, paramGained: paramGained, shield: shield, hand: new[] { 1 }, usableHand: usable),
                hp: hp, operationNumber: op, rhythm: rhythm);
        }

        private void Enqueue(ProduceStateResult state, ProduceStepResultKind kind)
        {
            produce.StepResults.Enqueue(() =>
            {
                if (state != null)
                {
                    session.Set(state);
                }

                return UniTask.FromResult(kind);
            });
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
        public IEnumerator Initialize_SetsDtoAndClearsLastResult() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(LessonTestData.State(ProducePhase.Lesson,
                LessonTestData.Lesson(LessonKind.Special, ParamKind.Rhythm, 6, 3, hand: new[] { 1 })));

            await presenter.InitializeAsync();

            CollectionAssert.AreEqual(new[] { "Set:特別レッスン（律動）,残り 4 / 6", "SetLastResult:" }, log.Entries);
        });

        [UnityTest]
        public IEnumerator UseCard_Confirmed_UsesCardAndShowsDiff() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(Normal());
            await presenter.InitializeAsync();
            var count = log.Entries.Count;
            Enqueue(Normal(1, 23, 2, 14, 2), ProduceStepResultKind.Succeeded);

            await presenter.UseCardAsync(1);

            CollectionAssert.AreEqual(new[] { ConfirmEntry, "UseCard:1", "Set:レッスン（律動）,残り 6 / 6", "SetLastResult:獲得 +23　体力 -4　元気 +2" }, After(count));
            Assert.IsFalse(Has("Flow."));
        });

        [UnityTest]
        public IEnumerator UseCard_NoChange_ShowsNoChange() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(Normal());
            await presenter.InitializeAsync();
            Enqueue(Normal(1, 0, 0, 18, 2), ProduceStepResultKind.Succeeded);

            await presenter.UseCardAsync(1);

            Assert.AreEqual("SetLastResult:変化なし", log.Entries[log.Entries.Count - 1]);
        });

        [UnityTest]
        public IEnumerator UseCard_Disabled_DoesNothing() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(Normal(usable: new[] { false }));
            await presenter.InitializeAsync();
            var count = log.Entries.Count;

            await presenter.UseCardAsync(1);

            Assert.AreEqual(count, log.Entries.Count);
        });

        [UnityTest]
        public IEnumerator UseCard_NotInHand_DoesNothing() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(Normal());
            await presenter.InitializeAsync();
            var count = log.Entries.Count;

            await presenter.UseCardAsync(99);

            Assert.AreEqual(count, log.Entries.Count);
        });

        [UnityTest]
        public IEnumerator UseCard_Declined_DoesNothing() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(Normal());
            await presenter.InitializeAsync();
            dialogs.ConfirmResults.Enqueue(DialogResult.Negative);

            await presenter.UseCardAsync(1);

            Assert.IsFalse(Has("UseCard:"));
        });

        [UnityTest]
        public IEnumerator Skip_NoConfirm_Skips() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(Normal());
            await presenter.InitializeAsync();
            var count = log.Entries.Count;

            await presenter.SkipAsync();

            Assert.IsFalse(Has("Confirm:"));
            Assert.AreEqual("SkipLessonTurn", After(count)[0]);
        });

        [UnityTest]
        public IEnumerator UseCard_Rejected_ShowsInfoAndRefreshes() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(Normal());
            await presenter.InitializeAsync();
            var count = log.Entries.Count;
            Enqueue(null, ProduceStepResultKind.Rejected);

            await presenter.UseCardAsync(1);

            CollectionAssert.AreEqual(new[] { ConfirmEntry, "UseCard:1", "Info:そのカードは使えません。", "Set:レッスン（律動）,残り 6 / 6" }, After(count));
        });

        [UnityTest]
        public IEnumerator Skip_Rejected_ShowsOperationInfo() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(Normal());
            await presenter.InitializeAsync();
            var count = log.Entries.Count;
            Enqueue(null, ProduceStepResultKind.Rejected);

            await presenter.SkipAsync();

            CollectionAssert.AreEqual(new[] { "SkipLessonTurn", "Info:その操作はできません。", "Set:レッスン（律動）,残り 6 / 6" }, After(count));
        });

        [UnityTest]
        public IEnumerator Step_Failed_DoesNothing() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(Normal());
            await presenter.InitializeAsync();
            var count = log.Entries.Count;
            Enqueue(null, ProduceStepResultKind.Failed);

            await presenter.SkipAsync();

            CollectionAssert.AreEqual(new[] { "SkipLessonTurn" }, After(count));
        });

        [UnityTest]
        public IEnumerator Step_Recovered_RefreshesWithoutDiff() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(Normal());
            await presenter.InitializeAsync();
            var count = log.Entries.Count;
            Enqueue(Normal(2, op: 2), ProduceStepResultKind.Recovered);

            await presenter.SkipAsync();

            CollectionAssert.AreEqual(new[] { "SkipLessonTurn", "Set:レッスン（律動）,残り 5 / 6", "SetLastResult:" }, After(count));
        });

        [UnityTest]
        public IEnumerator Step_LessonEnded_ShowsChangeThenHandlesStep() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(Normal(hp: 18));
            await presenter.InitializeAsync();
            Enqueue(Normal(2, hp: 14, op: 2), ProduceStepResultKind.Succeeded);
            Enqueue(LessonTestData.State(ProducePhase.WeekSelect, hp: 20, rhythm: 262, operationNumber: 3), ProduceStepResultKind.Succeeded);

            await presenter.SkipAsync();
            await presenter.SkipAsync();

            var n = log.Entries.Count;
            CollectionAssert.AreEqual(new[] { "SkipLessonTurn", "Info:レッスン終了\n律動 +62\n体力 +2", "Flow.HandleStep:Succeeded" }, log.Entries.GetRange(n - 3, 3));
        });

        [UnityTest]
        public IEnumerator Step_LessonEnded_ResumedMidLesson_OmitsHp() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(Normal(3, hp: 14));
            await presenter.InitializeAsync();
            var count = log.Entries.Count;
            Enqueue(LessonTestData.State(ProducePhase.WeekSelect, hp: 20, rhythm: 262, operationNumber: 2), ProduceStepResultKind.Succeeded);

            await presenter.SkipAsync();

            CollectionAssert.AreEqual(new[] { "SkipLessonTurn", "Info:レッスン終了\n律動 +62", "Flow.HandleStep:Succeeded" }, After(count));
        });

        [UnityTest]
        public IEnumerator Step_LessonToExam_RefreshesInPlace() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(LessonTestData.State(ProducePhase.Lesson,
                LessonTestData.Lesson(LessonKind.Finishing, turn: 1, hand: new[] { 1 }), hp: 18));
            await presenter.InitializeAsync();
            var count = log.Entries.Count;
            Enqueue(LessonTestData.State(ProducePhase.Exam,
                LessonTestData.Lesson(LessonKind.FinalExam, maxTurns: 3, turn: 1, hand: new[] { 1 },
                    examTurns: new[] { new ProduceExamTurn(ParamKind.Singing, 100), new ProduceExamTurn(ParamKind.Rhythm, 100), new ProduceExamTurn(ParamKind.Expression, 100) },
                    npcScores: new[] { 900 }), hp: 18, operationNumber: 2), ProduceStepResultKind.Succeeded);

            await presenter.SkipAsync();

            CollectionAssert.AreEqual(new[] { "SkipLessonTurn", "Info:レッスン終了", "Set:最終試験,残り 3 / 3", "SetLastResult:" }, After(count));
        });

        [UnityTest]
        public IEnumerator Step_ExamEnded_HandlesStepWithoutInfo() => UniTask.ToCoroutine(async () =>
        {
            var exam = LessonTestData.Lesson(LessonKind.MidExam, turn: 1, hand: new[] { 1 });
            var presenter = CreatePresenter(LessonTestData.State(ProducePhase.Exam, exam));
            await presenter.InitializeAsync();
            var count = log.Entries.Count;
            Enqueue(LessonTestData.State(ProducePhase.Exam, exam,
                examResult: new ProduceExamResult(ExamKind.Mid, 0, 100, 6, new[] { 900, 800, 700, 600, 500 }, false), operationNumber: 2),
                ProduceStepResultKind.Succeeded);

            await presenter.SkipAsync();

            CollectionAssert.AreEqual(new[] { "SkipLessonTurn", "Flow.HandleStep:Succeeded" }, After(count));
            Assert.IsFalse(Has("Info:"));
        });

        [UnityTest]
        public IEnumerator Step_SessionEnded_HandlesStep() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(Normal());
            await presenter.InitializeAsync();
            var count = log.Entries.Count;
            Enqueue(null, ProduceStepResultKind.SessionEnded);

            await presenter.SkipAsync();

            CollectionAssert.AreEqual(new[] { "SkipLessonTurn", "Flow.HandleStep:SessionEnded" }, After(count));
        });

        [UnityTest]
        public IEnumerator Step_Exception_ShowsErrorAndAllowsRetry() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(Normal());
            await presenter.InitializeAsync();
            var count = log.Entries.Count;
            produce.StepResults.Enqueue(() => throw new InvalidOperationException("FakeProduceUseCase: no state result"));
            LogAssert.Expect(LogType.Exception, new Regex("FakeProduceUseCase: no state result"));

            await presenter.SkipAsync();

            Assert.AreEqual(ErrorInfo, log.Entries[log.Entries.Count - 1]);
            Assert.IsFalse(Has("Flow."));

            await presenter.SkipAsync();

            Assert.AreEqual(2, After(count).FindAll(e => e == "SkipLessonTurn").Count);
        });

        [UnityTest]
        public IEnumerator OpenMenu_ShowsMenu() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(Normal());
            await presenter.InitializeAsync();

            await presenter.OpenMenuAsync();

            Assert.IsTrue(Has("Menu.Show"));
        });

        [UnityTest]
        public IEnumerator OpenPiles_PushesDeckList() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(Normal());
            await presenter.InitializeAsync();

            await presenter.OpenPilesAsync();

            Assert.IsTrue(Has("PushModal:DeckListPresenter"));
        });

        private static ProduceStateResult WithDrinks(int[] drinks, int paramGained = 0, int op = 1)
        {
            return LessonTestData.State(ProducePhase.Lesson,
                LessonTestData.Lesson(paramGained: paramGained, hand: new[] { 1 }), operationNumber: op, drinks: drinks);
        }

        private void Choose(params int[] results)
        {
            foreach (var result in results)
            {
                dialogs.ChooseResults.Enqueue(result);
            }
        }

        [UnityTest]
        public IEnumerator Drinks_Use_CallsAndShowsResult() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(WithDrinks(new[] { 1 }));
            await presenter.InitializeAsync();
            var count = log.Entries.Count;
            Choose(0, 0);
            Enqueue(WithDrinks(new int[0], 10, 2), ProduceStepResultKind.Succeeded);

            await presenter.OpenDrinksAsync();

            var entries = After(count);
            Assert.AreEqual(5, entries.Count);
            StringAssert.StartsWith("Choose:", entries[0]);
            StringAssert.StartsWith("Choose:", entries[1]);
            Assert.AreEqual("UseDrink:0", entries[2]);
            StringAssert.StartsWith("Set:", entries[3]);
            Assert.AreEqual("SetLastResult:「テストドリンク」を使用　獲得 +10", entries[4]);
        });

        [UnityTest]
        public IEnumerator Drinks_Discard_ConfirmsAndShowsResult() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(WithDrinks(new[] { 2, 1 }));
            await presenter.InitializeAsync();
            var count = log.Entries.Count;
            Choose(1, 1);
            Enqueue(WithDrinks(new[] { 2 }, op: 2), ProduceStepResultKind.Succeeded);

            await presenter.OpenDrinksAsync();

            var entries = After(count);
            Assert.AreEqual(6, entries.Count);
            Assert.AreEqual("Confirm:テストドリンク を捨てます。よろしいですか？", entries[2]);
            Assert.AreEqual("DiscardDrink:1", entries[3]);
            StringAssert.StartsWith("Set:", entries[4]);
            Assert.AreEqual("SetLastResult:「テストドリンク」を捨てた", entries[5]);
        });

        [UnityTest]
        public IEnumerator Drinks_None_DoesNothing() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(Normal());
            await presenter.InitializeAsync();
            var count = log.Entries.Count;

            await presenter.OpenDrinksAsync();

            Assert.AreEqual(count, log.Entries.Count);
        });

        [UnityTest]
        public IEnumerator Drinks_Cancelled_DoesNothing() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(WithDrinks(new[] { 1 }));
            await presenter.InitializeAsync();
            Choose(-1, 1, 0, 2);

            await presenter.OpenDrinksAsync();
            await presenter.OpenDrinksAsync();
            await presenter.OpenDrinksAsync();

            Assert.IsFalse(Has("UseDrink:"));
            Assert.IsFalse(Has("DiscardDrink:"));
        });

        [UnityTest]
        public IEnumerator Drinks_UseRejected_ShowsInfoAndRefreshes() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(WithDrinks(new[] { 1 }));
            await presenter.InitializeAsync();
            var count = log.Entries.Count;
            Choose(0, 0);
            Enqueue(null, ProduceStepResultKind.Rejected);

            await presenter.OpenDrinksAsync();

            var entries = After(count);
            Assert.AreEqual(5, entries.Count);
            Assert.AreEqual("Info:そのドリンクは使えません。", entries[3]);
            StringAssert.StartsWith("Set:", entries[4]);
        });

        [UnityTest]
        public IEnumerator Drinks_UseEndsLesson_ShowsRewardDrink() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(WithDrinks(new[] { 1 }));
            await presenter.InitializeAsync();
            Choose(0, 0);
            Enqueue(LessonTestData.State(ProducePhase.WeekSelect, operationNumber: 2, drinks: new[] { 2 }), ProduceStepResultKind.Succeeded);

            await presenter.OpenDrinksAsync();

            Assert.IsTrue(log.Entries.Exists(e => e.StartsWith("Info:") && e.Contains("ドリンク「理論ドリンク」を獲得")));
            Assert.AreEqual("Flow.HandleStep:Succeeded", log.Entries[log.Entries.Count - 1]);
        });

        [UnityTest]
        public IEnumerator Dispose_Unsubscribes() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter(Normal());
            await presenter.InitializeAsync();
            var count = log.Entries.Count;

            presenter.Dispose();
            view.RaiseSkipClicked();

            Assert.AreEqual(count, log.Entries.Count);
        });
    }
}
