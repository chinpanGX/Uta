using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityScreenNavigator.Runtime.Core.Modal;
using UnityScreenNavigator.Runtime.Core.Page;
using Uta.Client.Presentation.Common.Parts;
using Uta.Client.Presentation.Home;
using VContainer;
using VContainer.Unity;

namespace Uta.Client.Tests
{
    /// <summary>PlayMode のテストで、開いている画面を調べる。</summary>
    public static class ScreenProbe
    {
        public static T Active<T>() where T : Component
        {
            var o = Object.FindAnyObjectByType<T>();
            return o != null && o.gameObject.activeInHierarchy ? o : null;
        }

        public static ButtonView Child(Component root, string path)
        {
            var t = root.transform.Find(path);
            return t == null ? null : t.GetComponent<ButtonView>();
        }

        public static string Text(Component root, string pathOrName)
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

        /// <summary>Push・Pop の途中のとき true。途中でホームへ戻ると、積んでいる最中のコンテナーが破棄される。</summary>
        public static bool InTransition()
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

        public static IObjectResolver RootResolver()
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

        public static bool IsHomeReady()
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
