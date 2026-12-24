using System;
using System.Collections;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine.TestTools;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Produce;
using Uta.Shared.Domain.Produce;

namespace Uta.Client.Tests
{
    public sealed class DeckListPresenterTests
    {
        private sealed class FakeDeckListView : IDeckListView
        {
            private readonly CallLog log;

            public FakeDeckListView(CallLog log)
            {
                this.log = log;
            }

            public event Action CloseClicked;

            public void Set(DeckListViewDto dto)
            {
                var headers = new List<string>();
                foreach (var s in dto.Sections)
                {
                    headers.Add(s.Header);
                }

                log.Add("Set:" + string.Join("|", headers));
            }

            public void RaiseCloseClicked()
            {
                CloseClicked?.Invoke();
            }
        }

        private CallLog log;
        private FakeDeckListView view;
        private DeckListPresenter presenter;

        [SetUp]
        public void SetUp()
        {
            log = new CallLog();
            var session = new ProduceSessionState();
            session.Set(LessonTestData.State(ProducePhase.Lesson, LessonTestData.Lesson(hand: new[] { 1 })));
            view = new FakeDeckListView(log);
            presenter = new DeckListPresenter(view, session, new DeckListDtoFactory(LessonTestData.Cards(), LessonTestData.Items()), new FakeScreenNavigator(log));
        }

        [UnityTest]
        public IEnumerator Initialize_SetsSections() => UniTask.ToCoroutine(async () =>
        {
            await presenter.InitializeAsync();

            CollectionAssert.AreEqual(new[] { "Set:手札 1 枚|山札 0 枚|捨札 0 枚|除外 0 枚" }, log.Entries);
        });

        [UnityTest]
        public IEnumerator Close_PopsModalOnce() => UniTask.ToCoroutine(async () =>
        {
            await presenter.InitializeAsync();

            await presenter.CloseAsync();
            await presenter.CloseAsync();

            Assert.AreEqual(1, log.Entries.FindAll(e => e == "PopModal:DeckListPresenter").Count);
        });

        [UnityTest]
        public IEnumerator Dispose_Unsubscribes() => UniTask.ToCoroutine(async () =>
        {
            await presenter.InitializeAsync();
            var count = log.Entries.Count;

            presenter.Dispose();
            view.RaiseCloseClicked();

            Assert.AreEqual(count, log.Entries.Count);
        });
    }
}
