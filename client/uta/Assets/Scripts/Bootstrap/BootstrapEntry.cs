using System;
using System.IO;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Uta.Client.Application.Auth;
using Uta.Client.Application.Gacha;
using Uta.Client.Application.Idol;
using Uta.Client.Application.Navigation;
using Uta.Client.Application.Owned;
using Uta.Client.Application.Player;
using Uta.Client.Application.Produce;
using Uta.Client.Application.Support;
using Uta.Client.Domain.Idol;
using Uta.Client.Domain.Player;
using Uta.Client.Domain.SupportCard;
using Uta.Client.Infrastructure;
using Uta.Client.Infrastructure.Api;
using Uta.Client.Infrastructure.Auth;
using Uta.Client.Infrastructure.Gacha;
using Uta.Client.Infrastructure.Idol;
using Uta.Client.Infrastructure.Player;
using Uta.Client.Infrastructure.Produce;
using Uta.Client.Infrastructure.Support;
using Uta.Client.Infrastructure.SupportCard;
using Uta.Client.Presentation.Common;
using Uta.Client.Presentation.Formation;
using Uta.Client.Presentation.Gacha;
using Uta.Client.Presentation.Home;
using Uta.Client.Presentation.Owned;
using Uta.Client.Presentation.Produce;
using Uta.Client.Presentation.Startup;
using Uta.MasterData;
using Uta.Shared.Contracts.Gacha;
using Uta.Shared.Contracts.Player;
using Uta.Shared.Contracts.Produce;
using Uta.Shared.Contracts.Support;
using Uta.Shared.Domain.Lesson;
using Uta.Shared.Domain.Player;
using VolTech.Client;
using VContainer;
using VContainer.Unity;

namespace Uta.Client.Bootstrap
{
    /// <summary>Bootstrap シーンの起点。マスタを読み、ルートの LifetimeScope を組んで Title へ進む。</summary>
    public sealed class BootstrapEntry : MonoBehaviour
    {
        [SerializeField] private UiRoot uiRoot;   // SceneBuilder が入れる

        private void Start()
        {
            RunAsync().Forget();
        }

        /// <summary>起動の失敗のダイアログ。uiRoot が null か破棄済みなら出さずに false。</summary>
        public static bool ShowFailureDialog(UiRoot uiRoot, string message)
        {
            if (uiRoot == null)
            {
                return false;
            }

            // 小さいスコープで USN を使う。失敗のあとは先へ進まないので破棄しない
            var scope = LifetimeScope.Create(builder => SceneUiInstaller.InstallScreens(builder, uiRoot));
            scope.Container.Resolve<DialogOpener>().ShowInfoAsync(message).Forget();
            return true;
        }

        private async UniTaskVoid RunAsync()
        {
            var args = Environment.GetCommandLineArgs();
            var serverUrl = ServerEndpoint.Resolve(args);
            var quitAfterCheck = Array.IndexOf(args, "-uta-quit-after-check") >= 0;

            try
            {
                MemoryDatabase db;
                CardCatalog cardCatalog;
                PlayerLevelCatalog playerLevelCatalog;
                try
                {
                    db = await MasterDataLoader.LoadFromStreamingAssetsAsync();
                    cardCatalog = CardCatalogFactory.Create(db);
                    playerLevelCatalog = PlayerLevelCatalogFactory.Create(db);
                }
                catch (Exception e)
                {
                    Debug.LogError("[Uta] master: FAILED " + e.GetType().FullName + ": " + e.Message);
                    if (quitAfterCheck)
                    {
                        UnityEngine.Application.Quit(1);
                        return;
                    }

                    ShowFailureDialog(uiRoot, "マスタを読めませんでした: " + e.Message);
                    return;
                }

                Debug.Log("[Uta] master: ok cards=" + cardCatalog.CardIds.Count);

                var sceneUi = new ActiveSceneUi();
                var errorDialog = new ErrorDialogView(quitAfterCheck, sceneUi);
                var accountPath = Path.Combine(UnityEngine.Application.persistentDataPath, ServerEndpoint.AccountFileName(serverUrl));
                var scope = LifetimeScope.Create(builder =>
                {
                    builder.RegisterInstance(db);
                    builder.RegisterInstance<ICardCatalog>(cardCatalog);
                    builder.RegisterInstance(playerLevelCatalog);
                    builder.RegisterInstance(sceneUi);
                    builder.RegisterInstance(new StartupOptions(quitAfterCheck));
                    builder.Register<SceneNavigator>(Lifetime.Singleton).As<ISceneNavigator>();
                    builder.Register<ErrorNavigator>(Lifetime.Singleton).As<IErrorNavigator>();
                    builder.Register<ApiClient>(
                        resolver => ApiClient.Create(
                            serverUrl,
                            AppInfo.Platform,
                            AppInfo.Version,
                            accountPath,
                            AppInfo.AccountKeySource,
                            new DefaultCommonErrorHandler(errorDialog),
                            quitAfterCheck ? null : new ApiActivityBridge(sceneUi),
                            quitAfterCheck ? null : resolver.Resolve<IErrorNavigator>(),
                            resolver.Resolve<CommonResponseApplier>()),
                        Lifetime.Singleton);
                    RegisterUseCases(builder);
                });
                DontDestroyOnLoad(scope.gameObject);
                await scope.Container.Resolve<ISceneNavigator>().GoToTitleAsync();
            }
            catch (Exception e)
            {
                Debug.LogError("[Uta] bootstrap: FAILED " + e.GetType().FullName + ": " + e.Message);
                if (quitAfterCheck)
                {
                    UnityEngine.Application.Quit(1);
                }
                else
                {
                    ShowFailureDialog(uiRoot, "起動に失敗しました: " + e.Message);
                }
            }
        }

        private static void RegisterUseCases(IContainerBuilder builder)
        {
            builder.Register<IPlayerService>(resolver => resolver.Resolve<ApiClient>().Player, Lifetime.Singleton);
            builder.Register<IProduceService>(resolver => resolver.Resolve<ApiClient>().Produce, Lifetime.Singleton);
            builder.Register<IGachaService>(resolver => resolver.Resolve<ApiClient>().Gacha, Lifetime.Singleton);
            builder.Register<ISupportService>(resolver => resolver.Resolve<ApiClient>().Support, Lifetime.Singleton);
            builder.Register<PlayerRepository>(Lifetime.Singleton).As<IPlayerRepository>().As<IReadOnlyPlayerRepository>();
            builder.Register<IdolRepository>(Lifetime.Singleton).As<IIdolRepository>().As<IReadOnlyIdolRepository>();
            builder.Register<SupportCardRepository>(Lifetime.Singleton).As<ISupportCardRepository>().As<IReadOnlySupportCardRepository>();
            builder.Register<PlayerDiffApplier>(Lifetime.Singleton);
            builder.Register<CommonResponseApplier>(Lifetime.Singleton);
            builder.Register<DiscardNoticeState>(Lifetime.Singleton);
            builder.Register<FeaturedIdolPicker>(Lifetime.Singleton);
            builder.Register<HomeDtoFactory>(Lifetime.Singleton);
            builder.Register<DeviceAuthUseCase>(Lifetime.Singleton).As<IDeviceAuthUseCase>();
            builder.Register<PlayerUseCase>(Lifetime.Singleton).As<IPlayerUseCase>();
            builder.Register<GachaRateCalculator>(Lifetime.Singleton);
            builder.Register<GachaDtoFactory>(Lifetime.Singleton);
            builder.Register<GachaRatesDtoFactory>(Lifetime.Singleton);
            builder.Register<GachaResultDtoFactory>(Lifetime.Singleton);
            builder.Register<GachaUseCase>(Lifetime.Singleton).As<IGachaUseCase>();
            builder.Register<SupportLevelPlanner>(Lifetime.Singleton);
            builder.Register<OwnedListFactory>(Lifetime.Singleton);
            builder.Register<OwnedDtoFactory>(Lifetime.Singleton);
            builder.Register<SupportDetailDtoFactory>(Lifetime.Singleton);
            builder.Register<SupportUseCase>(Lifetime.Singleton).As<ISupportUseCase>();
            builder.Register<ProduceSessionState>(Lifetime.Singleton);
            builder.Register<ProduceUseCase>(Lifetime.Singleton).As<IProduceUseCase>();
            builder.Register<ScenarioResolver>(Lifetime.Singleton);
            builder.Register<FormationNormalizer>(Lifetime.Singleton);
            builder.Register<FormationDtoFactory>(Lifetime.Singleton);
            builder.Register<ProduceBackdropDtoFactory>(Lifetime.Singleton);
            builder.Register<SkillCardRowDtoFactory>(Lifetime.Singleton);
            builder.Register<WeekDtoFactory>(Lifetime.Singleton);
            builder.Register<ClassDtoFactory>(Lifetime.Singleton);
            builder.Register<CardOfferDtoFactory>(Lifetime.Singleton);
            builder.Register<DrinkDtoFactory>(Lifetime.Singleton);
            builder.Register<ProduceItemDtoFactory>(Lifetime.Singleton);
            builder.Register<DrinkOrganizeDtoFactory>(Lifetime.Singleton);
            builder.Register<LessonCardDtoFactory>(Lifetime.Singleton);
            builder.Register<LessonDtoFactory>(Lifetime.Singleton);
            builder.Register<DeckListDtoFactory>(Lifetime.Singleton);
            builder.Register<ExamResultDtoFactory>(Lifetime.Singleton);
            builder.Register<ProduceResultDtoFactory>(Lifetime.Singleton);
        }
    }
}
