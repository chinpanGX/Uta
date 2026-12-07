using System;
using System.Collections;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine.TestTools;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Produce;
using Uta.Shared.Domain.Produce;

namespace Uta.Client.Tests
{
    public sealed class ProduceResultPresenterTests
    {
        private sealed class FakeProduceResultView : IProduceResultView
        {
            private readonly CallLog log;

            public FakeProduceResultView(CallLog log)
            {
                this.log = log;
            }

            public event Action HomeClicked;

            public void Set(ProduceResultViewDto dto)
            {
                log.Add("Set:" + dto.Rank + "|" + string.Join("|", dto.Lines));
            }

            public void RaiseHomeClicked()
            {
                HomeClicked?.Invoke();
            }
        }

        private CallLog log;
        private ProduceSessionState session;
        private FakeProduceUseCase produce;
        private FakeProduceFlow flow;
        private FakeProduceResultView view;

        [SetUp]
        public void SetUp()
        {
            log = new CallLog();
            session = new ProduceSessionState();
            produce = new FakeProduceUseCase(log, session);
            flow = new FakeProduceFlow(log);
            view = new FakeProduceResultView(log);
        }

        private ProduceResultPresenter CreatePresenter()
        {
            var result = new ProduceEndResult(ProduceEndKind.Completed, ExamResultKind.FinalPassed, 12345, ProduceRank.APlus, 3456, 1, 300, 1500, 40, 120, 2640);
            session.Set(LessonTestData.State(ProducePhase.Finished, result: result, singing: 1000, rhythm: 862, expression: 745));
            return new ProduceResultPresenter(view, session, new ProduceResultDtoFactory(TestPlayerLevels.Catalog()), produce, flow, new FakeDialogOpener(log));
        }

        [UnityTest]
        public IEnumerator Initialize_SetsDto() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter();

            await presenter.InitializeAsync();

            Assert.AreEqual(1, log.Entries.Count);
            StringAssert.StartsWith("Set:ランク A+|プロデュース完了|評価値 12,345|", log.Entries[0]);
        });

        [UnityTest]
        public IEnumerator Home_ClearsSessionThenExits() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter();
            await presenter.InitializeAsync();
            var count = log.Entries.Count;

            await presenter.GoHomeAsync();

            Assert.AreEqual(new[] { "ClearSession", "Flow.ExitToHome" }, log.Entries.GetRange(count, log.Entries.Count - count));
            Assert.IsNull(session.Current);
        });

        [Test]
        public void Dispose_Unsubscribes()
        {
            var presenter = CreatePresenter();
            presenter.InitializeAsync();
            var count = log.Entries.Count;

            presenter.Dispose();
            view.RaiseHomeClicked();

            Assert.AreEqual(count, log.Entries.Count);
        }
    }
}
