---
title: Unity 7 の検証結果
status: draft
updated: 2026-12-25
---

# Unity 7 の検証結果

[ADR 0006](../decisions/0006-adopt-unity-7-early.md)（Unity 7 を早期に触る）の検証の記録。最初の実装計画「通信の疎通（クライアント）」（[計画](../../plans/2026-11-01-connectivity-check-client.md)）で確かめたものと、確かめられなかったものを書く。確認していないものを「通った」と書かない。

## 1. 環境

- Unity `7000.0.0a12`（8751f7c83ed7）、Windows 11。プロジェクトは `client/uta/`
- 確認は、Editor が開いた状態で `unity` CLI（`com.unity.pipeline` 経由）から行ったものと、バッチモード（`Unity.exe -batchmode`）で行ったものがある。それぞれ下の表に書く
- サーバーは `dotnet run --project server/Uta.Server`（`http://localhost:5000`、h2c）、PostgreSQL 18 は `server/compose.yaml`

## 2. 確かめたもの

| 項目 | 結果 | 方法 | 日付 |
|---|---|---|---|
| `shared/` の `file:` 取り込み（`com.uta.shared.domain`・`com.uta.shared.contracts`） | 通った。取り込んだ後に `dotnet build Uta.slnx` と Unity の再コンパイルを重ねても、型は重複しなかった（`shared/Directory.Build.props` が出力を `obj~/`・`bin~/` に出す） | Editor（`unity recompile`）とバッチモード | 2026-11-01 |
| 外部パッケージの取り込み（UPM: 基盤・UniTask 2.5.11・VContainer 1.19.0・MagicOnion.Client.Unity 7.11.0・MessagePack.Unity 3.1.12・YetAnotherHttpHandler 1.11.7・NuGetForUnity 4.5.0・UnityScreenNavigator 1.8.0・Supplement 1.5.0・Supplement.MessagePack 1.0.0。NuGet: `Assets/packages.config` の版） | 通った。コンパイルエラー 0。Supplement.MessagePack は Supplement 1.4.0 を求めるが、1.5.0 で通り、版の警告は出なかった | バッチモードと Editor | 2026-11-01 |
| NuGetForUnity の自動復元 | 他のアセンブリにコンパイルエラーがあると、起動時の復元が走らなかった（`Assets/Packages/` ができない）。NuGet の DLL を要する UPM の 3 パッケージを一時的に `manifest.json` から外して開くと復元され、戻して通った | バッチモード | 2026-11-01 |
| ZLinq 1.6.1・ZLinq.DropInGenerator 1.6.1（NuGetForUnity。[ADR 0023](../decisions/0023-client-linq-with-zlinq.md)） | 通った。DropIn の `Everything` で、C# 9 のまま client の LINQ が ZLinq に置き換わり、EditMode 210 件が通った。起動時の復元は、`packages.config` の ZLinq の行に `targetFramework="netstandard2.1"` を付けないと `ZLinq.dll` を取り出さなかった（「supported target-framework が無い」の警告。開いている Editor の上では `netstandard2.1` を選ぶので、起動時だけのずれと推測）。LINQ のファイルには `using ZLinq;` が要る | `unity test --mode EditMode`（Editor を開いていない別の worktree） | 2026-11-09 |
| Addressables（Supplement の依存） | Supplement は 2.7.6 を求めるが、Unity 7 の a12 は 4.1.1 に解決し、4.1.1 は `ScriptCompilationOptions.DevelopmentBuild` が obsolete で CS0619 のコンパイルエラーになる。**4.1.2 を `manifest.json` で直接指定すると通った**（ユーザーの判断） | Editor（`unity command package resolve`） | 2026-11-01 |
| クライアントの 4 層の asmdef と参照 | 通った。`UniTask`・`VContainer`・`VolTech.Server.Abstractions`・`VolTech.MagicOnion.Client` の参照名は実在の名前と一致。VContainer の asmdef は、UniTask があると `VCONTAINER_UNITASK_INTEGRATION` を自動で定義する（`versionDefines`） | Library/PackageCache の asmdef を確認 | 2026-11-01 |
| `[MagicOnionClientGeneration]` が asmdef の中で効くか | 効いた。`Uta.Client.Infrastructure` に `Resolver`・`ClientFactoryProvider` などが生成される | Editor（`unity command eval` で型のメンバーを列挙） | 2026-11-01 |
| Editor（Play モード）で、ローカルのサーバーに対する端末の登録・トークンの発行（1b） | 通った。アカウントのファイルが無い 1 回目は `SignedUp`、2 回目は `SignedIn`。トークンの取り直し（`reissue`）と、存在しない端末での `IssueTokenAsync` が `Unauthenticated` で返ること（`server error delivery`）も通った | Editor の Play、コンソールの `[Uta]` の行 | 2026-11-01 |
| 保存したアカウントのファイルが壊れたとき | `connectivity check: FAILED System.InvalidOperationException: account corrupted`。ファイルは書き換わらない | 末尾 5 バイトを削って Play | 2026-11-01 |
| Windows の IL2CPP のプレイヤーのビルド | 通った（3.1 の `.meta` の直しが要る）。基盤の Sandbox と Uta の `Uta.exe` | バッチモード（`BuildPipeline.BuildPlayer`） | 2026-11-01 |
| Windows の IL2CPP のプレイヤーから、ローカルのサーバーに対する端末の登録・トークンの発行（1b） | 通った。アカウントのファイルが無い 1 回目は `SignedUp`（端末の登録）、2 回目は `SignedIn`（トークンの発行）、`reissue`・`server error delivery` も `ok`。サーバーに繋がらないとき（存在しないポート）は `connectivity check: FAILED`（`Unavailable`）で終了コード 1 | `Uta.exe -batchmode -nographics -uta-quit-after-check`（`-uta-server-url` でサーバーを変えた） | 2026-11-01 |
| Windows の IL2CPP のプレイヤーから、Uta の RPC（`IPlayerService` の `SignUpAsync`・`SignInAsync`）を `ApiCore`（`PlayerApi : ApiServiceBase<IPlayerService>`）経由で呼ぶ | 通った。1 回目（アカウント無し）は `device: registered` → `sign-up: created` → `sign-in: ok`（所持データが入った `SignInResponse`。配列の入れ子の DTO を含む）。2 回目は `sign-up: skipped` → `sign-in: ok`。`players` の行だけを消した 3 回目は、`SignInAsync` が `PLAYER_NOT_CREATED` を返し（`ErrorInfo` のトレーラーが IL2CPP でも届き、`handledCodes` で受けた）、`SignUpAsync` → `SignInAsync` で復帰。別の `DeviceTokenProvider` でトークンを無効にしてから `SignInAsync` を呼ぶと、`ApiCore` が `Invalidate` を呼んで取り直し、再送が通った（`invalidations=1`）。`ApiServiceBase` の属性のリフレクション（`RpcSettings`）も動いた（2026-11-08 に呼び方を `ApiCore.CreateClient` へ移したため、**新しい呼び方では IL2CPP は未確認**。Editor の Play での確認は次の行） | `Uta.exe -batchmode -nographics -uta-quit-after-check`、ローカルのサーバー（Docker の PostgreSQL） | 2026-11-03 |
| Editor の Play から、新しい呼び方（`ApiCore.CreateClient<IPlayerService>()` を `PlayerUseCase` が直接呼ぶ）で Uta の RPC を呼ぶ | 通った。①アカウント無し: `device: registered` → `sign-up: created` → `sign-in: ok`（idols=2・supportCards=5）。②もう一度: `device: token issued` → `sign-up: skipped` → `sign-in: ok`。③`TRUNCATE players CASCADE` の後: サーバーが `PLAYER_NOT_CREATED` を返し、`WithHandledCodes` で受けて `sign-up: created` → `sign-in: ok`。`PlayerUseCase.Apply` のスレッドは `ManagedThreadId=2` で、Editor の `eval`（メインスレッド。`InternalEditorUtility.CurrentThreadIsMainThread()` が真）も 2 だった（Unity 7 の Editor ではメインスレッドの ID が 1 ではない）。**未確認**: ④トークンの無効化の再送（`ConnectivityCheck` は `-uta-quit-after-check` のときだけ走り、タイトルのボタンからは走らない）、Monitor の表示、IL2CPP のプレイヤー（ビルドは今回は行わない。ユーザーの判断） | Editor の Play（タイトルのボタンを `eval` で押す）、ローカルのサーバー | 2026-11-08 |
| シーン構成（Bootstrap / Title / Home / Produce）の Play モードと Windows の IL2CPP | Editor の Play は `Bootstrap` から始まり（`playModeStartScene`）、`Title` のスタートで `device:` → `sign-up:` → `sign-in: ok` → `Home`（所持データの表示）、`PRODUCE` → `Produce` → `BACK TO HOME` → `Home` まで遷移した（ボタンは `unity command eval` で `onClick.Invoke()`）。`LifetimeScope.EnqueueParent` の中で `SceneManager.LoadSceneAsync(...).ToUniTask()` を待つ形で、子のスコープが親を見つけた。`LegacyRuntime.ttf` は取れた。Windows の IL2CPP のプレイヤー（4 シーン）でも `-uta-quit-after-check` で `Title` が自動で開始し、`connectivity check: OK`（終了コード 0）。繋がらないときは `start: FAILED` で終了コード 1 | Editor を開いたまま `unity command`（`editor.playmode`・`eval`）、`BuildPipeline.BuildPlayer`（`eval`）、`Uta.exe -batchmode -nographics -uta-quit-after-check`。2026-11-08 から `BuildCommands.BuildWindowsIl2Cpp` は `AddressableAssetSettings.BuildPlayerContent` を先に実行する（`eval` で単体を実行して `result.Error` が空。`Screens` が空なので、できたのは `catalog.bin` などだけでバンドルは無い）。**`BuildPlayerContent` を足したあとの IL2CPP のビルドと `-uta-quit-after-check` は未確認** | 2026-11-03（`BuildPlayerContent` は 2026-11-08） |
| Addressables 4.1.2: グループの作成・登録（`AddressablesSetup`）、Editor の Play で `AddressableAssetLoader` 経由の `PageContainer.Push`、`BuildPlayerContent`、Windows の IL2CPP | 通った。`Screens` グループを `Default Local Group` のスキーマの写しで作り、Prefab を登録し、Editor の Play（Play Mode Script は既定の Use Asset Database）で `[Uta] spike addressables: ok`。`AddressableAssetSettings.BuildPlayerContent` は `result.Error` が空で、IL2CPP のプレイヤーでも `Push` が通った（`-nographics` あり） | 使い捨ての専用シーン `Assets/Spike/Spike.unity`（サーバー・Bootstrap なし）。Editor: `unity command eval` と `editor.playmode`。プレイヤー: バッチモードの `BuildPipeline.BuildPlayer`、`UtaSpike.exe -batchmode -nographics` の終了コード 0 | 2026-11-08 |
| TextMeshPro（uGUI 7.0.0）: プロジェクトの TMP Settings（`TmpSettingsBuilder`）、動的 SDF の日本語（Noto Sans JP の Regular・Bold）、Editor の Play、IL2CPP | 通った。手を入れる前は `Assets/TextMesh Pro/Resources/TMP Settings.asset` が無く、`TMP_Settings.defaultFontAsset` はパッケージ同梱の `DefaultFont` だった。`TmpSettingsBuilder` が同梱の設定を複製して作り、既定のフォントを `NotoSansJP-Regular SDF` にできた。Editor の Play・IL2CPP のプレイヤー（`-nographics` あり）の両方で、日本語の `HasCharacters` が Regular・Bold とも true（`spike tmp: ok` 2 行・`spike tmp-settings: ok`）。**画面で豆腐にならないかを目で見る確認（Game ビュー・`UtaSpike.exe` を引数なしで起動）は未実施（手動）** | 同上（`font.HasCharacters` による確認） | 2026-11-08 |
| 画面の土台（基盤の `ScreenNavigator`（Presenter 駆動）で、シーンのスコープから Addressables のページを積む）、`IApiActivityHandler` → `ApiActivityBridge` → `BusyIndicator`、`DialogOpener`（`Dialog.prefab`）。Editor の Play | 通った範囲: `Bootstrap` → `Title`（`TitlePage`）→ `Home`（`HomePage`）まで、`ScreenNavigator` がシーンのスコープの子スコープで Presenter を解決してページを積んだ。見た目は IL2CPP のプレイヤーで手動で確かめた。Windows の IL2CPP: ビルドが通り、`Uta.exe -batchmode -nographics -uta-quit-after-check` が終了コード 0（`connectivity check: OK`。この計画の `BootstrapEntry` の登録と `TitleDiagnostics` で起動した）。引数なしの起動で、タイトル → ホーム → 「準備中です。」と 540×960 のウィンドウをユーザーが手で確かめた（IL2CPP でのページの Push も通った） | Editor を開いたまま `unity command`（`editor.playmode`・`eval`）。Editor が背面だとフレームが進まないので `EditorApplication.Step()` で送った（4章） | 2026-11-08 |
| 所持一覧・サポートカードの詳細（順 7 の 3 本目。2026-11-09） | 通った。Editor の Play で、Addressables からのページの読み込み（`OwnedPage`・`SupportDetailPage`）、行の Prefab（`ListRow`）の Instantiate とスクロール、同じページの 2 枚目（素材の選択モード）を積んで `WaitForPopAsync` で結果を受けること、`ISupportService` の `LevelUpAsync`・`LimitBreakAsync` を `ApiCore` 経由で呼び、応答の player_diff がリポジトリに反映されることを確かめた。Windows の IL2CPP のプレイヤーでの送受信は未確認（6 本目の通しのビルドで確かめる）。Play 中の Editor が背面だとフレームが進まないので、`unity command eval` で `Application.runInBackground = true` にして進めた（プロジェクトの設定は変えない） | Editor の Play と `unity command eval` | 2026-11-09 |
| Test Runner の Windows の IL2CPP のプレイヤー実行と、IL2CPP の計算の一致（`SharedDomainReplay`。完了条件 7 の一致の部分） | 通った。`total="3" passed="3" failed="0"`、`Player_IsIl2CppPlayer` の `platform=WindowsPlayer`。レッスンの再生（通常・中間試験）の状態が .NET の期待値（`LessonReplayExpected`）と項目ごとに一致した。最初の 2 回は IL2CPP の変換（`GenericMethodCollectorComponent` のマージ）と UnityLinker が `OutOfMemoryException` で落ちた（16 GB の PC で、Editor 2 つとバッチのビルドが重なった。空きを約 4.7 GB にして通った） | `build-foundation` でバッチモードの `-runTests -testPlatform StandaloneWindows64`（[build-ci.md](build-ci.md) 5.2） | 2026-11-17 |
| UniTask 2.5.12・VContainer 1.20.0 への版上げ（2.5.11・1.19.0 から。Unity は `7000.0.0a12` のまま） | 解決とコンパイルはエラー 0。Uta のコードと共通基盤は変えていない。EditMode 629 件、PlayMode 4 件（`Smoke` と `Server`）が全件通った。**Play に続けて 2 回入ると、2 回目は Title に着かない**。原因は UnityScreenNavigator の static で、元の版（2.5.11・1.19.0）でも同じ失敗になる（4章）。Windows の IL2CPP は未確認 | Editor（`unity command package resolve`・`unity recompile`・`TestRunnerApi`・`editor.playmode`）、ローカルのサーバー | 2026-12-25 |

## 3. 確かめられなかったもの・失敗したもの

### 3.1 Windows の IL2CPP のプレイヤーが `Microsoft.Bcl.AsyncInterfaces` の `IL1009` で失敗した（解決済み。2026-11-01）

```
ILLink: error IL1009: Assembly reference 'Microsoft.Bcl.AsyncInterfaces' could not be resolved.
ILLink: error IL1040: Type 'System.IAsyncDisposable' reference could not be resolved.
```

**原因**: `Assets/Plugins/Microsoft.Bcl.AsyncInterfaces/Microsoft.Bcl.AsyncInterfaces.dll` の `.meta` が、`platformData` の `Any` の `settings` に `Exclude Editor: 1` を書く古い形式だった（基盤のガイドの見本）。Unity 7（`7000.0.0a12`）はこの形式だと、DLL をプレイヤーのコンパイルにもリンカーにも渡さない。失敗したビルドのリンカーの rsp には、`Assets/Packages/` の NuGet の DLL は `--reference`・`--include-directory` で渡されていたが、この DLL だけが無かった。

**直し方**: `.meta` を `Any` 有効（`settings: {}`）・`Editor` 無効（NuGetForUnity が作る DLL の `.meta` と同じ形）にする。基盤の Sandbox のコピーで、Windows の IL2CPP のビルドが通った。基盤の導入ガイドに `.meta` の形を書いた（基盤の `fix/bcl-asyncinterfaces-meta`、コミット 41ed58c）。Uta でも同じ形にし、`Uta.exe` を作れた。

調べて原因ではなかったもの: Unity の参照専用の DLL（`TargetingPacks/netstandard2.1/ref/`）の優先、`precompiledReferences` への明示、`Assembly-CSharp` の追加、ビルドプロファイル。Editor のログの `Microsoft.Bcl.AsyncInterfaces_AIA` は、`com.unity.ai.assistant` パッケージが付けたエディター用の別名で、関係ない。

基盤の `docs/index.md` が 2026-10-28 に「通った」と書いていた条件は、再現できなかった（そのときの `.meta` の形は未確認）。

なぜ古い形式で渡されなくなるのかは、Unity の内部を見ていないので推測。a12 の挙動で、ほかの版では変わるかもしれない。

### 3.2 生成された `Resolver` が、別アセンブリの DTO のフォーマッタを持たない

`Uta.Client.Infrastructure` に生成された `Resolver` で、`GetFormatter<RegisterResult>()`・`GetFormatter<IssueTokenResult>()` が `null` を返した（この 2 つの DTO は `VolTech.Server.Abstractions` にある）。基盤の `docs/index.md` の「`Abstractions` の MessagePack の型のフォーマッターが生成されるか」の項目への答えにあたる（生成されなかった）。

**Windows の IL2CPP のプレイヤーでは、失敗しなかった**（2026-11-01。2026-11-03 に `Uta.Shared.Contracts` の `SignUpResponse`・`SignInResponse`・`OwnedIdolDto[]`・`OwnedSupportCardDto[]` でも通った。これらも別アセンブリの DTO で、同じ理由で動いたとみられる）。`Uta.exe` で、サインアップ（`SignedUp`）・サインイン（`SignedIn`）・トークンの取り直し・`Unauthenticated` のエラーの受け取りが通った。つまり `RegisterResult`・`IssueTokenResult` の送受信は動いた。生成された `Resolver` が `null` を返しても、組み合わせた別の解決先（`StandardResolver` の側）から取れたとみられるが、どのフォーマッタが使われたかは調べていない（推測）。iOS（AOT）は確かめていない。

### 3.3 そのほか未確認

- ~~`ApiCore` 経由の再送と、`ApiServiceBase` の属性のリフレクションの IL2CPP~~ → Windows の IL2CPP で通った（上の表。2026-11-03）。iOS（AOT）は未確認 → 新しい呼び方（`RpcSettings`／`ApiCallFilter`）での確認は[基盤移行の計画](../../plans/2026-11-08-client-foundation-migration.md)のタスク 5
- **`ICommonResponseApplier.ApplyAsync` を呼ぶスレッド**（ADR 0021 の前提。2026-11-08 に基盤のソースを読んだ）: `ApiCore.CompleteAsync` → `ApplyCommonFieldsAsync` が `await applyCommonResponse(...)` で呼ぶ。経路の `await` は `ConfigureAwait(false)` も `SwitchToThreadPool` も `Task.Run` も使わず、Unity の `SynchronizationContext` に戻る既定の継続なので、別のスレッドには移していない（読んだだけ）。実行での確認（`ApplyAsync` の先頭で `Thread.CurrentThread.ManagedThreadId` を出し、Play でメインスレッドの 1 を見る）は、`Common` を返す RPC を呼ぶ gacha の計画に申し送る。**実行で確かめた**（2026-11-09。gacha の計画の Play）: ガチャを引いたときの `ApplyAsync` の `ManagedThreadId` は 2 で、`unity command eval` で見たメインスレッドの値（2）と同じだった。サインインの応答は `Common` が null なので呼ばれない
- **`AppCommonDto`／`PlayerDiffDto` の IL2CPP でのシリアライズは未確認**。`Uta.Shared.Contracts` の asmdef には MessagePack の Source Generator（`Assets/Packages/MessagePackAnalyzer.3.1.12`）がかかっており、Editor のコンパイル結果の `Library/ScriptAssemblies/Uta.Shared.Contracts.dll` に `AppCommonDtoFormatter`・`PlayerDiffDtoFormatter`・各レスポンスの Formatter・`GeneratedMessagePackResolver` があることを確かめた（2026-11-08。`SignInResponse` と同じ経路）。IL2CPP のプレイヤーでの送受信は、順 7 の 6 本目（lesson）の通しのビルドで確かめる（gacha の計画は IL2CPP のビルドをしない。Editor では、ガチャの `DrawResponse` の `Common` を受け取り、リポジトリに反映されたことを 2026-11-09 に確かめた）。EditMode の往復テスト（`AppCommonDtoSerializationTests`）は IL2CPP の保証にならない
- **`ReturnToTitle` で `Title` が読み込み直される経路（`ErrorNavigator`）**: 通信エラーを起こして `ApiCore` に遷移させる場面を作れず、Play でも通っていない。コードレビューで見つけた競合（古い `TitlePresenter` の続きが新しい `Title` を押しのける）は、破棄後に打ち切る処理で防いだが、実行では確かめていない
- **`ErrorDialogView`（いまのシーンの `DialogOpener`。`-uta-quit-after-check` では自動で閉じる）が自動で閉じる経路**: `ApiCore` を通る呼び出しが失敗する場面を作れず（サーバーを止めると端末の認証が先に失敗する）、通っていない
- ~~`PlayerGateway` が `ApiResult` の失敗を `Failure` に直す経路~~ → 2026-11-08 に、`PlayerUseCase`（`PlayerGateway` の後継）が `ApiResult` の失敗を `InvalidOperationException` に直す経路と、`PLAYER_NOT_CREATED` を受けてサインアップし直す経路を、偽の `IPlayerService`（`Tests/EditMode/Fakes/FakePlayerService.cs`。失敗は基盤の `FakeRpcErrors.ApiFailureResult<T>`）を使う EditMode のテスト（`PlayerUseCaseTests`）で確かめられるようになった（EditMode の全体 102 件が成功）。偽物は `ApiCore` を通らないので、`WithHandledCodes` のコードを `ApiCore` が共通ハンドラーに回さないことは、このテストでは確かめない
- **エラー詳細のトレーラー**（`ErrorInfo`・`grpc-status-details-bin`）が YetAnotherHttpHandler・IL2CPP で届くか。この計画の RPC は `ErrorInfo` を付けない
- **Android / iOS** の実機ビルド（Android は、LAN 内のサーバーにつないで確かめる。2026-12-09。ユーザーの判断。[build-ci.md](build-ci.md) 4章）
- **Managed Stripping を上げたとき・iOS / Android での VContainer のコンストラクター注入**（リフレクション。既定の Stripping の Windows IL2CPP では通った）。`[Preserve]`・`link.xml`・VContainer の Source Generator のどれかが要りうる
- **MasterMemory・MasterMemoryAddons**（2026-11-01 に[別の計画](../../plans/2026-11-01-masterdata-unity.md)で入れた。Windows の Editor で読み込みを確認。IL2CPP・実機は未確認）
- UnityScreenNavigator は基盤の `Runtime/ChinpanGX`（`ScreenNavigator`）を画面に使った（上の表。2026-11-08）。Supplement は使っていない
- **モーダル（`ModalBase`・`DefaultModalBackdrop`）**: 順 7 の 2 本目（ガチャ）で、Editor の Play でモーダルを積んで閉じられることを確かめた（2026-11-09）。Windows の IL2CPP のプレイヤーでの `IGachaService`（`DrawResponse`・`DrawResultDto[]`）の送受信とモーダルは未確認（6 本目の通しのビルドで確かめる）
- Windows の IL2CPP のプレイヤーを引数なしで起動し、タイトル → ホーム → 「準備中です。」と 540×960 のウィンドウをユーザーが手で確かめた（2026-11-08。画面 1/6）

### 3.4 `7000.0.0a23` に上げようとして、`a12` に戻した（2026-12-08）

Unity Hub に `a12` が無く、`a23` で開いてプロジェクトが上がった。コンパイルが通らず、`a12` に戻した（ユーザーの判断。`a23` での変更は捨てた）。`a23` に上げるときは、下のことから始める。

**`a23` で変わったこと**

- スクリプトを MSBuild で組む。Unity が `*.gen.csproj`（asmdef ごと。`shared/` の各パッケージの中にも作る）・`*.gen.props`・`client/uta/Main.EntryPoint.csproj`・`client/uta/global.json`・`client/uta/NuGet.config`（Editor の絶対パスを含む）・`shared/*/Library/` を生成する。`.gitignore` に足す
- 対象のフレームワークと C# の版は `net10.0`・`LangVersion latest`（C# 14）。エディター用もランタイム用も同じ（`Library/MSBuild/UnityProps/Common/TargetFramework.props`）。IL2CPP がこれを通すかは確かめていない
- `shared/Uta.Shared.Domain` の隣に `Uta.Shared.Domain.gen.csproj` ができるので、`dotnet build shared/Uta.Shared.Domain`（フォルダを渡す）は `MSB1050` で失敗する。`.csproj` を直接渡す
- `unity` CLI が PATH から消えていた。Unity CLI 1.3.0 を入れ直した（`irm https://public-cdn.cloud.unity3d.com/hub/prod/cli/install.ps1 | iex`、`UNITY_CLI_CHANNEL=beta`）。`com.unity.pipeline` は 1.0.1 に上がった

**コンパイルを止めたものと、試した対処**

| 原因 | エラー | 対処 |
|---|---|---|
| ルートの `NuGet.config` の `packageSourceMapping` が、Unity の足す `Unity Source` から SDK を取らせない | `指定された SDK 'Unity.EntryPoint.Sdk' は見つかりませんでした` | `Unity.Sdk`・`Unity.EntryPoint.Sdk`・`Unity.Test.Sdk` を `Unity Source` に割り当てて通った |
| ルートの `Directory.Packages.props`（Central Package Management）が、`client/uta` の下のプロジェクトにも効く | YetAnotherHttpHandler の `.csproj` で `NU1008` | `client/uta/Directory.Packages.props` で `ManagePackageVersionsCentrally` を `false` にして通った |
| `Assets/Packages`（NuGetForUnity）が無かった | MasterData で `MessagePack`・`MasterMemory` が見つからない | `dotnet dnx NuGetForUnity.Cli --version 4.5.0 --yes --allow-roll-forward -- restore client/uta`（CLI は .NET 9 向けなので roll-forward が要る）。CLI が書く `.dll.meta` は `PluginImporter` の version 1 で、`a23` は「minimum (2)」と警告する |
| a23 はパッケージの中の `.csproj` も組む対象に入れる。YetAnotherHttpHandler 1.11.7 は NuGet 用の `YetAnotherHttpHandler.csproj`（`Microsoft.NET.Sdk`）を同梱し、`Unity.Sdk` の `PackagePropsOutputFile` が決まらない | `The value cannot be an empty string. (Parameter 'path')`（`PackageInfoPropsGenerator`） | fork（`chinpanGX/YetAnotherHttpHandler` の `uta/unity7`、`9e68aee`）で `.csproj` を外して通った。上流の 1.11.7 は同梱のまま |
| C# 14・net10 で ZLinq の DropIn が `allows ref struct` などを使うコードを出すが、`packages.config` の ZLinq が `netstandard2.1` 版 | CS9244・`FromSpan<>` が無い（728 件） | ZLinq の `targetFramework` を `net10.0` にして通った |
| `Uta.Shared.Domain.Testing`（testables）に `[assembly: UnityEngine.TestTools.PlayModeTests]` が足されるが、asmdef が `noEngineReferences: true` | `UnityEngine` が見つからない | `noEngineReferences` を `false` にした（その後の結果は見ていない） |
| `com.unity.ai.inference` 2.6.1・`com.unity.ai.assistant` 2.21.0-pre.1 が net10 と合わない（`SkipLocalsInit`・`PriorityQueue` の名前の衝突など） | CS0104・CS1061・CS8030 | どちらも Uta のコードは使っていないので、manifest から外した |
| MessagePack-CSharp 3.1.12 の Unity のパッケージ（`Extension/UnsafeBlitFormatter.cs` の 75 行目）が C# 14 の `Span` の変換規則で通らない | CS0029 `ReadOnlySpan<byte>` → `Span<byte>` | **未解決**。v3 系（`v3.x` ブランチ）でも直っていない |

- `Unity.Sdk` は、パッケージの中のプロジェクトでは `Directory.Build.props` を読まない（`CurrentPackageName` があるとき）。パッケージのアセンブリだけ `LangVersion` を下げる手は使えない
- MessagePack v4.0.0 は API を作り直した版で（移行ガイド `doc/migrating_v3-v4.md`）、MagicOnion の最新 7.12.0 も `MessagePack 3.1.12` に依存する。MagicOnion が v4 に対応するまで v4 には上げられない（MasterMemory は 4.0.0 が v4 対応）
- `a23` に上げる道は 2 つ: MessagePack-CSharp 3.1.12 を fork して 75 行目を `MemoryMarshal.Cast<T, byte>(result.AsSpan())` に直す、または MagicOnion の v4 対応を待つ。どちらでも、C# 14 を使うなら `client/`・`shared/` の C# 9 の規約を変える ADR が要る（[ADR 0006](../decisions/0006-adopt-unity-7-early.md)）

### 3.5 依存パッケージの Unity 7 対応の調査（2026-12-25）

Web と GitHub で調べた結果。版の対応状況は、手元では確かめていない。依存パッケージは、ブランチを分けて少しずつ上げる（ユーザーの決定。2026-12-25）。

| パッケージ | 調べたこと |
|---|---|
| VContainer 1.20.0 | PR #881 で code reload に対応した。作者が `7000.0.0a23` でテストし、b1 でも確認した |
| UniTask 2.5.12 | PR #776 が `7000.0.0a22` と b2 のコンパイルを確認し、`SYSLIB0054` の警告を消した。code reload 用の後始末は入っていない |
| MessagePack | 3.1.13 にも、`a23` で CS0029 になった `UnsafeBlitFormatter.cs` の行が残っている。4.1.2 の Unity パッケージには、このファイルが無い |
| MagicOnion 8.0.0-preview.1・MasterMemory 4.0.0 | どちらも MessagePack 4.0.0 に依存する |
| YetAnotherHttpHandler 1.11.7 | `.csproj` を同梱したまま |
| ZLinq・NuGetForUnity | ZLinq の Issue #280 と NuGetForUnity の Issue #768 は open |
| Unity | 最新の beta は `7000.0.0b2` |

3.4 は「MagicOnion が v4 に対応するまで MessagePack v4 に上げられない」と書いた。MagicOnion 8.0.0-preview.1 が v4 に依存するので、3 つを同時に上げる道ができた。

## 4. 警告・注意

- **IL2CPP のプレイヤーのビルドはメモリを多く使う**（2026-11-17）。Test Runner のテスト用のプレイヤー（開発ビルド）で、16 GB の PC で Editor を 2 つ開いたまま回すと、IL2CPP の変換が `OutOfMemoryException` で落ちた。ビルドの前に、使っていない Editor を閉じて空きを 4 GB 以上にする
- Unity のログの警告（エラーではない）:
  - `UAL0010`・`UAL0013`: 静的フィールドを持つ型に `AutoStaticsCleanup` などの属性が要る（`shared/Uta.Shared.Domain` の `CardDefinition`、Supplement・UnityScreenNavigator の複数の型）。Uta のコードは値が変わる static の状態を持たない（CLAUDE.md）。警告が出ている `CardDefinition` の static は不変の値
  - `CS8632`: MagicOnion.Client.Unity の nullable の注釈
  - 基盤のテスト用の asmdef（`Tests/EditMode`）は、`Assets/` の外にあるのでコンパイルされない
  - `com.unity.ai.assistant`（もとから入っているパッケージ）が `NullReferenceException` を出す（`SessionSlice.cs`）。取り込みとは関係ない
  - `CrashReporter::UploadInsightsStackTraceContent should only be called from the main thread`。Editor 内部のもの
- **`Application.identifier` を変えると、保存済みのアカウントのファイルが読めなくなる（`account corrupted`）**。`EncryptedFileAccountStore` がこの値から鍵を作るため。Windows のプレイヤーでは `Application.identifier` が空になり、起動で `Key source must not be null or empty` になったので、Uta は鍵の元を固定の値 `AppInfo.AccountKeySource`（`Uta.Client.AccountKey.v1`）にした（ユーザーの判断。2026-11-01）。変えたら、端末のアカウントのファイル（`persistentDataPath` の `account-<サーバーの URL>.dat`）を消す
- **Unity 7 の uGUI 7.0.0 には TMP の Essential Resources の取り込み（窓とメニュー）が無い**。既定のフォント・シェーダー・TMP Settings はパッケージに同梱され、プロジェクトの TMP Settings（`Assets/TextMesh Pro/Resources/TMP Settings.asset`）は Editor のスクリプトで作る（`TmpSettingsBuilder`。[計画](../../plans/2026-11-07-client-prefabs-common.md)）
- `ProjectSettings.asset` の `applicationIdentifier` は、もう鍵に使わない（上）
- **起動の流れ**: この計画で作ったのは、[screen-design.md](screen-design.md) 4章の「1. 認証（端末の登録・トークンの発行）」だけ。画面は順 7 の計画（[2026-11-03-client-screens-foundation.md](../../plans/2026-11-03-client-screens-foundation.md)）で Prefab に作り直した。診断は `-uta-quit-after-check` のときだけ（`TitleDiagnostics`）
- **`unity` CLI（Editor を操作する）の使い方**（動いたもの）: `unity status`（`--until-ready`）、`unity recompile --format json`、`unity command package resolve`、`unity command console get --tail N --level error|warning --format json`、`unity command editor.playmode start|stop`、`unity command eval '<C#>'`（`return` が要る）。`unity command` の名前は、`group name` ではなく、`editor.playmode start` のように `.` でつなぐ形もある（`unity list` で確認する）
- **EditMode のテストは、Editor を開いたまま `unity command --timeout 300 eval` で `TestRunnerApi` を呼んで回す**（2026-11-08。Editor を閉じない運用。ユーザーの判断）。結果は Test Framework の内部の `UnityEditor.TestTools.TestRunner.CommandLineTest.ResultsSavingCallbacks`（`ScriptableObject`。public フィールド `m_ResultFilePath` に出力先を入れ、`RegisterCallbacks` する）で NUnit の XML に書く（`Temp/uta-test-results.xml`。`Temp/` は `.gitignore` 済み）。`eval` の中では型（class）を宣言できないので、`ICallbacks` を自前で書かずに内部の型をリフレクションで使った。絞り込みは `Filter.groupNames = new[] { "PrefabContractTests" }`（効いた: 7 件だけ走った）。EditMode の全件で約 2 秒。内部の型なので、Test Framework の版が上がると壊れうる
  - **`ExecutionSettings.runSynchronously = true` では `[UnityTest]` のテストが走らない**（2026-11-08。`[UnityTest]` の 13 件が total=0 のまま、全体は 89 件だった）。`runSynchronously = true` なら `Execute` が終わるまで返るのを待てるが、`[UnityTest]`（`UniTask.ToCoroutine` で書いた非同期のテスト。`PlayerUseCaseTests` など）を含めて回すには使えない
  - **`[UnityTest]` を含めて回すには、`runSynchronously` を付けずに `Execute` する**。`eval` は `started` を返してすぐ終わり、テストはそのあと Editor の中で走る。終わると結果のファイルができるので、**`Temp/uta-test-results.xml` ができるのを待ってから読む**（先頭で古い結果のファイルを消しておく）。このときは `UnregisterCallbacks` を呼ばない（`Execute` の直後に呼ぶと、走り終わる前に結果を書くコールバックが外れるとみられる。推測）。この形で 102 件が通った（2026-11-08）。下がこの形の全文（`client/uta` で実行）
  ```
  unity command --timeout 300 eval 'var path = System.IO.Path.GetFullPath("Temp/uta-test-results.xml"); if (System.IO.File.Exists(path)) System.IO.File.Delete(path); var api = UnityEngine.ScriptableObject.CreateInstance<UnityEditor.TestTools.TestRunner.Api.TestRunnerApi>(); var t = typeof(UnityEditor.TestTools.TestRunner.Api.TestRunnerApi).Assembly.GetType("UnityEditor.TestTools.TestRunner.CommandLineTest.ResultsSavingCallbacks"); var cb = (UnityEditor.TestTools.TestRunner.Api.ICallbacks)UnityEngine.ScriptableObject.CreateInstance(t); t.GetField("m_ResultFilePath", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance).SetValue(cb, path); api.RegisterCallbacks(cb); var filter = new UnityEditor.TestTools.TestRunner.Api.Filter { testMode = UnityEditor.TestTools.TestRunner.Api.TestMode.EditMode }; api.Execute(new UnityEditor.TestTools.TestRunner.Api.ExecutionSettings(filter)); return "started";'
  ```
  結果は `Temp/uta-test-results.xml` の `<test-run … total= passed= failed=>` と、`result="Failed"` の `<test-case>` の `<message>` で見る
- **PlayMode のテストも、Editor を開いたまま `TestRunnerApi` で回す**（2026-11-16。[計画](../../plans/2026-11-16-client-playmode-tests.md)）。テストは `Assets/Tests/PlayMode`（`Uta.Client.Tests.PlayMode`）。サーバーが要らないものは `[Category("Smoke")]`、ローカルのサーバー（`http://localhost:5000`）が要るものは `[Category("Server")]`。結果は `Temp/uta-playmode-results.xml`。`client/uta` で、Bash で回す:
   1. 未保存のシーンが無いことを確かめる（`True` なら止まり、保存か破棄を頼む。Play に入るときの保存の確認で止まるため）:
   ```
      unity command eval 'return UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty;'
      
   ```
   2. 前の Play の USN の static（`PageContainer.Instances`・`ModalContainer.Instances`）が残っていれば、ドメインを読み直して捨てる。出力の `"result":"uta-clean"` なら読み直さない。`"result":"uta-dirty"` なら下の 2 行を回す（2 行目は `uta-clean` に変わるまで待つ。`unity status --until-ready` はリロードが始まる前の ready で返ることがあるので使わない）:
   ```
      unity command eval 'return UnityScreenNavigator.Runtime.Core.Page.PageContainer.Instances.Count + UnityScreenNavigator.Runtime.Core.Modal.ModalContainer.Instances.Count == 0 ? "uta-clean" : "uta-dirty";'
      
   ```
   ```
      unity command eval 'UnityEditor.EditorUtility.RequestScriptReload(); return "ok";'
      timeout 180 bash -c 'until unity command eval '"'"'return UnityScreenNavigator.Runtime.Core.Page.PageContainer.Instances.Count + UnityScreenNavigator.Runtime.Core.Modal.ModalContainer.Instances.Count == 0 ? "uta-clean" : "uta-dirty";'"'"' 2>/dev/null | grep -q '"'"'"result":"uta-clean"'"'"'; do sleep 2; done'
      
   ```
   3. テストを始める（`Smoke` だけ。全部は `, categoryNames = new[] { "Smoke" }` を消す。`assemblyNames` は消さない）。`started` でなければ `unity status --until-ready` のあと 1 回だけ回し直す:
   ```
      unity command --timeout 300 eval 'UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene = null; var path = System.IO.Path.GetFullPath("Temp/uta-playmode-results.xml"); if (System.IO.File.Exists(path)) System.IO.File.Delete(path); var api = UnityEngine.ScriptableObject.CreateInstance<UnityEditor.TestTools.TestRunner.Api.TestRunnerApi>(); var t = typeof(UnityEditor.TestTools.TestRunner.Api.TestRunnerApi).Assembly.GetType("UnityEditor.TestTools.TestRunner.CommandLineTest.ResultsSavingCallbacks"); var cb = (UnityEditor.TestTools.TestRunner.Api.ICallbacks)UnityEngine.ScriptableObject.CreateInstance(t); t.GetField("m_ResultFilePath", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance).SetValue(cb, path); api.RegisterCallbacks(cb); var filter = new UnityEditor.TestTools.TestRunner.Api.Filter { testMode = UnityEditor.TestTools.TestRunner.Api.TestMode.PlayMode, assemblyNames = new[] { "Uta.Client.Tests.PlayMode" }, categoryNames = new[] { "Smoke" } }; api.Execute(new UnityEditor.TestTools.TestRunner.Api.ExecutionSettings(filter)); return "started";'
      
   ```
   4. 結果のファイルを待って読み、Play を抜け切るまで待つ:
   ```
      timeout 600 bash -c 'until [ -f Temp/uta-playmode-results.xml ]; do sleep 2; done' && grep -o '<test-run[^>]*>' Temp/uta-playmode-results.xml
      
   ```
   ```
      timeout 120 bash -c 'until unity command eval '"'"'return UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode ? "uta-playing" : "uta-edit";'"'"' 2>/dev/null | grep -q '"'"'"result":"uta-edit"'"'"'; do sleep 2; done'
      
   ```
   5. 手順 3 で外した `playModeStartScene` を戻す（出力が `Bootstrap`）:
   ```
      unity command eval 'UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>("Assets/Scenes/Bootstrap.unity"); return UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene.name;'
      
   ```
   - **ローカルのサーバーの上げ下げ**（`Server` を回す前後。リポジトリのルートで。`server/.env` と user-secrets の接続文字列が要る）。上げる（最後の行が終了コード 0 なら準備ができた）:
   ```
      docker compose --env-file server/.env -f server/compose.yaml up -d --wait
      dotnet run --project server/Uta.Server -- migrate
      nohup dotnet run --project server/Uta.Server > client/uta/Temp/uta-server.log 2>&1 &
      timeout 180 bash -c 'until grep -q "Now listening on" client/uta/Temp/uta-server.log; do sleep 2; done'
      
   ```
     止める（2 行目が `0` なら止まった。PostgreSQL のコンテナーは止めない。PowerShell の式は単一引用符で渡す）:
   ```
      powershell -NoProfile -Command 'Get-NetTCPConnection -LocalPort 5000 -State Listen -ErrorAction SilentlyContinue | ForEach-Object { Stop-Process -Id $_.OwningProcess -Force }'
      powershell -NoProfile -Command '(Get-NetTCPConnection -LocalPort 5000 -State Listen -ErrorAction SilentlyContinue | Measure-Object).Count'
      
   ```
   - **`playModeStartScene` を外さないとテストが走らない**（2026-11-19）。Editor の拡張 `BootstrapPlayMode` が Play を `Bootstrap` から始めるので、Test Runner の初期化シーンが置き換わり、結果を書かずに Bootstrap → Title の Play が続いた。手順 3 で `null` にし、手順 5 で戻す（戻し忘れても、次のドメインのリロードで `BootstrapPlayMode` が戻す）
   - **`assemblyNames` で絞る**: PlayMode のアセンブリには IL2CPP のプレイヤーで回す `Uta.Client.Tests.SharedDomainReplay` もあり、Editor では `Player_IsIl2CppPlayer` が落ちる
   - **USN の static は、テストの Play を抜けるたびに残る**（`PageContainer.Instances` が 1 件）。残ったまま次を回すと、`PageContainer.set_Interactable` の破棄済みの `CanvasGroup` で `MissingReferenceException` になり、`LogAssert` で落ちる。同じ Play の中で Bootstrap を読み直すのは問題ない（全部の 3 本が 1 回の Play で通る）。`unity command` の出力にはパラメーター（コードの文字列）も出るので、`grep uta-clean` だけだと常に当たって見誤る。必ず `"result":"uta-clean"` で探す
   - かかった時間: 全部の 3 本で約 8 秒、Smoke で約 4〜7 秒（Editor は背面のまま。`runInBackground` は変えていない）
- **Play モードは Editor が前面にないとループが進まない**（2026-11-08。`Time.frameCount` が 1 のままだった）。一時停止して `unity command eval 'UnityEditor.EditorApplication.Step(); return UnityEngine.Time.frameCount;'` を 1 回ずつ呼ぶと、フレームが進んだ。Play で画面の遷移を確かめるときは、この `Step()` で送る。Test Runner の PlayMode のテストは、Editor が背面のままでも進んだ（2026-11-19。`runInBackground` は 0 のまま）
- **Enter Play Mode Options でドメインのリロードを切っているので、static の値が Play をまたいで残る**（2026-11-09）。基盤の UnityScreenNavigator の static（コンテナーの一覧）に前の Play の破棄済みのものが残り、2 回目の Play の Push が例外になった。`EditorUtility.RequestScriptReload()` で直る。2026-12-25 にも、VContainer 1.20.0・UniTask 2.5.12 と、元の版の両方で再現した（`PageContainer.Instances` に 1 件残り、`CanvasGroup` の `MissingReferenceException` で Title に着かない）。新しい版で、2 回の Play の間に `PageContainer.Instances` と `ModalContainer.Instances` を空にすると、2 回目も Title から Home まで進んだ。Uta のコードは値が変わる static の状態を持たない（CLAUDE.md の C# コーディング規約）
- `unity test --mode EditMode`（2026-11-08 に 1 回だけ試した。以後は使わない）: 同じプロジェクトを開いた Editor があると、`プロジェクトは実行中のエディター（PID …）で既に開かれています` で終了コード 6。`unity close .`（保存せずに閉じる。終了コード 0、`graceful`）のあとは終了コード 0 で、プロジェクトの直下に `test-results.xml` を書いた（約 2 分。Editor の起動を含む）。`unity close` の前の `eval` の `AssetDatabase.SaveAssets` は 30 秒でタイムアウトした（閉じるのは通った）。`unity open .` は終了コード 0 で、直後の `unity status --until-ready` には出ず、もう一度 `unity open .` を実行したあと ready になった（1 回目で起動が間に合わなかっただけかは未確認）。`--filter` は試していない
- **Prefab の生成**（2026-11-08。[計画](../../plans/2026-11-07-client-prefabs-common.md)）: Editor を開いたまま `unity command eval 'return Uta.Client.Editor.Prefabs.PrefabBuildCommands.BuildAll();'` で Editor のスクリプトの静的メソッドを呼び、Prefab を作れた（`built 10`）。Editor が閉じているとき用のバッチの入口 `Unity.exe -batchmode -nographics -projectPath client/uta -executeMethod Uta.Client.Editor.Prefabs.PrefabBuildCommands.BuildAllBatch -logFile <ログ>` は、終了コード 0 を 1 回確かめた。`BuildAll` のたびに `NotoSansJP-Regular SDF.asset` のマテリアルの `_ScaleRatioA`・`_ScaleRatioC` が変わり、`FontAssets.ClearDynamicData()` では戻らないので、差分は `git restore` で戻す
- Unity のバッチモードでビルドするときは、Editor が同じプロジェクトを開いていると競合する。別のワークスペース（`../Uta-wt/<名前>`）に worktree を作り、`Assets/Packages/` のコピーをしてから回す

## 5. 次にやること

- Android / iOS の実機ビルド（3.3）。Android の手順と決めごとは [build-ci.md](build-ci.md)、Android は LAN 内のサーバーにつないで確かめる（[build-ci.md](build-ci.md) 4章）
- 3.3 の `ApiCore` の再送・エラー詳細のトレーラーの IL2CPP の確認
- `7000.0.0a23` 以降への版上げ（3.4）。MessagePack-CSharp の C# 14 の問題を片付けてから
- MessagePack 4.1.2・MagicOnion 8.0.0-preview.1・MasterMemory 4.0.0 への版上げ（3.5）。互いに依存するので同時に上げる
- 続けて 2 回 Play に入れるように、UnityScreenNavigator の static を Play の開始で空にするか（4章）。共通基盤の変更になる
