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
    public sealed class CardOfferPresenterTests
    {
        private sealed class FakeCardOfferView : ICardOfferView
        {
            private readonly CallLog log;

            public FakeCardOfferView(CallLog log)
            {
                this.log = log;
            }

            public event Action<int> CardClicked;
            public event Action DeclineClicked;

            public void Set(CardOfferViewDto dto)
            {
                var rows = new List<string>();
                foreach (var c in dto.Cards)
                {
                    rows.Add(c.Index + "/" + c.Card.Title);
                }

                log.Add("Set:" + string.Join(",", rows) + "|" + dto.DeckCount);
            }

            public void RaiseCardClicked(int index)
            {
                CardClicked?.Invoke(index);
            }

            public void RaiseDeclineClicked()
            {
                DeclineClicked?.Invoke();
            }
        }

        private const string ConfirmEntry = "Confirm:テストカード [SR] アクティブ を獲得します。よろしいですか？";

        private static ICardCatalog CreateCatalog()
        {
            var cards = new[]
            {
                new CardRow(1, Plan.Free, CardType.Active, Rarity.SR, 1, false, false, false),
                new CardRow(2, Plan.Free, CardType.Trouble, Rarity.N, 1, false, false, false),
            };
            var faces = new[]
            {
                new CardFaceRow(1, CardFaceKind.Normal, 10, 0),
                new CardFaceRow(1, CardFaceKind.Enhanced, 11, 0),
                new CardFaceRow(2, CardFaceKind.Normal, 12, 0),
            };
            var costs = new[]
            {
                new CardCostRow(1, CardFaceKind.Normal, 1, CostKind.Consume, 4),
                new CardCostRow(1, CardFaceKind.Enhanced, 1, CostKind.Consume, 3),
            };
            var effects = new[]
            {
                new EffectRow(10, 1, EffectOp.GainParam, StatusKind.Nothing, PersistentTrigger.Nothing, 9, 0, 0, 0, 0, 0, 0),
                new EffectRow(11, 1, EffectOp.GainParam, StatusKind.Nothing, PersistentTrigger.Nothing, 14, 0, 0, 0, 0, 0, 0),
                new EffectRow(12, 1, EffectOp.GainParam, StatusKind.Nothing, PersistentTrigger.Nothing, 0, 0, 0, 0, 0, 0, 0),
            };
            return CardCatalog.Create(cards, faces, costs, effects, new ConditionRow[0]);
        }

        private static CardOfferDtoFactory BuildFactory()
        {
            var db = TestMasterData.Build(b =>
            {
                b.Append(new[]
                {
                    new Uta.MasterData.Card { CardId = 1, Name = "テストカード", Plan = Uta.MasterData.Plan.Free, Type = Uta.MasterData.CardType.Active, Rarity = Uta.MasterData.Rarity.SR, UnlockLv = 1 },
                    new Uta.MasterData.Card { CardId = 2, Name = "不調カード", Plan = Uta.MasterData.Plan.Free, Type = Uta.MasterData.CardType.Trouble, Rarity = Uta.MasterData.Rarity.N, UnlockLv = 1 },
                });
                b.Append(new[]
                {
                    new Uta.MasterData.CardFace { CardId = 1, Face = Uta.MasterData.CardFaceKind.Normal, EffectGroupId = 10, Description = "通常の説明" },
                    new Uta.MasterData.CardFace { CardId = 1, Face = Uta.MasterData.CardFaceKind.Enhanced, EffectGroupId = 11, Description = "強化の説明" },
                    new Uta.MasterData.CardFace { CardId = 2, Face = Uta.MasterData.CardFaceKind.Normal, EffectGroupId = 12, Description = "不調の説明" },
                });
            });
            return new CardOfferDtoFactory(new SkillCardRowDtoFactory(CreateCatalog(), db));
        }

        private CallLog log;
        private ProduceSessionState session;
        private FakeProduceUseCase produce;
        private FakeDialogOpener dialogs;
        private FakeProduceFlow flow;
        private FakeCardOfferView view;

        [SetUp]
        public void SetUp()
        {
            log = new CallLog();
            session = new ProduceSessionState();
            produce = new FakeProduceUseCase(log, session);
            dialogs = new FakeDialogOpener(log);
            flow = new FakeProduceFlow(log);
            view = new FakeCardOfferView(log);
        }

        private static ProduceStateResult State()
        {
            var deck = new List<ProduceDeckCard>();
            for (var i = 1; i <= 14; i++)
            {
                deck.Add(new ProduceDeckCard(i, 1, false));
            }

            return TestProduce.StateResult(ProducePhase.CardOffer, deck: deck, cardOffers: new[] { 1 });
        }

        private CardOfferPresenter CreatePresenter()
        {
            session.Set(State());
            return new CardOfferPresenter(view, session, BuildFactory(), produce, flow, dialogs);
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

            Assert.AreEqual(new[] { "Set:0/テストカード [SR] アクティブ|デッキ 14 枚" }, log.Entries);
        });

        [UnityTest]
        public IEnumerator Pick_Confirmed_PicksThenHandlesStepWithoutPop() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter();
            await presenter.InitializeAsync();
            var count = log.Entries.Count;

            await presenter.PickAsync(0);

            Assert.AreEqual(new[] { ConfirmEntry, "PickCardOffer:0", "Flow.HandleStep:Succeeded" }, After(count));
            Assert.IsFalse(Has("PopModal:"));
        });

        [UnityTest]
        public IEnumerator Pick_OutOfRange_DoesNothing() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter();
            await presenter.InitializeAsync();
            var count = log.Entries.Count;

            await presenter.PickAsync(5);

            Assert.AreEqual(count, log.Entries.Count);
        });

        [UnityTest]
        public IEnumerator Decline_Confirmed_Declines() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter();
            await presenter.InitializeAsync();
            var count = log.Entries.Count;

            await presenter.DeclineAsync();

            Assert.AreEqual(new[] { "Confirm:スキルカードを受け取りません。よろしいですか？", "DeclineCardOffer", "Flow.HandleStep:Succeeded" }, After(count));
            Assert.IsFalse(Has("PopModal:"));
        });

        [UnityTest]
        public IEnumerator Decline_NotConfirmed_DoesNothing() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter();
            await presenter.InitializeAsync();
            dialogs.ConfirmResults.Enqueue(DialogResult.Negative);

            await presenter.DeclineAsync();

            Assert.IsFalse(Has("DeclineCardOffer"));
            Assert.IsFalse(Has("Flow.HandleStep:"));
        });

        [UnityTest]
        public IEnumerator Pick_Exception_ShowsError() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter();
            await presenter.InitializeAsync();
            var count = log.Entries.Count;
            produce.StepResults.Enqueue(() => throw new InvalidOperationException("FakeProduceUseCase: no state result"));
            LogAssert.Expect(LogType.Exception, new Regex("FakeProduceUseCase: no state result"));

            await presenter.PickAsync(0);

            Assert.AreEqual(new[] { ConfirmEntry, "PickCardOffer:0", "Info:エラーが発生しました: FakeProduceUseCase: no state result" }, After(count));
            Assert.IsFalse(Has("Flow.HandleStep:"));
        });

        [UnityTest]
        public IEnumerator Pick_Rejected_HandlesStepAndStays() => UniTask.ToCoroutine(async () =>
        {
            var presenter = CreatePresenter();
            await presenter.InitializeAsync();
            produce.StepResults.Enqueue(() => UniTask.FromResult(ProduceStepResultKind.Rejected));

            await presenter.PickAsync(0);

            CollectionAssert.Contains(log.Entries, "Flow.HandleStep:Rejected");
            Assert.IsFalse(Has("PopModal:"));
        });
    }
}
