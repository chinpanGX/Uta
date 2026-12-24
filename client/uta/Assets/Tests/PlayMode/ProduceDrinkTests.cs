using System;
using System.Collections;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using Uta.Client.Application.Navigation;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Common.Parts;
using Uta.Client.Presentation.Produce;
using Uta.Client.Presentation.Title;
using Uta.Shared.Domain.Produce;
using VContainer;

namespace Uta.Client.Tests
{
    /// <summary>支給で得たドリンクを、レッスンで使う・捨てる。ローカルのサーバー（http://localhost:5000）が要る。</summary>
    public sealed class ProduceDrinkTests
    {
        private const float HomeTimeoutSeconds = 30f;
        private const float RunTimeoutSeconds = 300f;
        private const int BeginnerScenarioId = 2;
        private const int IdolId = 1;

        // 0 番のボタン（進む・はい・最初のドリンク）を押すダイアログの、文の始まり
        private static readonly string[] FirstButtonMessages =
        {
            "ドリンク「", "どのレッスンにしますか？", "どのドリンクにしますか？", "レッスン終了", "スキルカードを受け取りません。",
        };

        private enum Stage
        {
            Use,
            Discard,
            Done,
        }

        private sealed class Progress
        {
            public Stage Stage;
            public int DrinksBefore = -1; // 使う・捨てるを押したときの数。押していなければ -1
            public int GainedDialogs;
            public string LastKey;
            public string Failure;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return TestScenes.DestroyPersistentScopes();
        }

        [UnityTest]
        [Category("Server")]
        public IEnumerator Beginner_SuppliedDrinks_AreUsedThenDiscarded()
        {
            yield return TestScenes.BootToTitle();
            TestScenes.StartButton(UnityEngine.Object.FindAnyObjectByType<TitlePage>()).onClick.Invoke();
            yield return TestWait.Until(
                () => ScreenProbe.IsHomeReady() && !ScreenProbe.InTransition(), HomeTimeoutSeconds, "Home のページ。ローカルのサーバーが起動しているか確かめる");

            var resolver = ScreenProbe.RootResolver();
            var session = resolver.Resolve<ProduceSessionState>();
            var produce = resolver.Resolve<IProduceUseCase>();
            yield return produce.AbandonAsync().ToCoroutine();
            var started = ProduceStartResultKind.Failed;
            yield return produce.StartAsync(IdolId, new string[0], BeginnerScenarioId).ToCoroutine(x => started = x);
            Assert.AreEqual(ProduceStartResultKind.Succeeded, started);
            yield return resolver.Resolve<ISceneNavigator>().GoToProduceAsync().ToCoroutine();

            var progress = new Progress();
            yield return TestWait.Until(
                () => Step(session, progress), RunTimeoutSeconds, "支給 → 使う → 支給 → 捨てる（どこで止まったかは [DrinkTest] のログを見る）",
                () => progress.Failure);

            Assert.GreaterOrEqual(progress.GainedDialogs, 2);
            yield return produce.AbandonAsync().ToCoroutine();
        }

        private static bool Step(ProduceSessionState session, Progress p)
        {
            var state = session.Current;
            if (state == null)
            {
                p.Failure = "セッションが無い";
                return false;
            }

            if (p.DrinksBefore >= 0 && state.Drinks.Count == p.DrinksBefore - 1)
            {
                p.DrinksBefore = -1;
                p.Stage = p.Stage == Stage.Use ? Stage.Discard : Stage.Done;
            }

            if (p.Stage == Stage.Done)
            {
                return !ScreenProbe.InTransition();
            }

            var dialog = ScreenProbe.Active<DialogView>();
            if (dialog != null)
            {
                StepDialog(state, dialog, p);
                return false;
            }

            var offer = ScreenProbe.Active<CardOfferModal>();
            if (offer != null)
            {
                Click(p, "offer:" + state.OperationNumber, ScreenProbe.Child(offer, "Panel/DeclineButton"));
                return false;
            }

            var lesson = ScreenProbe.Active<LessonPage>();
            if (lesson != null)
            {
                var path = state.Drinks.Count > 0 ? "Body/Main/ActionRow/DrinksButton" : "Body/Main/SkipButton";
                Click(p, "lesson:" + state.OperationNumber, ScreenProbe.Child(lesson, path));
                return false;
            }

            var supply = ScreenProbe.Active<SupplyPage>();
            if (supply != null)
            {
                Click(p, "supply:" + state.OperationNumber, ScreenProbe.Child(supply, "Body/Main/ReceiveButton"));
                return false;
            }

            var week = ScreenProbe.Active<WeekPage>();
            if (week != null)
            {
                Click(p, "week:" + state.OperationNumber, FindAction(week));
            }

            return false;
        }

        private static void StepDialog(ProduceStateResult state, DialogView dialog, Progress p)
        {
            var buttons = dialog.GetComponentsInChildren<ButtonView>();
            if (buttons.Length == 0)
            {
                return;
            }

            var message = ScreenProbe.Text(dialog, "MessageText");
            var key = "dialog:" + state.OperationNumber + ":" + message;
            if (key == p.LastKey)
            {
                return;
            }

            var index = Array.Exists(FirstButtonMessages, x => message.StartsWith(x, StringComparison.Ordinal))
                || message.EndsWith(" を捨てます。よろしいですか？", StringComparison.Ordinal) ? 0 : -1;
            if (index < 0 && buttons[0].GetComponentInChildren<TMP_Text>().text == "使う")
            {
                index = p.Stage == Stage.Use ? 0 : 1;
                p.DrinksBefore = state.Drinks.Count;
            }

            if (index < 0)
            {
                p.Failure = "想定外のダイアログ: " + message;
                return;
            }

            if (Click(p, key, buttons[index]) && message.StartsWith("ドリンク「", StringComparison.Ordinal))
            {
                p.GainedDialogs++;
            }
        }

        /// <summary>支給があれば支給、無ければレッスン。</summary>
        private static ButtonView FindAction(WeekPage week)
        {
            ButtonView lesson = null;
            foreach (var view in week.transform.Find("Body/Main/ActionList").GetComponentsInChildren<ButtonView>())
            {
                var label = view.GetComponentInChildren<TMP_Text>().text;
                if (label == "支給")
                {
                    return view;
                }

                if (label == "レッスン" || label == "仕上げレッスン")
                {
                    lesson = view;
                }
            }

            return lesson;
        }

        /// <summary>同じ鍵では 1 回だけ押す。押したら true。</summary>
        private static bool Click(Progress p, string key, ButtonView view)
        {
            if (view == null)
            {
                p.Failure = key + " のボタンが無い";
                return false;
            }

            if (key == p.LastKey || !view.Button.interactable || !view.gameObject.activeInHierarchy || ScreenProbe.InTransition())
            {
                return false;
            }

            p.LastKey = key;
            Debug.Log("[DrinkTest] " + key);
            view.Button.onClick.Invoke();
            return true;
        }
    }
}
