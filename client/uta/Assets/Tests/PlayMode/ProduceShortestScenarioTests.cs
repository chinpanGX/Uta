using System.Collections;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityScreenNavigator.Runtime.Core.Modal;
using UnityScreenNavigator.Runtime.Core.Page;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Common.Parts;
using Uta.Client.Presentation.Formation;
using Uta.Client.Presentation.Home;
using Uta.Client.Presentation.Produce;
using Uta.Client.Presentation.Title;
using VContainer;
using VContainer.Unity;

namespace Uta.Client.Tests
{
    /// <summary>最短シナリオをスキップだけで最後まで通す。ローカルのサーバー（http://localhost:5000）が要る。</summary>
    public sealed class ProduceShortestScenarioTests
    {
        private const float HomeTimeoutSeconds = 30f;
        private const float RunTimeoutSeconds = 300f;

        /// <summary>テストの進み具合（1 つの状態で 1 回だけ押すための鍵と、通った画面の印）。</summary>
        private sealed class Progress
        {
            public string LastKey;
            public string Failure;
            public bool SawLesson;
            public bool SawExamResult;
            public bool SawResult;
            public int MismatchFrames;   // 結果のページの文字が期待と違ったまま続いたフレーム数
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return TestScenes.DestroyPersistentScopes();
        }

        [UnityTest]
        [Category("Server")]
        public IEnumerator ShortestScenario_SkipOnly_ReachesResultThenHome()
        {
            yield return TestScenes.BootToTitle();
            TestScenes.StartButton(Object.FindAnyObjectByType<TitlePage>()).onClick.Invoke();
            yield return TestWait.Until(
                IsHomeReady,
                HomeTimeoutSeconds,
                "Home のページ。ローカルのサーバー（http://localhost:5000）が起動しているか確かめる");

            var resolver = RootResolver();
            var session = resolver.Resolve<ProduceSessionState>();
            yield return resolver.Resolve<IProduceUseCase>().AbandonAsync().ToCoroutine();

            var progress = new Progress();
            yield return TestWait.Until(
                () => Step(session, progress),
                RunTimeoutSeconds,
                "最短シナリオ → プロデュース結果 → ホーム（どこで止まったかは [ProduceTest] のログを見る）",
                () => progress.Failure);

            Assert.IsNull(session.Current);
            Assert.IsTrue(progress.SawLesson);
            Assert.IsTrue(progress.SawExamResult);
            Assert.IsTrue(progress.SawResult);
        }

        private static bool Step(ProduceSessionState session, Progress p)
        {
            var op = session.Current == null ? -1 : session.Current.OperationNumber;

            if (p.SawResult && IsHomeReady())
            {
                return true;
            }

            var dialog = Active<DialogView>();
            if (dialog != null)
            {
                var buttons = dialog.GetComponentsInChildren<ButtonView>();
                if (buttons.Length == 0)
                {
                    return false;
                }

                var message = Text(dialog, "MessageText");
                var index = -1;
                if (message.StartsWith("どのレッスンにしますか？", System.StringComparison.Ordinal)
                    || message.StartsWith("レッスン終了", System.StringComparison.Ordinal)
                    || message.StartsWith("プロデュースを終了します。", System.StringComparison.Ordinal)
                    || message.StartsWith("バージョンが変わったため", System.StringComparison.Ordinal))
                {
                    index = 0;
                }

                if (index < 0)
                {
                    p.Failure = "想定外のダイアログ: " + message;
                    return false;
                }

                ButtonView target = null;
                foreach (var b in buttons)
                {
                    if (b.gameObject.name == "Button" + index)
                    {
                        target = b;
                        break;
                    }
                }

                if (target == null)
                {
                    p.Failure = "ダイアログのボタンが無い: " + message;
                    return false;
                }

                TryClick(p, "dialog:" + op + ":" + message, target);
                return false;
            }

            if (Active<CardOfferModal>() != null)
            {
                p.Failure = "スキルカードの選択肢が出た（スキップだけなら出ない想定）";
                return false;
            }

            var result = Active<ProduceResultPage>();
            if (result != null)
            {
                var rank = Text(result, "Body/Main/RankText");
                var lines = Text(result, "Body/Main/LinesText");
                if (rank.StartsWith("ランク ", System.StringComparison.Ordinal) && lines.Contains("評価値"))
                {
                    p.MismatchFrames = 0;
                    p.SawResult = true;
                    TryClick(p, "result", Child(result, "Body/Main/HomeButton"));
                }
                else if (++p.MismatchFrames > 120)
                {
                    p.Failure = "プロデュース結果の文字: " + rank + " / " + lines;
                }

                return false;
            }

            var exam = Active<ExamResultPage>();
            if (exam != null)
            {
                var title = Text(exam, "Body/Main/TitleText");
                var outcome = Text(exam, "Body/Main/OutcomeText");
                if (title == "最終試験 結果（1 回目）" && outcome == "不合格")
                {
                    p.MismatchFrames = 0;
                    p.SawExamResult = true;
                    TryClick(p, "exam:" + op, Child(exam, "Body/Main/NextButton"));
                }
                else if (++p.MismatchFrames > 120)
                {
                    p.Failure = "試験結果の文字: " + title + " / " + outcome;
                }

                return false;
            }

            var lesson = Active<LessonPage>();
            if (lesson != null)
            {
                p.SawLesson = true;
                TryClick(p, "lesson:" + op, Child(lesson, "Body/Main/SkipButton"));
                return false;
            }

            var week = Active<WeekPage>();
            if (week != null)
            {
                var list = week.transform.Find("Body/Main/ActionList");
                ButtonView found = null;
                if (list != null)
                {
                    foreach (Transform child in list)
                    {
                        var view = child.GetComponent<ButtonView>();
                        var label = child.GetComponentInChildren<TMP_Text>();
                        if (view != null && label != null && (label.text == "レッスン" || label.text == "仕上げレッスン"))
                        {
                            found = view;
                            break;
                        }
                    }
                }

                if (found == null)
                {
                    p.Failure = "週の行動にレッスンが無い";
                    return false;
                }

                TryClick(p, "week:" + op, found);
                return false;
            }

            var formation = Active<FormationPage>();
            if (formation != null)
            {
                TryClick(p, "formation", Child(formation, "Body/Main/StartButton"));
                return false;
            }

            if (!p.SawResult && Active<HomePage>() != null)
            {
                TryClick(p, "home", Child(Active<HomePage>(), "Body/Main/PrimaryButton"));
            }

            return false;
        }

        private static T Active<T>() where T : Component
        {
            var o = Object.FindAnyObjectByType<T>();
            return o != null && o.gameObject.activeInHierarchy ? o : null;
        }

        private static ButtonView Child(Component root, string path)
        {
            var t = root.transform.Find(path);
            return t == null ? null : t.GetComponent<ButtonView>();
        }

        private static string Text(Component root, string pathOrName)
        {
            var t = root.transform.Find(pathOrName);
            if (t != null)
            {
                var text = t.GetComponent<TMP_Text>();
                return text == null ? "" : text.text;
            }

            foreach (var candidate in root.GetComponentsInChildren<TMP_Text>())
            {
                if (candidate.gameObject.name == pathOrName)
                {
                    return candidate.text;
                }
            }

            return "";
        }

        private static void TryClick(Progress p, string key, ButtonView view)
        {
            if (view == null)
            {
                p.Failure = key + " のボタンが無い";
                return;
            }

            if (key == p.LastKey)
            {
                return;
            }

            if (!view.Button.interactable || !view.gameObject.activeInHierarchy || InTransition())
            {
                return;
            }

            p.LastKey = key;
            Debug.Log("[ProduceTest] " + key);
            view.Button.onClick.Invoke();
        }

        /// <summary>Push・Pop の途中のとき true。途中でホームへ戻ると、積んでいる最中のコンテナーが破棄される。</summary>
        private static bool InTransition()
        {
            foreach (var c in PageContainer.Instances)
            {
                if (c.IsInTransition)
                {
                    return true;
                }
            }

            foreach (var c in ModalContainer.Instances)
            {
                if (c.IsInTransition)
                {
                    return true;
                }
            }

            return false;
        }

        private static IObjectResolver RootResolver()
        {
            var probe = new GameObject("ProduceTestProbe");
            Object.DontDestroyOnLoad(probe);
            var roots = probe.scene.GetRootGameObjects();
            Object.Destroy(probe);
            foreach (var root in roots)
            {
                var scope = root == probe ? null : root.GetComponent<LifetimeScope>();
                if (scope != null)
                {
                    return scope.Container;
                }
            }

            Assert.Fail("ルートの LifetimeScope が DontDestroyOnLoad に無い");
            return null;
        }

        private static bool IsHomeReady()
        {
            if (SceneManager.GetActiveScene().name != "Home")
            {
                return false;
            }

            var page = Object.FindAnyObjectByType<HomePage>();
            return page != null && page.gameObject.activeInHierarchy;
        }
    }
}
