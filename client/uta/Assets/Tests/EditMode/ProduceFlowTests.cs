using System;
using System.Collections;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine.TestTools;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Common;
using Uta.Client.Presentation.Produce;
using Uta.Shared.Domain.Produce;

namespace Uta.Client.Tests
{
    public sealed class ProduceFlowTests
    {
        private const string NotReady = "Info:この局面の画面は準備中です: Nothing";

        private CallLog log;
        private ProduceSessionState session;

        [SetUp]
        public void SetUp()
        {
            log = new CallLog();
            session = new ProduceSessionState();
        }

        private ProduceFlow CreateFlow(int pages, int modals)
        {
            return new ProduceFlow(session, new FakeScreenNavigator(log), new PageStack(() => pages, () => modals), new FakeDialogOpener(log), new FakeSceneNavigator(log));
        }

        [UnityTest]
        public IEnumerator ShowCurrent_UnsupportedPhase_PopsToBackdropThenShowsInfoAndGoesHome() => UniTask.ToCoroutine(async () =>
        {
            session.Set(TestProduce.StateResult(ProducePhase.Nothing));
            var flow = CreateFlow(2, 0);

            await flow.ShowCurrentAsync();

            CollectionAssert.AreEqual(new[] { "PopPage:1", NotReady, "GoToHome" }, log.Entries);
        });

        [UnityTest]
        public IEnumerator ShowCurrent_ModalOpen_PopsModalFirst() => UniTask.ToCoroutine(async () =>
        {
            session.Set(TestProduce.StateResult(ProducePhase.Nothing));
            var flow = CreateFlow(1, 1);

            await flow.ShowCurrentAsync();

            CollectionAssert.AreEqual(new[] { "PopModal:1", NotReady, "GoToHome" }, log.Entries);
        });

        [UnityTest]
        public IEnumerator ShowCurrent_NoSession_Throws() => UniTask.ToCoroutine(async () =>
        {
            var flow = CreateFlow(1, 0);
            InvalidOperationException caught = null;

            try
            {
                await flow.ShowCurrentAsync();
            }
            catch (InvalidOperationException e)
            {
                caught = e;
            }

            Assert.IsNotNull(caught);
        });

        [UnityTest]
        public IEnumerator ExitToHome_GoesHomeWithoutPop() => UniTask.ToCoroutine(async () =>
        {
            var flow = CreateFlow(3, 1);

            await flow.ExitToHomeAsync();

            CollectionAssert.AreEqual(new[] { "GoToHome" }, log.Entries);
        });

        [UnityTest]
        public IEnumerator HandleStep_SessionEnded_ShowsInfoThenGoesHome() => UniTask.ToCoroutine(async () =>
        {
            var flow = CreateFlow(1, 0);

            await flow.HandleStepAsync(ProduceStepResultKind.SessionEnded);

            CollectionAssert.AreEqual(new[] { "Info:プロデュースは終了しています。", "GoToHome" }, log.Entries);
        });

        [UnityTest]
        public IEnumerator HandleStep_Rejected_ShowsInfo() => UniTask.ToCoroutine(async () =>
        {
            var flow = CreateFlow(1, 0);

            await flow.HandleStepAsync(ProduceStepResultKind.Rejected);

            CollectionAssert.AreEqual(new[] { "Info:その操作はできません。" }, log.Entries);
        });

        [UnityTest]
        public IEnumerator HandleStep_Failed_DoesNothing() => UniTask.ToCoroutine(async () =>
        {
            var flow = CreateFlow(1, 0);

            await flow.HandleStepAsync(ProduceStepResultKind.Failed);

            Assert.IsEmpty(log.Entries);
        });

        [UnityTest]
        public IEnumerator HandleStep_Succeeded_ShowCurrent() => UniTask.ToCoroutine(async () =>
        {
            session.Set(TestProduce.StateResult(ProducePhase.WeekSelect));
            var flow = CreateFlow(2, 0);

            await flow.HandleStepAsync(ProduceStepResultKind.Succeeded);

            CollectionAssert.AreEqual(new[] { "PopPage:1", "PushPage:WeekPresenter" }, log.Entries);
        });

        [UnityTest]
        public IEnumerator HandleStep_Recovered_ShowCurrent() => UniTask.ToCoroutine(async () =>
        {
            session.Set(TestProduce.StateResult(ProducePhase.WeekSelect));
            var flow = CreateFlow(2, 0);

            await flow.HandleStepAsync(ProduceStepResultKind.Recovered);

            CollectionAssert.AreEqual(new[] { "PopPage:1", "PushPage:WeekPresenter" }, log.Entries);
        });

        [UnityTest]
        public IEnumerator ShowCurrent_DrinkOrganize_PushesModal() => UniTask.ToCoroutine(async () =>
        {
            session.Set(TestProduce.StateResult(ProducePhase.DrinkOrganize));
            var flow = CreateFlow(1, 0);

            await flow.ShowCurrentAsync();

            Assert.AreEqual("PushModal:DrinkOrganizePresenter", log.Entries[log.Entries.Count - 1]);
        });

        [UnityTest]
        public IEnumerator ShowCurrent_WeekSelect_PopsAboveBackdropThenPushesWeekPage() => UniTask.ToCoroutine(async () =>
        {
            session.Set(TestProduce.StateResult(ProducePhase.WeekSelect));
            var flow = CreateFlow(3, 0);

            await flow.ShowCurrentAsync();

            CollectionAssert.AreEqual(new[] { "PopPage:2", "PushPage:WeekPresenter" }, log.Entries);
        });

        [UnityTest]
        public IEnumerator ShowCurrent_WeekSelectAfterModal_PopsModalThenPushesWeekPage() => UniTask.ToCoroutine(async () =>
        {
            session.Set(TestProduce.StateResult(ProducePhase.WeekSelect));
            var flow = CreateFlow(1, 1);

            await flow.ShowCurrentAsync();

            CollectionAssert.AreEqual(new[] { "PopModal:1", "PushPage:WeekPresenter" }, log.Entries);
        });

        [UnityTest]
        public IEnumerator ShowCurrent_CardOffer_PopsPagesThenPushesModal() => UniTask.ToCoroutine(async () =>
        {
            session.Set(TestProduce.StateResult(ProducePhase.CardOffer));
            var flow = CreateFlow(3, 0);

            await flow.ShowCurrentAsync();

            CollectionAssert.AreEqual(new[] { "PopPage:2", "PushModal:CardOfferPresenter" }, log.Entries);
        });

        [UnityTest]
        public IEnumerator ShowCurrent_Lesson_PushesLessonPage() => UniTask.ToCoroutine(async () =>
        {
            session.Set(TestProduce.StateResult(ProducePhase.Lesson));
            var flow = CreateFlow(2, 0);

            await flow.ShowCurrentAsync();

            CollectionAssert.AreEqual(new[] { "PopPage:1", "PushPage:LessonPresenter" }, log.Entries);
        });

        [UnityTest]
        public IEnumerator ShowCurrent_Exam_PushesLessonPage() => UniTask.ToCoroutine(async () =>
        {
            session.Set(TestProduce.StateResult(ProducePhase.Exam));
            var flow = CreateFlow(2, 0);

            await flow.ShowCurrentAsync();

            CollectionAssert.AreEqual(new[] { "PopPage:1", "PushPage:LessonPresenter" }, log.Entries);
        });

        [UnityTest]
        public IEnumerator ShowCurrent_Finished_PushesProduceResultPage() => UniTask.ToCoroutine(async () =>
        {
            session.Set(TestProduce.StateResult(ProducePhase.Finished));
            var flow = CreateFlow(2, 0);

            await flow.ShowCurrentAsync();

            CollectionAssert.AreEqual(new[] { "PopPage:1", "PushPage:ProduceResultPresenter" }, log.Entries);
        });

        private static ProduceStateResult WithExamResult(ProducePhase phase)
        {
            return LessonTestData.State(phase, examResult: new ProduceExamResult(ExamKind.Final, 0, 100, 6, new[] { 900 }, false));
        }

        [UnityTest]
        public IEnumerator ShowCurrent_ExamResultNotShown_PushesExamResultFirst() => UniTask.ToCoroutine(async () =>
        {
            session.Set(WithExamResult(ProducePhase.Finished));
            var flow = CreateFlow(2, 0);

            await flow.ShowCurrentAsync();

            CollectionAssert.AreEqual(new[] { "PopPage:1", "PushPage:ExamResultPresenter" }, log.Entries);
        });

        [UnityTest]
        public IEnumerator ShowCurrent_ExamResultShown_PushesPhaseScreen() => UniTask.ToCoroutine(async () =>
        {
            session.Set(WithExamResult(ProducePhase.Finished));
            session.ExamResultShown = true;
            var flow = CreateFlow(2, 0);

            await flow.ShowCurrentAsync();

            CollectionAssert.AreEqual(new[] { "PopPage:1", "PushPage:ProduceResultPresenter" }, log.Entries);
        });

        [UnityTest]
        public IEnumerator ShowCurrent_PhaseExamResultShown_PushesExamResult() => UniTask.ToCoroutine(async () =>
        {
            session.Set(WithExamResult(ProducePhase.ExamResult));
            session.ExamResultShown = true;
            var flow = CreateFlow(2, 0);

            await flow.ShowCurrentAsync();

            CollectionAssert.AreEqual(new[] { "PopPage:1", "PushPage:ExamResultPresenter" }, log.Entries);
        });

        [UnityTest]
        public IEnumerator ShowCurrent_PhaseExamResultWithoutResult_ShowsInfoAndGoesHome() => UniTask.ToCoroutine(async () =>
        {
            session.Set(LessonTestData.State(ProducePhase.ExamResult));
            var flow = CreateFlow(2, 0);

            await flow.ShowCurrentAsync();

            CollectionAssert.AreEqual(new[] { "PopPage:1", "Info:試験の結果を取得できませんでした。ホームから再開してください。", "GoToHome" }, log.Entries);
        });

        [UnityTest]
        public IEnumerator ShowCurrent_CardOfferOnBackdrop_PushesModalOnly() => UniTask.ToCoroutine(async () =>
        {
            session.Set(TestProduce.StateResult(ProducePhase.CardOffer));
            var flow = CreateFlow(1, 0);

            await flow.ShowCurrentAsync();

            CollectionAssert.AreEqual(new[] { "PushModal:CardOfferPresenter" }, log.Entries);
        });
    }
}
