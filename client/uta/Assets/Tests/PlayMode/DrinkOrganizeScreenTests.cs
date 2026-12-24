using System.Collections;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine.TestTools;
using Uta.Client.Application.Navigation;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Produce;
using Uta.Shared.Domain.Produce;
using VContainer;

namespace Uta.Client.Tests
{
    /// <summary>局面「ドリンクの整理」の画面が開くこと。サーバーは要らない。</summary>
    public sealed class DrinkOrganizeScreenTests
    {
        private const float TimeoutSeconds = 30f;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return TestScenes.DestroyPersistentScopes();
        }

        [UnityTest]
        [Category("Smoke")]
        public IEnumerator DrinkOrganize_ShowsFourDrinks()
        {
            yield return TestScenes.BootToTitle();

            // Title を積んでいる途中でシーンを移すと、破棄されたコンテナーに触れて例外になる
            yield return TestWait.Until(() => !ScreenProbe.InTransition(), TimeoutSeconds, "Title の遷移の終わり");
            var resolver = ScreenProbe.RootResolver();
            resolver.Resolve<ProduceSessionState>().Set(new ProduceStateResult(
                0, ProducePhase.DrinkOrganize, 2, 1, 4, 100, 100, 100, 30, 30, 1,
                new List<ProduceDeckCard>(), new List<ProduceWeekAction>(), new List<ProduceClassOption>(), new List<int>(),
                null, null, null, new[] { 1, 2, 3 }, 4, new List<int>()));
            yield return resolver.Resolve<ISceneNavigator>().GoToProduceAsync().ToCoroutine();

            yield return TestWait.Until(
                () => ScreenProbe.Active<DrinkOrganizeModal>() != null && !ScreenProbe.InTransition(), TimeoutSeconds, "ドリンクの整理のモーダル");

            var modal = ScreenProbe.Active<DrinkOrganizeModal>();
            Assert.AreEqual(4, modal.transform.Find("Panel/DrinkList").childCount);
            Assert.AreEqual("レモンスカッシュ", ScreenProbe.Text(modal, "Panel/DrinkList/Drink0/TitleText"));
            Assert.AreEqual("エナジーゼリー（今回の獲得）", ScreenProbe.Text(modal, "Panel/DrinkList/Drink3/TitleText"));
        }
    }
}
