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
    public sealed class DrinkOrganizePresenterTests
    {
        private sealed class FakeDrinkOrganizeView : IDrinkOrganizeView
        {
            public DrinkOrganizeViewDto Dto { get; private set; }

            public event Action<int> DrinkClicked;

            public void Set(DrinkOrganizeViewDto dto)
            {
                Dto = dto;
            }

            public void RaiseDrinkClicked(int slotIndex)
            {
                DrinkClicked?.Invoke(slotIndex);
            }
        }

        private const string Confirm = "Confirm:理論ドリンク（今回の獲得） を捨てます。よろしいですか？";

        private CallLog log;
        private FakeProduceUseCase produce;
        private FakeDialogOpener dialogs;
        private FakeDrinkOrganizeView view;
        private DrinkOrganizePresenter presenter;

        [SetUp]
        public void SetUp()
        {
            log = new CallLog();
            var session = new ProduceSessionState();
            session.Set(LessonTestData.State(ProducePhase.DrinkOrganize, drinks: new[] { 1, 2, 1 }, pendingDrinkId: 2));
            produce = new FakeProduceUseCase(log, session);
            dialogs = new FakeDialogOpener(log);
            view = new FakeDrinkOrganizeView();
            presenter = new DrinkOrganizePresenter(view, session, new DrinkOrganizeDtoFactory(LessonTestData.Drinks()), produce,
                new FakeProduceFlow(log), dialogs);
        }

        [UnityTest]
        public IEnumerator Initialize_SetsDto() => UniTask.ToCoroutine(async () =>
        {
            await presenter.InitializeAsync();

            Assert.AreEqual(4, view.Dto.Drinks.Count);
        });

        [UnityTest]
        public IEnumerator Discard_Confirmed_CallsThenHandlesStep() => UniTask.ToCoroutine(async () =>
        {
            await presenter.InitializeAsync();

            await presenter.DiscardAsync(3);

            Assert.AreEqual(new[] { Confirm, "DiscardDrink:3", "Flow.HandleStep:Succeeded" }, log.Entries);
        });

        [UnityTest]
        public IEnumerator Discard_Declined_DoesNothing() => UniTask.ToCoroutine(async () =>
        {
            await presenter.InitializeAsync();
            dialogs.ConfirmResults.Enqueue(Uta.Client.Presentation.Common.DialogResult.Negative);

            await presenter.DiscardAsync(3);

            Assert.AreEqual(new[] { Confirm }, log.Entries);
        });

        [UnityTest]
        public IEnumerator Discard_OutOfRange_DoesNothing() => UniTask.ToCoroutine(async () =>
        {
            await presenter.InitializeAsync();

            await presenter.DiscardAsync(-1);
            await presenter.DiscardAsync(4);

            Assert.IsEmpty(log.Entries);
        });

        [UnityTest]
        public IEnumerator Discard_Exception_ShowsError() => UniTask.ToCoroutine(async () =>
        {
            await presenter.InitializeAsync();
            produce.StepResults.Enqueue(() => throw new InvalidOperationException("FakeProduceUseCase: no state result"));
            LogAssert.Expect(LogType.Exception, new Regex("FakeProduceUseCase: no state result"));

            await presenter.DiscardAsync(3);

            Assert.AreEqual(new[] { Confirm, "DiscardDrink:3", "Info:エラーが発生しました: FakeProduceUseCase: no state result" }, log.Entries);
        });

        [UnityTest]
        public IEnumerator Dispose_Unsubscribes() => UniTask.ToCoroutine(async () =>
        {
            await presenter.InitializeAsync();
            presenter.Dispose();

            view.RaiseDrinkClicked(3);

            Assert.IsEmpty(log.Entries);
        });
    }
}
