---
title: 画面・遷移・クライアントの層（実装設計書 画面設計編）
status: draft
updated: 2026-12-26
---

# 画面・遷移・クライアントの層（実装設計書 画面設計編）

実装設計書（4編）の4編目。クライアントの Presentation 層にあたる、画面・遷移・起動フローを定める。前提は [repository-layout.md](repository-layout.md)。

- 各画面は、呼ぶ API（[api-design.md](api-design.md)）と、使うマスタ（[masterdata-pipeline.md](master/masterdata-pipeline.md)）に機能ID付きで対応づける
- 画面のワイヤー・見た目はこのページには書かない。[overview/screen-wireframes.md](../overview/screen-wireframes.md)（叩き台）に置く。**画面名・文言は仮称**（[ADR 0001](../decisions/0001-ip-policy.md)）

## 凡例

- **[決定]**: CLAUDE.md・accepted の ADR で決まっていること
- **[Uta案]**: この叩き台の提案
- 推測は「推測」と明記する

## 決まっていること

- 対象は Android / iOS / Windows [決定]
- クライアントはサーバー権威のもとで、表示と入力を担う [決定。[CLAUDE.md](../../../CLAUDE.md)]
- **画面は uGUI + `UnityScreenNavigator`** で作る [決定。[ADR 0009](../decisions/0009-client-stack.md)]
- **DI は VContainer、非同期処理は UniTask** [決定。ADR 0009]
- **画面は縦向き**。Windows は縦長のウィンドウで動かす [決定。ADR 0009]
- **シーンは Bootstrap / Title / Home / Produce の 4 つ**。Bootstrap が起動の起点。Title でスタートをタップすると、サインアップ・サインインの通信をする [決定。2026-11-03。ユーザーの判断。7章]
- クライアントは `Uta.Shared.Domain` を、使用可否の判定と予測の表示まで使う。シードは持たない [決定。[ADR 0008](../decisions/0008-shared-domain-and-onion.md)]

## 1. Presentation 層の構成 [Uta案]

[repository-layout.md](repository-layout.md) 4章の依存ルールに従う。`Presentation` は `Application` と `Domain` だけを参照し、通信の DTO や `Infrastructure` に触れない。

| 要素 | 役割 | 置き場 |
|---|---|---|
| View | 表示と入力の受け取りだけ。ロジックを持たない | `Presentation/<機能>/` |
| Presenter | View と `Application` のユースケースをつなぐ。状態の表示用への変換 | 同上 |
| 画面の種類 | `UnityScreenNavigator` の概念に合わせる: ページ（全画面）、モーダル、シート | — |
| 組み立て | DI（VContainer）のスコープは `Bootstrap` で組む | `Bootstrap/` |

- 機能ごとのフォルダは機能ID・機能名で切る（例: `Presentation/Gacha/`）
- ユースケースが返す型（表示用の結果）は `Application` が持つ。`Presentation` が DTO を直接受けない

## 2. 画面の一覧 [Uta案]

仮の一覧。名前・分け方はレビューで決める。

| 画面 | 種類 | 機能ID | 呼ぶ API（仮） | 主なマスタ |
|---|---|---|---|---|
| 起動・ロード | ページ | — | RegisterAsync（初回）、IssueTokenAsync、SignUpAsync（初回）、SignInAsync（4章）。マスタは同梱を読む（RPC にしない） | マスタのバイナリ |
| ホーム | ページ | — | サインインで取った所持データ（キャッシュ）を表示。「プロデュース」から再開を選んだら GetState（進行中かは起動時の `SignInAsync` で知る。[api-design.md](api-design.md) 1章） | — |
| ガチャ（一覧） | ページ | GAC-01 | GetGachas | ガチャ、排出率 |
| ガチャ（排出率の表示） | モーダル | GAC-02 | — | 排出率（マスタから生成） |
| ガチャ（結果） | モーダル | GAC-01、GAC-04 | Draw | 育成アイドル、サポートカード |
| 交換 | ページ | GAC-03 | Exchange | 交換pt の設定（MVP では作らない。天井は結合テストで確かめる） |
| 所持一覧 | ページ | IDL-01、SUP-01 | サインインで取った所持データ（リポジトリ） | 育成アイドル、サポートカード |
| 育成アイドルの強化 | ページ | IDL-02 | Train、Awaken | トレーニング・覚醒の設定（MVP では作らない） |
| サポートカードの詳細と強化（レベル上げ・上限解放）は 1 ページ（`SupportDetailPage`。2026-11-09） | ページ | SUP-01〜SUP-03 | LevelUp、LimitBreak | サポートカードのレベル・上限解放の設定（`SupportLevelCost`・`SupportLevelCap`）。MVP で作る（[game-spec.md](../overview/game-spec.md)。2026-11-01） |
| 編成 | ページ | PRD-01 | Start | アイドル、サポートカード、シナリオ（シナリオを選ぶ。レンタル枠の `GetRentalCandidates` は MVP では作らない） |
| 週の行動選択 | ページ | PRD-02 | ChooseWeekAction、GetState | 週構成、行動 |
| レッスン | ページ | PRD-03〜08、PRD-10、SUP-05（未実装） | ExecuteLessonAction、DiscardDrink | スキルカード、レッスンルール、ドリンク、育成アイテム |
| 試験 | ページ | PRD-06、PRD-07、PRD-10、SUP-05（未実装） | ExecuteLessonAction、DiscardDrink | 試験の設定、スコアボーナス、ドリンク、育成アイテム |
| プロデュース結果 | ページ | PRD-13、PRD-11（未実装） | 終了の局面に入った操作のレスポンス（`ExecuteLessonAction` または `DecideExamRetry`）。終わった後の `GetState` は結果を返さない（[produce-domain.md](produce-domain.md) 8章） | 評価の設定 |
| 設定・お知らせ | ページ／モーダル | — | — | — |
| スキルカード獲得 | モーダル | PRD-02、PRD-11（再抽選。未実装） | ResolveCardOffer | スキルカード |
| ドリンクの整理 | モーダル | PRD-10 | DiscardDrink | ドリンク |
| 授業・おでかけ・支給 | ページ | PRD-02、PRD-17 | ChooseWeekAction | 行動、おでかけのイベント（未実装。7.6.1）、ドリンク |
| 相談（未実装。7.6.1） | ページ | PRD-09 | ChooseWeekAction、ExecuteConsultAction | スキルカード、ドリンク |
| カードを選ぶ（未実装。7.6.1） | モーダル | PRD-09、PRD-17 | SelectCard、ExecuteConsultAction | スキルカード |
| 試験結果 | ページ | PRD-06 | DecideExamRetry（再挑戦が残るときだけ。残らないときは結果を出して「次へ」。試験が終わった操作のレスポンスの `ExamResult` を出す） | 試験の設定、育成アイテム |

- MVP で作る画面は [game-spec.md](../overview/game-spec.md) の「画面」が正。「次点」「後回し」の機能（PRD-09〜12、PRD-14〜17、IDL-02、SUP-04〜06、GAC-05〜07）の画面は、その機能を実装するときに足す
- 山札・捨札・除外と、持っている育成アイテムの確認（PRD-08）は、レッスンのページのボタンから開くモーダル（`DeckListModal`。見出しは「アイテム・山札・捨札・除外」。「育成アイテム」と書くとパネルの幅に収まらない）

## 3. 画面遷移 [Uta案]

```
起動・ロード ─▶ ホーム ─┬─▶ ガチャ ─▶ ガチャ結果 ─▶ ガチャ
                        │        └─▶ 交換
                        ├─▶ 所持一覧 ─▶ サポートカードの詳細（強化を含む）
                        └─▶ 編成 ─▶ 週の行動選択 ─┬─▶ レッスン ─┐
                                      ▲           └─▶ 試験    ─┤
                                      └──────────────────────┘
                                      （最終試験の後、または不合格で終わったとき）─▶ プロデュース結果 ─▶ ホーム
```

- 週の行動選択から、授業・おでかけ・支給・相談のページへ進む。おでかけ・相談・「カードを選ぶ」は未実装（7.6.1）
- 進行中のプロデュースがある状態でアプリを起動したら、ホームから**再開**できる（`GetStateAsync` で復元。PRD の「中断・再開」）。アプリのバージョンが変わっていたら、そのプロデュースは破棄されている（[api-design.md](api-design.md) 5章）
- プロデュース中の画面から、確認のダイアログを経て**放棄**できる（`AbandonAsync`）
- 試験の再挑戦（PRD-06）は、試験結果の画面で選び、再び同じ試験へ（合否にかかわらず選べる。[produce.md](../systems/produce.md) 5.1.1）

## 4. 起動フロー [Uta案・推測]

`Bootstrap` が行う。詳細は [server-foundation.md](server/server-foundation.md) と [masterdata-pipeline.md](master/masterdata-pipeline.md) 6章。

1. マスタ [決定。2026-11-01。ユーザーの判断: [計画](../../plans/2026-11-01-masterdata-client-use.md) 7章]: 通信が要らないので**認証の前**に、アプリに同梱したバイナリ（StreamingAssets）を `MasterDataBinary.Read` で読む。あとで Addressables によるダウンロードに移る（[masterdata-pipeline.md](master/masterdata-pipeline.md) 6章）。読めなければ（`SchemaMismatch` を含む）リトライせず、エラーを表示して止まり、認証には進まない（同梱のバイナリは再試行しても同じ結果になる）。`SchemaMismatch` でアプリの更新を促すのは、Addressables に移ったあと
2. 認証: 端末に保存が無ければ端末の登録（`RegisterAsync`）、そのあとトークンの発行（`IssueTokenAsync`）（どちらも `IDeviceService`）。無効・期限切れは1回だけ取り直して再送する（VolTech-MagicOnion の仕様）
3. （サーバーの状態の判定は無い）強制アップデートとメンテナンスは実装しない（[repository-layout.md](repository-layout.md) 10.5）。VolTech-MagicOnion のクライアントは `UPDATE_REQUIRED`・`MAINTENANCE` の受け口を持つが、サーバーは返さないので、Uta の画面は作らない
4. サインアップ・サインイン [決定。2026-11-01。ユーザーの判断。`SyncAsync` を分けた]: 端末の登録をした直後（初回）は `IPlayerService.SignUpAsync`（プレイヤーの作成と初期付与）を呼び、そのあと `SignInAsync`（所持データの全件取得とバージョン違いのプロデュースの破棄。[api-design.md](api-design.md) 1章・5章）を呼ぶ。保存ありの起動は `SignInAsync` だけ。`SignInAsync` が `PLAYER_NOT_CREATED` を返したら、`SignUpAsync` を呼んでから `SignInAsync` をやり直す [決定。2026-11-01。ユーザーの判断]。プロデュースを破棄したと返ってきたら、ホームでダイアログを出して知らせる。受け取った所持データはクライアントがキャッシュする（Domain のリポジトリ `IPlayerRepository`・`IIdolRepository`・`ISupportCardRepository`。2026-11-08。[ADR 0021](../decisions/0021-domain-entities-and-repositories.md)）。実装の経路は [api-design.md](api-design.md) 1章「クライアントの実装」。`Title` の `TitlePresenter` が状態を出し、成功したら `Home` へ進む。プロデュースの破棄の知らせは `HomePresenter` が 1 回だけ出す。マスタの失敗と共通エラーは、いまのシーンの `DialogOpener` のダイアログ（8章）[2026-11-08]
5. ホームへ遷移する

シーンとの対応 [決定。2026-11-03。ユーザーの判断。7章]: 手順 1 は Bootstrap シーン、手順 2〜4 は **Title シーンでスタートをタップしたとき**、手順 5 は Home シーンの読み込み。マスタの読み込みはタップの前（Bootstrap）に済ませる。

Addressables に移ったあとの、更新確認のタイミングは未決。

## 5. 通信とエラーの画面側の扱い [Uta案]

- VolTech-MagicOnion のクライアント（`ApiCore`: 順番待ち、再認証、進行中通知、エラーハンドラー）を使う（組み立ては `ApiClient`。ナビゲーターは `ErrorNavigator`（8章。「ホームへ」の前に所持データを取り直す）、進行中通知は `ApiActivityBridge` → いまのシーンの `BusyIndicator`、エラーハンドラーは `DefaultCommonErrorHandler` と `ErrorDialogView`（いまのシーンの `DialogOpener`）。業務エラーは `ErrorDefinitions` に `Stay` で登録する。2026-11-08）。画面は `ErrorPolicy` に従って、再試行・ダイアログ・タイトルへ戻る、を出し分ける（VolTech-MagicOnion の設計書「クライアント側」）
- 通信中は入力を受け付けない表示（ブロッカー）を出す。進行中通知の受け口は VolTech-MagicOnion のものを使う
- 通信の失敗後の再送は、同じ `x-request-id` で行う。画面側で独自の重複防止はしない
- **日付の更新（12:00 JST）をまたいだとき** [決定。2026-10-31。ユーザーの判断]: VolTech-MagicOnion は日付が変わったあとの RPC に `DATE_CHANGED` を返し、既定の動作はタイトルへ戻る。MVP はこれを受け入れ、変えない。プロデュース中でも状態はサーバーに残っているので、起動の流れ（4章）からホームの「再開」で続ける（[api-design.md](api-design.md) 1章 `SignInAsync`）。ただし `DATE_CHANGED` を受けたあとのサインインは、全件を取り直す

## 6. レッスン・試験画面とドメインの関係 [決定]

- レッスン・試験の画面は、`Uta.Shared.Domain` の効果エンジンで**使用可否の判定と予測値の表示**をする（MVP は下の項目のとおり、使用可否はサーバーの `UsableHand`、予測値は出さない）（PRD-04、PRD-08）。確定はサーバーの結果（[ADR 0008](../decisions/0008-shared-domain-and-onion.md)）
- クライアントはシードを持たないので、ドローなど乱数が絡む結果は予測しない。操作後は、サーバーのレスポンスで画面を確定させる
- 画面（Presenter）は `Uta.Shared.Domain` を直接呼ばず、`Application` の UseCase の IF（`I<機能>UseCase`。[ADR 0022](../decisions/0022-client-external-concretes-in-infrastructure.md)）越しに判定・予測の結果を受け取る。表示の値を作る DtoFactory が、Shared.Domain の状態を持たない式（試験中の見込みの順位 `ProduceFormulas.ExamRank` など）や `ICardCatalog` を読むのはこれに当たらない（効果エンジンの判定・予測ではないため。[lesson の計画](../../plans/2026-11-03-client-screens-lesson.md) 3.2.3。2026-12-05）
- **MVP のカードの使用可否はサーバーが判定して返す** [決定。2026-11-03。ユーザーの判断]: `LessonDto` に `UsableHand`（`bool[]`。`Hand` と同じ長さ・同じ順。`LessonEngine.CanUse` が Ok のとき true）を足す（[server/produce-server.md](server/produce-server.md) 6章）。`LessonDto` から `LessonState` を復元するには持続効果の定義（`EffectDef`）などが足りず、クライアントだけでは判定できないため。ADR 0008 の「クライアントが判定」からは外れるが、確定はサーバー、表示のための判定もサーバーの値を使う、という向きは同じ。クライアントの予測（効果の見込み）は MVP では出さない（[lesson-domain-types.md](lesson-domain-types.md)）
- **ドリンクも、使う前の予測を出さない** [決定。2026-12-24。ユーザーの判断]: 使えるかは局面（レッスン・試験）だけで決め、確定はサーバーが返す

## 7. MVP の画面の実装方針 [決定。2026-11-07]

MVP の画面（[game-spec.md](../overview/game-spec.md) の「画面」）を作る実装計画（順 7。[索引](../../plans/2026-11-07-client-screens-index.md)）が共通して従う方針。型のシグネチャと Prefab の構造は各計画が持ち、このページは「なぜそうするか」と置き場を持つ。シーンの分け方は 8章。

### 7.1 画面は Prefab で作る。Prefab は Editor のスクリプトで生成する [決定。2026-11-07。ユーザーの判断]

- 画面（ページ・モーダル）と共通部品は **Prefab**。Prefab は Sonnet が YAML で手書きせず、**Unity Editor を unity-cli で動かして、C# の Editor スクリプト（`Scripts/Editor/Prefabs/`）で生成し、保存する**。生成された `.prefab`・`.meta` をコミットする。スクリプトは冪等（再実行すると同じ Prefab ができる）にする。Editor で手作業した修正は、生成スクリプトに戻す（戻さないと次の再生成で消える）
- C# は GameObject を組み立てない。View は Prefab のルートに付く MonoBehaviour（`PageBase`／`ModalBase` を継承）で、子の参照を `[SerializeField]` で持つ。参照は生成スクリプトが `SerializedObject` で代入する。参照が欠けていないことは EditMode のテスト（`PrefabContractTests`: 全 Prefab を読み、必須の参照が `null` でないこと）で確かめる
- Unity の Editor が開いていない環境では、Prefab の生成・確認はできない。計画のタスクは「確認できていない」と書き、ユーザーに実行を頼む（推測で「通った」と書かない）

### 7.2 Prefab の読み込みは Addressables [決定。2026-11-07。ユーザーの判断]

- 画面の Prefab は Addressables のグループ `Screens` に入れる。アドレスは Prefab の名前（例 `HomePage`）。登録は Editor のスクリプト（`AddressableAssetSettings` の API）が行う。`PageContainer`／`ModalContainer` の `AssetLoader` は USN の `AddressableAssetLoader`
- **アドレス・グループ・ラベル・ロードと解放** [Uta案]: グループは `Screens` の 1 つ（MVP。画面数が増えたら機能ごとに分ける）。アドレスは Prefab の名前そのまま（`HomePage`、`GachaRatesModal`）で、Presenter の `[AssetAddress(nameof(HomePage))]` と同じ文字列。ラベルは付けない。ロードと解放は USN のコンテナー（`AddressableAssetLoader`）が Push／Pop で行い、Presenter・View は `Addressables` の API を呼ばない。リスト行などの共通部品の Prefab は Addressables に入れず、View の `[SerializeField]` で直接参照する（画面の Prefab と一緒にビルドされる）。Editor のスクリプトが、`Assets/Prefabs/Screens/` の Prefab を `Screens` グループにアドレス付きで登録する
- 基盤の `IScreenNavigator`（Presenter 駆動。`[AssetAddress("HomePage")]` のキーがアドレスになる）をそのまま使う
- プレイヤーのビルドの前に `AddressableAssetSettings.BuildPlayerContent()` を実行する（`BuildCommands.BuildWindowsIl2Cpp` の先頭に足した。ビルドターゲットが `StandaloneWindows64` でなければ止める。Addressables の設定の `BuildAddressablesWithPlayerBuild` は `DoNotBuildWithPlayer`）
- **確かめたこと**（2026-11-08。[P1 の計画](../../plans/2026-11-07-client-prefabs-common.md) のタスク 1・6。[unity7-evaluation.md](unity7-evaluation.md) 2章）: Addressables 4.1.2 で、`Screens` グループの作成と Prefab の登録（`AddressablesSetup`）、Editor の Play での `AddressableAssetLoader` 経由の `PageContainer.Push`、`BuildPlayerContent`（`result.Error` が空）、Windows の IL2CPP のプレイヤーでの `Push` が通った。Play とプレイヤーは使い捨てのスパイク（専用シーン。プレイヤーは `-batchmode -nographics` で終了コード 0、コンソールのログで判定）。`BuildCommands` に足した `BuildPlayerContent` は、Editor の `eval` で単体を実行して `result.Error` が空だった
- **未確認**: `BuildPlayerContent` を足したあとの `Uta.exe` の IL2CPP のビルドと `-uta-quit-after-check`（Prefab を足すだけの計画ではビルドを確かめない。ユーザーの判断。2026-11-08）。画面の Prefab を基盤の `IScreenNavigator` から読む本番の経路（C# の計画で確かめる）

### 7.3 文字は TextMeshPro + 日本語のフォントアセット [決定。2026-11-07。ユーザーの判断]

- 文字は TextMeshPro。フォントは **Noto Sans JP（SIL Open Font License 1.1）**。フォントのアセットは**作成済み**（ブランチ `claude/noto-sans-jp-font`、コミット `a86f436`。PR #29 で main に入った）: `client/uta/Assets/Fonts/NotoSansJP/` に静的な ttf（Regular・Bold）、`OFL.txt`（ライセンス文）、TMP の動的 SDF のフォントアセット `NotoSansJP-Regular SDF.asset`・`NotoSansJP-Bold SDF.asset`（Atlas Population Mode = Dynamic で全部の漢字を事前に焼かない。Multi Atlas、サンプリング 48、パディング 5、アトラス 1024、Clear Dynamic Data On Build 有効）。可変フォントは TMP の Dynamic が wght 軸を扱わないので使わない
- 文字は Regular のアセット、**太字は Bold のアセット**を使う（TMP の疑似太字 `FontStyles.Bold` は使わない）
- **フォントの読み込みはシリアライズ参照**: `TMP_Text.font` は生成スクリプトが Prefab に入れる参照で持つ。TMP の既定のフォントも Regular のアセット。フォントは Addressables に入れない（Addressables に入れるのは画面の Prefab だけ。フォントは Prefab・シーンから参照されてビルドに入る）
- Editor で文字を描くと動的アセットのアトラスに字が足され `.asset` が変わる。Prefab の生成の最後に動的データを空に戻し、残った差分はコミットしない（コミットするアセットはアトラスが空）
- Unity 7（uGUI 7.0.0）は TMP の Essential Resources の取り込みが無い（既定の設定・シェーダーがパッケージに同梱）。そのため取り込みはせず、プロジェクトの TMP Settings（`Assets/TextMesh Pro/Resources/TMP Settings.asset`）を Editor のスクリプトで作り（無ければ）、既定のフォントを Regular のアセットにする
- 確かめてあること（フォントの作業。Editor）: `com.unity.ugui` 7.0.0 に TMPro の型がある、`Assets/` に `TextMesh Pro` フォルダが無くても `Shader.Find("TextMeshPro/Distance Field")` が見つかる、アセットのシェーダーは `TextMeshPro/Mobile/Distance Field`、日本語 15 文字がアトラスに載る
- **確かめたこと**（2026-11-08。[P1 の計画](../../plans/2026-11-07-client-prefabs-common.md) のタスク 1 のスパイク。[unity7-evaluation.md](unity7-evaluation.md) 2章）: 手を入れる前はプロジェクトの TMP Settings が無く、既定のフォントはパッケージ同梱の `DefaultFont` だった。`TmpSettingsBuilder` が同梱の設定を複製して作り、既定のフォントを `NotoSansJP-Regular SDF` にできた。Editor の Play と Windows の IL2CPP のプレイヤー（`-batchmode -nographics`）の両方で、`TMP_Text` の日本語について `font.HasCharacters` が Regular・Bold とも true だった（コンソールのログで判定）
- **未確認**: 画面で豆腐にならないかを目で見る確認（Game ビュー、プレイヤーを引数なしで起動。手動で、まだ行っていない）。Android・iOS の実機
- アプリ内のライセンス表示の画面は MVP では作らない（ストアに出すときに作る。ユーザーの確認待ち）

### 7.4 Presentation の部品と置き場 [Uta案]

| 要素 | 置き場 | 役割 |
|---|---|---|
| Prefab | `Assets/Prefabs/Parts/`（共通部品）、`Assets/Prefabs/Screens/<機能>/`（画面） | 7.1 のとおり。画面の Prefab の中に部品の Prefab をネストして置く。共通部品は 10 個: `Label`・`Button`・`Panel`・`ListRow`・`Header`・`Tab`・`TabBar`・`Dialog`・`BusyBlocker`・`UiRoot`（[P1 の計画](../../plans/2026-11-07-client-prefabs-common.md) 3.4）。画面の Prefab と `Dialog` を Addressables の `Screens` に登録する（`Dialog` は USN の Overlay に出すので、アドレスは `Dialog`。2026-11-09）。ほかの部品は画面の Prefab にネストし、`UiRoot` はシーンに置く（登録しない）。画面の Prefab: `Title/TitlePage`・`Home/HomePage`・`Gacha/GachaPage`・`GachaRatesModal`・`GachaResultModal`・`Owned/OwnedPage`・`SupportDetailPage`（[P2 の計画](../../plans/2026-11-07-client-prefabs-screens-a.md) 3.2。フィールドと子の対応は同 3.3）。行の Prefab（`Parts/`。登録しない）: `GachaRateHeadingRow`・`GachaRateRow`・`GachaResultRow` |
| 生成スクリプト | `Scripts/Editor/Prefabs/` | 部品・画面ごとに 1 クラス。共通の補助（`PrefabBuildUtil`）を使う。入口は `PrefabBuildCommands`（メニュー `Uta/Prefabs/Build All`、`unity command eval` から呼ぶ `BuildAll()`）。生成クラスは `IPrefabBuilder` を実装すれば Build All に入る（`TypeCache` で集め、`Order` の順に作る） |
| View | `Presentation/<機能>/` | Prefab のルートに付く `PageBase`／`ModalBase` の派生。表示と入力の受け取りだけ。ロジックを持たない |
| Presenter | 同上 | View と `Application` の UseCase の IF をつなぐ（基盤の `IPresenter`。コンストラクターで具象の View を受け、テスト用に `IXxxView` を受ける 2 つ目のコンストラクターを持つ） |
| UseCase | IF は `Application/<機能>/`、具象は `Infrastructure/<機能>/` | Application に UseCase の IF `I<機能>UseCase` とその出力の型を置き、外部に触れる具象 `<機能>UseCase` は Infrastructure に置く（`I<機能>Service` を直接呼び、DTO を static の `<名詞>Mapper` で詰め替え、リポジトリに書く。通信のポート・ゲートウェイは作らない。[ADR 0022](../decisions/0022-client-external-concretes-in-infrastructure.md)。例: `IPlayerUseCase`・`PlayerUseCase`）。`Presentation` は `Infrastructure` に触れない |
| 組み立て | 各シーンの `LifetimeScope`（8章） | シーンの `UiRoot` と、そのシーンの入口・補助を登録する（`SceneUiInstaller.Install` が、`InstallScreens`（`UiRoot` のコンテナー・`IScreenNavigator`・`DialogOpener`）と `PageStack`・`SceneUiActivation` を登録する）。**Presenter はどのスコープにも登録しない**（Presenter の `[AssetAddress]` で、基盤の `IScreenNavigator` が Push のたびにシーンのスコープの子スコープで解決する）。UseCase の具象（IF で登録）・リポジトリ（書き込みと読み取り専用の 2 つの IF で同じインスタンス）は Bootstrap のルートのスコープ |

**Presenter の書き方の正**は [画面の土台の計画](../../plans/2026-11-03-client-screens-foundation.md) 3.3 とする。

- **遷移**: ホーム（またはシーンの最初のページ）を底にする。局面ごとの切り替えは、いまのページを `Pop` してから次を `Push`（`Replace` は作らない: USN の `stack: false` は「積むページ自身を履歴に残さない」意味で、前のページを消すものではない）。ホームへ戻るときは上のページ・モーダルを全部 `Pop`
- **Presenter の作法**: 購読は `InitializeAsync`、解除は `Dispose`。実行中フラグは `finally` で戻す。テストが await できるよう、処理は公開の `UniTask` メソッドにする
- **命名**: Prefab 名 = View の型名（`HomePage`）。子の GameObject は役割の PascalCase（`BackButton`、`TitleText`、`ListContent`）。部品の Prefab も接頭辞を付けず、役割の名前にする（`Button`・`Label`・`Panel`。View の型は Prefab 名 + `View`: `ButtonView`）。部品に `Uta` 接頭辞は付けない [決定。2026-11-07。ユーザーの判断]

#### 7.4.1 テストの偽物と詰め替えの規約 [[ADR 0022](../decisions/0022-client-external-concretes-in-infrastructure.md) の「影響・リスク」。2026-11-08]

UseCase の具象を Infrastructure に置くと、手順のテストが MagicOnion の `IService<T>` のメンバー・基盤のエラーの表し方・DTO の形の 3 つに結合する。重さを抑えるため、次の形にそろえる。

- **偽のサービスは機能ごとに 1 つ（`Fake<機能>Service`）**。テストのアセンブリ（`Uta.Client.Tests.EditMode`）の `Tests/EditMode/Fakes/` に public で置いて使い回す。返す値の Queue と、呼び出しの記録を持つ。`IService<T>` の `With…` は `this` を返す（`WithHandledCodes` の実体が `WithHeaders` を呼ぶため）。`WithHost` だけ `NotSupportedException`。失敗は基盤の `FakeRpcErrors.ApiFailureResult<T>`（VolTech-MagicOnion の Unity パッケージの `Runtime/Client/Testing`）で作った `UnaryResult<T>` を返し、偽物のメソッドから同期で例外を投げない。実例: `FakePlayerService`（`SignUpResults`・`SignInResults` の Queue、`Calls`、積み方の補助 `Ok<T>`・`Fail<T>`）
- **Presenter のテストの偽物は `Fake<機能>UseCase`**。同じくテストのアセンブリに置く。返す値の Queue の要素は `Func<UniTask<T>>` にし、本物の具象が行う副作用（状態の型・リポジトリへの書き込み）と例外は、テストが積む `Func` の中で再現する。偽そのものは状態の型・リポジトリに書かない。例外: 状態の型に書くだけのメソッド（`IProduceUseCase.MarkExamResultShown()` など）は、偽が受けた状態の型に書いてよい
- **DTO → Application・Domain の型の詰め替えは、static の純粋な関数（`<名詞>Mapper`）に分け**、詰め替えのテストを手順のテストと別に持つ。実例: `PlayerMapper` と `PlayerMapperTests`、手順は `PlayerUseCaseTests`（リポジトリは本物のメモリの実装を使う）
- 非同期の手順のテストは `[UnityTest]` と `UniTask.ToCoroutine` で書く（`PlayerUseCaseTests`）。回すときは `runSynchronously` を付けない（付けると `[UnityTest]` が走らない。[unity7-evaluation.md](unity7-evaluation.md) 4章）
- 偽物は `ApiCore` を通らないので、`WithHandledCodes` に載せたコードを `ApiCore` が共通ハンドラーに回さないことは、手順のテストでは確かめない（基盤のテストと、実機相当の確認で見る）

### 7.5 通信・状態・マスタの扱い [Uta案]

- **所持データのキャッシュ**: Domain のリポジトリ（`IPlayerRepository`・`IIdolRepository`・`ISupportCardRepository`。読むだけの使い手には `IReadOnly<名詞>Repository` を渡す。[ADR 0021](../decisions/0021-domain-entities-and-repositories.md)）。サインインの応答で `IPlayerUseCase` の具象が 3 つとも置き換える（プレイヤーは `Upsert`、アイドル・サポートカードは `Clear()` のあと `Upsert(IReadOnlyList<T>)`）。エンティティは、サーバーが採番する ULID を `UniqueId`（`string`）、マスタの ID を `MasterId`（`int`）として持つ（`PlayerEntity` は `UniqueId` だけ、`IdolEntity`・`SupportCardEntity` は両方）。1 件を引く・置き換える・消すのは `UniqueId` で行い（`IReadOnlyIdolRepository.Find(string uniqueId)`、`IIdolRepository.Upsert` は `UniqueId` が同じものを置き換える）、`FindAll` は `MasterId` の昇順 [決定。2026-11-08。ユーザーの判断。[naming.md](naming.md) 2章]。ガチャ・強化・プロデュースの終了のあとは、変わった量をクライアントで計算せず、サインインで取り直す（`IPlayerUseCase.RefreshAsync`）。サーバーの確定値と食い違わせないため。`Common` を返す RPC では、`Common` の player_diff が先にリポジトリへ反映される（基盤が呼び出し側に返す前に `CommonResponseApplier` が `PlayerDiffApplier` に渡す。[server-foundation.md](server/server-foundation.md) 共通レスポンス項目）。`RefreshAsync` は安全網。ガチャの画面は、引いた後のガチャ通貨を応答の値ではなく、player_diff を反映したリポジトリから出す [2026-11-08。ユーザーの判断]
- **プレイヤーLv** [決定。2026-11-09。ユーザーの判断]: サーバーは経験値の累計だけを送り、`PlayerEntity` も `Level` を持たない（`PlayerEntity(uniqueId, exp, gold, supportPoints, gachaCurrency, hasActiveProduce, discardedProduce)`。`Exp` は累計）。表示する Lv は、表示用の値を作る DtoFactory が `Uta.Shared.Domain.Player.PlayerLevelCatalog.GetLevel(exp)` で求める（`PlayerLevelCatalog` は `MemoryDatabase` から Factory が 1 度だけ作り、ルートのスコープにシングルトンで登録する。`ICardCatalog` と同じ扱い）。クライアントの Factory（`Infrastructure/MasterData/PlayerLevelCatalogFactory.cs`）・登録（`BootstrapEntry`）・ホームの表示（`HomeDtoFactory` の「プレイヤーLv」）は、Lv を消す変更と同じ計画（[2026-11-09-player-level-from-exp.md](../../plans/2026-11-09-player-level-from-exp.md)）で足し、今のホームの表示を変えない [2026-11-09。ユーザーの判断。それまでは「ホームの上部のステータスを作る計画で足す」としていたが、今の `HomeDtoFactory` が既に Lv を出しているため]。計算は Shared.Domain に置いた式を呼ぶだけなので、下の「マスタの値でゲームのルールを計算しない」に当たらない。式とサーバー側の扱いは [produce-server.md](server/produce-server.md) 4.1
- **マスタ**: 画面が使うマスタの値は、`MemoryDatabase`（`Uta.MasterData`。ルートのスコープにシングルトンで登録してある）を直接読む。Presentation でマスタを読むのは表示用の値を作る DtoFactory で、マスタの値でゲームのルールを計算しない（[ADR 0020](../decisions/0020-masterdata-referenced-outside-shared-domain.md)。`IGameMaster` は作らない）
- **スキルカードの表示**: 名前と説明文はマスタに足す [決定。2026-11-03。ユーザーの判断。[計画](../../plans/2026-11-03-masterdata-card-text.md)]。画面は名前・レア度・種類・消費・強化済みの印・説明文を出す。効果の予測値は出さない
- **ブロッカー**: VolTech-MagicOnion の `IApiActivityHandler` を `BusyIndicator` につなぐ（進行中は全面の透明な Image で入力を止める）。画面は個別に包まない。`BusyIndicator` は USN の管理外で `UiRoot` の層（`Busy`）に残す。通信のたびに同期で出し入れするので、Addressables の読み込みと遷移の順番待ちを挟まないため [決定。2026-11-09。ユーザーの判断]
- **ダイアログ**: `DialogOpener` が USN の Overlay（`IScreenNavigator.PushOverlayAsync`）に `DialogPresenter`（Prefab `Dialog`。`[AssetAddress("Dialog")]`）を出す。ページ遷移の最中（`InitializeAsync` の通信のエラーなど）にも押せる。USN は、どれかのコンテナーが遷移している間、`Overlays` を含む全部のコンテナーの `CanvasGroup.interactable` を false にする。そのため、ダイアログの Prefab のルートに `CanvasGroup` を付け、`ignoreParentGroups` を true にして親の止めを外す（二度押しは `DialogPresenter` が止める）。暗幕と入力の遮断は USN の `DefaultModalBackdrop` に任せる [決定。2026-11-09。ユーザーの判断]。層の順は `Pages` → `Modals` → `Busy` → `Overlays` → `EventSystem`（通信中でもダイアログを押せる）。押されたボタンの添字は `CompleteAsync` で返り、`WaitForPopAsync` で受ける（押されずに閉じたら −1）。`Bootstrap` の失敗のダイアログは、小さい `LifetimeScope`（`SceneUiInstaller.InstallScreens`）を作って同じ `DialogOpener` で出す [決定。2026-11-09。ユーザーの判断]
- **エラー**: 業務エラーのコードは `ErrorDefinitions` に `Stay` で登録し、画面が文言を出す。「タイトルへ」「ホームへ」は `IErrorNavigator`（8章の `ISceneNavigator` を呼ぶ）。ルートの `ErrorDialogView`・`ApiActivityBridge` は `ActiveSceneUi`（各シーンのスコープが `Start` で入れる）から、いまのシーンのダイアログ・ブロッカーを取る
- **カードの使用可否はサーバーが判定して返す**（6章の `UsableHand`）

### 7.6 プロデュースの画面の流れ [Uta案]

- 局面（`ProducePhase`）が画面を決める。`ProduceSessionState`（最新の `ProduceStateResult`（応答の写し）。次の操作番号は `Current.OperationNumber`。操作の前後の差は `Previous` と `Current`）を操作のたびに更新し、`ProduceFlow` が局面から画面への対応を持つ: `WeekSelect` → 週の行動選択（授業は別ページ。screen-wireframes のとおり授業・支給はページ）、`CardOffer` → スキルカード獲得（モーダル）、`DrinkOrganize` → ドリンクの整理（モーダル）、`Lesson`・`Exam` → レッスン・試験、`ExamResult` → 試験結果、`Finished` → プロデュース結果
- 試験が終わった応答の `ExamResult` は、次の局面の前に試験結果の画面で見せる
- `PRODUCE_STALE_OPERATION`・`PRODUCE_UNEXPECTED_PHASE` を受けたら `GetStateAsync` で取り直して同じ流れに戻す。`PRODUCE_SESSION_DISCARDED`・`PRODUCE_NOT_IN_PROGRESS` を受けたら、セッションを消して所持データを取り直し、`Home` シーンへ戻る
- 授業・休むの結果（上がった値）は、操作の前後の `ProduceStateResult` の差でクライアントが出し、次の局面へ移る前にダイアログで見せる（サーバーは差を返さない）。支給は、得たドリンクをダイアログで見せる。ターン終了時の効果の 1 件ずつの表示は MVP から外す（応答に効果の記録が無い）
- `CardOffer` はスキルカード獲得（モーダル。背景のページの上に出す。授業・支給のページは局面が移るときに閉じる）
- レッスン・試験の間は、操作のあとも局面が `Lesson`・`Exam` のままで試験結果が無ければ、同じページをその場で描き直す（仕上げレッスンから試験に入るときも同じ）。レッスンが終わるたびに「レッスン終了」とレッスン全体の差のダイアログを出す
- 試験結果の画面は、まだ見せていない `ExamResult` があれば局面によらず先に出す（印は `IProduceUseCase.MarkExamResultShown()`。新しい応答で消える）
- プロデュース結果の「ホームへ」は `IProduceUseCase.ClearSession()` のあと `Home` シーンへ
- ドリンクの入手は、操作の前後の数で見つける（応答に入手の記録が無い）。支給はダイアログ、レッスンのクリア報酬は「レッスン終了」のダイアログに出す。取り直しと再開の直後は出さない
- 育成アイテムの発動は、残り回数の減りで見つけて「直前の結果」の行に出す [決定。2026-12-24。ユーザーの判断]。回数制限なしのもの、レッスンの開始時と 1 ターン目の開始時の発動（7.6.1 を作った後は、回復した体力だけが差に出る）、レッスン・試験を終えた操作での発動は出ない（応答に発動の記録が無い）
- 中間試験の合格で得た育成アイテムは、試験結果の「次へ」の後にダイアログで見せる。持っているものは、レッスンの一覧のモーダルの先頭に出す
- プロデュース結果の画面では、残ったドリンクを並べない [決定。2026-12-24。ユーザーの判断]

#### 叩き台との差（週・授業・支給・カードの選択肢・レッスン・試験・結果）

[screen-wireframes.md](../overview/screen-wireframes.md) の叩き台と、実装で決めたことの差:

- レッスンは 1 つのボタンとパラメータの選択（`ProduceWeekAction` がレッスンを 1 枠で返し、ターン数を持たないため）
- 確認ダイアログに効果の要約・予測を出さない
- 獲得は「タップ → 確認」で、「獲得する」ボタンは無い
- 支給は「受け取る」を押した後に、得たドリンクのダイアログを出す
- カードの選択肢は未強化で出す（応答がカード ID だけで、サーバーは未強化で足すため）
- 試験結果に報酬の欄を出さない（`ExamResultDto` に報酬が無い）、最終評価の内訳を出さない（合計だけ）、ターン終了時の効果の 1 件ずつの表示の代わりに操作の前後の差を出す、順位表のライバルの名前は仮の「ライバル 1・2…」、山札などの一覧は [≡] ではなくページのボタンから開く、ステータスの説明は出さない
- レッスン・試験のドリンクは、枠を並べず、山札のボタンの横の 1 つのボタンからダイアログで選ぶ（使う・捨てる） [決定。2026-12-24。ユーザーの判断]
- 週の画面には、ドリンクの枠と育成アイテムの一覧を出さない。サーバーは終了以外のどの局面でも捨てる操作を受けるが（[produce.md](../systems/produce.md) 3.6）、画面から捨てられるのはレッスン・試験と整理だけ

#### 7.6.1 相談・おでかけ、サポートカードの発動、不調カードの画面 [Uta案。2026-12-26 に設計。未実装]

DTO は [produce-server.md](server/produce-server.md) 6.1。

**確認のダイアログ**

| 操作 | 確認 |
|---|---|
| 週の画面の「おでかけ」 | なし。`OutingPresenter` を `WeekSlotArgs` で Push する（授業と同じ） |
| おでかけの選択肢 | あり。授業の `ConfirmText` と同じ形 |
| 週の画面の「相談」 | あり。「相談に入ります。この週は、ほかの行動を選べなくなります。よろしいですか？」。Positive なら `ChooseWeekActionAsync` を送る |
| 品の交換 | あり。名前・説明文・払う育成pt を出す |
| 相談の強化・削除 | あり。カードを押したときの 1 回だけ。カードの名前と払う育成pt を出す |
| 相談を終える | あり。「相談を終えます。よろしいですか？」 |
| カードを選ぶ（おでかけ） | あり。選んだカードの名前を出す |
| カードを選ばない | あり。「選ばずに進みます。払ったコストは戻りません。よろしいですか？」（育成pt で払っても、不調カードで払っても当てはまる文にする） |
| 再抽選 | あり。残りの回数を出す |

**結果の表示**

- `ProduceChange` と `DisplayText.Change` に、育成pt の差（「育成pt +N」）を足す。差に出すかは、下の表のとおり操作ごとに決める
- 出す行が 1 つも無ければ、ダイアログを出さない。例外はレッスン終了で、今と同じく、差が無くても見出しの「レッスン終了」だけを出す

| 操作 | ダイアログに出す行 |
|---|---|
| 授業・休む・レッスン終了 | 歌唱・律動・表現・体力・育成pt の差。レッスン終了は、今と同じくドリンクも |
| レッスンを選ぶ | 歌唱・律動・表現・体力の差（差があるとき。行動の前のサポートイベントで発動したアビリティのほか、1 ターン目の育成アイテムの回復も含む。応答に発動の記録が無いので分けない） |
| 支給 | 歌唱・律動・表現・体力・育成pt の差と、得たドリンク |
| おでかけ | 支給と同じ差（払った育成pt は引かれた値になる）と、得たドリンク |
| 相談に入る・交換・強化・削除 | 歌唱・律動・表現・体力の差だけ（差があるとき）。育成pt は見出しの値で分かるので出さない |
| 相談を終える | なし |
| スキルカードを得る・受け取らない | 歌唱・律動・表現・体力・育成pt の差（差があるとき。試験の前なら、1 ターン目の育成アイテムの回復も含む） |
| カードを選ぶ・選ばない（おでかけ） | 選んだ操作がチェンジなら「A が B になりました」。続けて、歌唱・律動・表現・体力・育成pt の差 |
| 試験結果の「次へ」 | 育成pt の差と、得た育成アイテム。育成アイテムが無くても、育成pt が増えていれば出す。順位報酬と、試験終了時のアビリティで上がったパラメータは出さない |
| 授業・おでかけ・カードを選ぶ・選ばない のうち、不調カードがデッキに増えた操作 | その操作の行の最後に「不調カードを 1 枚得ました」を足す。おでかけの「カードを選ぶ」に進む選択肢では、選ぶ・選ばないの後に増えるので、そこで出す |

- アビリティで上がった値は、試験の終了時を除き、上の差に含まれる。アビリティの名前は出さない
- 行動の後のサポートイベントで増えた値も、差に含まれる。そのため、次のサポートイベントのダイアログと 2 回出る
- 「A が B になりました」の A は選んだカード。B は、操作の後に増えたカードのうち、インスタンス ID が最も小さいもの（後のカードを足すのは、不調カードより先のため）。出すのは `CardSelectPresenter`

**相談・おでかけ**

- **週の画面**: ボタンの名前は「おでかけ」「相談」。ステータスの行に「育成pt N」を足す。おでかけ・相談の画面の見出しにも育成pt を出す
- **おでかけ**: 授業の画面の Prefab（`ClassPage`）をそのまま使い、`OutingPresenter`・`OutingDtoFactory` を足す。見出しは「イベントの見出し　育成pt N　体力 X / Y」。選択肢は「育成pt 50: 体力回復 30% / ドリンク 1 つ」の形で、0pt は「コストなし」にする。追加の効果の文言は「ドリンク 1 つ」「スキルカードを獲得」「スキルカードを 1 枚強化」「スキルカードを 1 枚削除」「スキルカードを 1 枚チェンジ」
- **相談**: `ConsultPage`（ページ）。見出しに [≡]（`ProduceMenu`）を置き、戻るボタンは置かない。叩き台のタブは使わず、1 つの縦の一覧にする。上から、品の行（最大 8）、「スキルカードを強化（100pt）」「スキルカードを削除（100pt）」のボタン、「相談を終える」のボタン
  - 強化・削除のボタンの値段は `EnhanceCost`・`RemoveCost` から出す。押せないのは、この相談で使った・育成pt が足りない・対象のカードが 0 枚、のどれかのとき。判定は `ConsultDtoFactory` が `ProduceStateResult` から行う
  - 品の行は、名前・値段・「30% 引き」・「交換済み」を出し、選べない品は押せない。品を押すと、確認のダイアログを出してから交換する
- **カードを選ぶ**: `CardSelectModal`（モーダル）。`SkillCardRow` を並べ、1 枚を押すと確認のダイアログを出す。使う場所は 2 つで、Presenter を分ける。どちらも、送信と `ProduceFlow.HandleStepAsync` の呼び出しまでを自分で行う（`CardOfferPresenter` と同じ形）
  - 局面 `CardSelect`（おでかけ）: `CardSelectPresenter`。「選ばない」のボタンを出す。局面の画面なので、閉じるボタンは無い。中断するときは、アプリを終えて再開する（スキルカード獲得と同じ）
  - 相談の強化・削除: `ConsultCardSelectPresenter`。強化か削除かを引数で受ける。相談のページから Push する。「やめる」のボタンで、何も送らずに閉じる
- `ProduceFlow` に `Consult` → `ConsultPresenter`、`CardSelect` → `CardSelectPresenter` を足す。相談の途中の操作の後も、局面が `Consult` のままなら `ShowCurrentAsync` で作り直す

**サポートカードの発動**

- **サポートイベント**: `ProduceFlow.HandleStepAsync` が、`Succeeded` のとき、次の画面を出す前に見せる。操作の前後の `SupportEvents` の差が新しいイベント。行動の前（`Card`・`Item`）と後で、ダイアログを分ける。1 行目は「サポートイベント」。2 行目から、1 件を 1 行にして「カード名: 得たもの」を出す。パラメータの種類は、サポートカードのタイプから決める（アシストは表現）。結果のダイアログの後に出るので、行動の前のイベントも結果の後に見せる。取り直しと再開の直後は出さない
- **スキルカードサポート**: レッスンの「直前の結果」の行の先頭に「カード名: 「スキルカード名」を強化」を足す。出すのは、レッスン・試験の画面を開いたとき（1 ターン目と再開の直後を含む）、レッスンから試験に入ったとき、ターンが変わった操作の後。同じターンの 2 回目からの操作では出さない
- **再抽選**: スキルカード獲得のモーダルに「再抽選（残り N）」のボタンを足す。残りが 0 なら押せない
- **信頼度**: プロデュース結果に「信頼度 +N（Lv L）」の行を足す
- **サポートカードの詳細**: `SupportDetailPage` に、枠 2〜6 も並べる。行の先頭の番号（`Order`）は出さない（枠 1 が 3 行のカードがあり、枠の番号と合わないため）。解放レベルに届いていない行は、先頭に「（Lv N で解放）」を付け、値は今のレベルで計算したものを出す。文言は `DisplayText.Ability` に足す

| 種類 | 文言 |
|---|---|
| `InitialPt` | 「初期育成pt +N」 |
| `GainParam` | 「（とき）、歌唱 +N」。回数の制限があれば「（プロデュース中 M 回）」を足す |
| `RecoverHp` | 「（とき）、体力回復 N」。回数は同じ |
| `SkillSupportRateUp` | 「スキルカードサポート発生率 +N%」 |
| `SupportEventUp` | 「サポートイベントの上昇量 +N%」 |

「（とき）」は `Trigger` ごとに 1 つ: 「レッスン終了時」（`TriggerParam` があれば「歌唱レッスン終了時」）、「アクティブ獲得時」「メンタル獲得時」「スキルカード強化時」「スキルカード削除時」「相談に入ったとき」「支給を選んだとき」「休んだとき」「授業の終了時」「おでかけの終了時」「試験の終了時」。

**後回しにした効果・不調カード**

- 授業とおでかけの選択肢は、コストの部分を「不調カード 1 枚」にする
- レッスンの画面: 残りターンは `MaxTurns` から出すので、追加のターンもそのまま反映される。`RepeatNext` が 1 以上のときだけ、ステータスの行に「もう1回 N」を出す。生成したカードは、`GeneratedCards` をデッキに足して引く
- 不調カードのレアリティは「-」（`DisplayText.RarityName` の今の動き）

### 7.7 ウィンドウ・確かめ方 [Uta案]

- Windows: 初期 540×960、ウィンドウモード、縦向きのみ。比率を 9:16 に保つ補正（`WindowAspectKeeper`）
- 確かめ方は計画ごとに「EditMode のテスト／ PlayMode のテスト／ Windows の IL2CPP のビルド／手動」のどれかを書く。画面・遷移・通信は PlayMode のテストで確かめる（[ADR 0024](../decisions/0024-verification-first-reviews.md)。基盤は [計画](../../plans/2026-11-16-client-playmode-tests.md)）。Editor が開けない環境では、確かめていないと書く

### 7.8 ホームの構成とキャラ表示のステージ（`ICharacterStage`）。MVP は仮の枠、3D は拡張点 [決定。2026-11-07。ユーザーの判断]

- **ホームの構成**: 上部のステータス（プレイヤーLv・ガチャ通貨）、中央のキャラ表示のステージ、大きな主ボタン「プロデュース」（進行中のプロデュースがあるときは「再開」の表示）、下部のナビ（「プロデュース」「ガチャ」「アイドル」）。主ボタンとナビの「プロデュース」は同じ動作（進行中なら再開・放棄・やめるを選ぶ）。ホーム自体はナビのタブにしない。並べ方と作らないものは [screen-wireframes.md](../overview/screen-wireframes.md)「ホーム」が正。他のゲームのホーム画面の構造だけを参考にし、見た目の素材・文言は使わない（[ADR 0001](../decisions/0001-ip-policy.md)）
- **ステージの Prefab**: ホームのページの子 `Stage` に `RawImage` を置き、その子に枠の文字 `StageLabel`（TMP）を置く。MVP の `RawImage` はテクスチャなしの色つきの枠（`UiTheme.Panel`）で、文字は「キャラ表示」。値は P2 の計画（[2026-11-07-client-prefabs-screens-a.md](../../plans/2026-11-07-client-prefabs-screens-a.md) 3.2）
- **C# は `ICharacterStage` で隠す**（`Uta.Client.Presentation.Home`）: `void ShowIdol(int idolId, string name)`（その育成アイドルを出す）と `void Clear()`（何も出さない）だけ。`HomePresenter` は `ICharacterStage` だけを知り、どう描くかを知らない
- **MVP の実装は `PlaceholderCharacterStage`**: 枠の文字に育成アイドルの名前（`HomeDtoFactory` がマスタから名前を引き、`ICharacterStage.ShowIdol(idolId, name)` に渡す）を出すだけ。`Clear` は文字を「キャラ表示」に戻す。`RawImage` には触らない
- **出す育成アイドルの選び方**（`FeaturedIdolPicker`（Application。外部に触れない具象）が決め、`HomeDtoFactory` がマスタから名前を引く）: 所持の育成アイドルのうち、レア度（`Rarity` の数値）が最も高いもの、同率なら `IdolEntity.MasterId`（アイドルのマスタの ID）が小さいもの。所持が 0 なら `Clear`。ホームを表示するたびに（最初の表示と、上のページから戻ったとき）選び直す
- **拡張点（MVP 外）: `ModelCharacterStage`**: 専用のカメラが育成アイドルの 3D モデルを `RenderTexture` に描き、その `RenderTexture` を `Stage` の `RawImage.texture` に割り当てる実装。`ICharacterStage` を実装し、`HomePage` がステージを作るところ（C# の計画 [foundation](../../plans/2026-11-03-client-screens-foundation.md) 3.7 の `HomePage.CreateStage`）だけを差し替える。`HomePresenter`・Prefab の階層は変えない。モデル・カメラ・`RenderTexture` の置き場と寿命、読み込み（Addressables か）は作るときに決める。3D ライブの保留（[ADR 0003](../decisions/0003-defer-3d-live.md)）とは別の、ホームのキャラ表示の拡張点

## 8. シーン構成 [決定。2026-11-03。ユーザーの判断。細部は Uta案]

Unity のシーン（`.unity`）は機能の単位で 4 つに分ける。画面（ページ・モーダル）は、シーンの中で `UnityScreenNavigator` が積む（`Bootstrap`・`Title`・`Home`・`Produce` に `UiRoot.prefab` を 1 つずつ置く。`Bootstrap` の `UiRoot` はマスタの失敗と起動の失敗のダイアログだけに使う（小さい `LifetimeScope` で USN の Overlay に出す））。

| シーン | 役割 | 遷移 |
|---|---|---|
| `Bootstrap` | 起動の起点（Build Settings の先頭）。マスタを読み、アプリ全体で共有するもの（ルートの DI スコープ）を作り、`Title` を読み込む。マスタの読み込みに失敗したら、エラーを表示して止まる（4章） | → `Title` |
| `Title` | 「スタートをタップ」を待つ。タップしたら端末の登録・トークンの発行・サインアップ・サインイン（4章 2〜4）を行い、成功したら `Home` へ。失敗したら状態を表示し、もう一度タップできる | → `Home` |
| `Home` | サインインで受け取った所持データを表示する（最小）。編成（`FormationPage`）はこのシーンのページ。開始・再開で `Produce` へ。ホームの構成とキャラ表示のステージは 7.8 | → `Produce` |
| `Produce` | プロデュース。底に背景のページを置き、局面の画面を積む（7.6）。ホームへ戻る・放棄・終了で `Home` へ | → `Home` |

- **ルートの DI スコープは `Bootstrap` が作る**（`DontDestroyOnLoad`）。通信（`ApiClient`・`IPlayerService`）・所持データのリポジトリ（3 つ）・マスタ（`MemoryDatabase`・`ICardCatalog`・`PlayerLevelCatalog`）・共通エラーハンドラー・**すべての UseCase の具象**（IF で登録）・`ISceneNavigator`・`IErrorNavigator` を登録する。`Title`・`Home`・`Produce` は、それぞれのシーンに置いた `LifetimeScope`（Presentation の `TitleLifetimeScope` など）が、ルートを親にして、そのシーンの `UiRoot`・入口と、そのシーンだけの補助（診断など）だけを登録する。Presenter と View は登録しない（Presenter の `[AssetAddress]` で、`IScreenNavigator` が Push のたびにシーンのスコープの子スコープで解決する。7.4）。シーンの読み込みは `LifetimeScope.EnqueueParent(ルート)` の中で行い、子が親を見つけられるようにする（ルートの `LifetimeScope` は VContainer が自分自身を登録するので、`SceneNavigator` がコンストラクターで受け取る）
- **シーンの遷移は `ISceneNavigator`**（Application の IF: `GoToTitleAsync`・`GoToHomeAsync`・`GoToProduceAsync`）。実装は `Bootstrap` に置く（`SceneManager.LoadSceneAsync` を単独（Single）で呼ぶ）。Presenter は `ISceneNavigator` だけを知り、シーンの名前や `SceneManager` を知らない
- **通信エラーの後の遷移**: `ApiCore` に `IErrorNavigator`（VolTech-MagicOnion）を渡す。実装は `Bootstrap` の `ErrorNavigator`。`GoToTitleAsync` は `Title` の読み込み。`GoToHomeAsync` は、先に所持データを取り直してから `Home` を読み込む [2026-11-08]: `IPlayerUseCase.RefreshAsync` を `IObjectResolver` で遅延解決して呼ぶ（コンストラクターで受けると `ApiClient` → `IErrorNavigator` → `IPlayerUseCase` → `IPlayerService` → `ApiClient` の DI の循環になる）。取り直しの失敗はログだけで、ホームへは行く。取り直しの最中にもう一度「ホームへ」が来たら、取り直しを飛ばしてホームを読み込む。取り直しの中で別の遷移（タイトルへ・ホームへ）が起きたら、外側はホームを読み込まない（`ApiCore` は遷移を await してから例外を投げるので、ユーザーが選んだ遷移を上書きしないため。遷移の回数で見分ける）。`OpenStoreAsync` は未実装（ログだけ。強制アップデートは実装しないため。[repository-layout.md](repository-layout.md) 10.5）。`ReturnToTitle` で `Title` が読み込み直されると、通信中だった古い Presenter の続きが破棄された View に触らないよう、Presenter は View が破棄済みなら何もしない。診断（下記）のときはナビゲーターを渡さない
- **Editor で Play したときも `Bootstrap` から始める**（`EditorSceneManager.playModeStartScene`）。どのシーンを開いていても、起動の流れが同じになる
- **Home に入ったとき所持データが無い**（`IReadOnlyPlayerRepository.Find()` が null。サインインしていない）場合は、`Title` へ戻す。`HomeEntry` が確かめる（2026-11-08）
- 診断: `-uta-quit-after-check`（バッチモードの疎通の確認）のときは、`Title` がタップを待たずに開始し、サインインのあと診断（トークンの取り直し・再認証の再送・サーバーのエラーの受け取り）を行って、`Home` に進まずに終了コードで終わる。通常の起動では行わない。診断は `TitleDiagnostics`（`TitleEntry` が分ける）[2026-11-08]
- シーンは Editor のスクリプト（`Uta/Create Scenes`）で作り、`.unity` をコミットする。`Bootstrap`・`Title`・`Home`・`Produce` にはカメラ・`UiRoot.prefab`・`LifetimeScope`（`Bootstrap` は `BootstrapEntry`）だけを置き、画面はページの Prefab（7章）。`Produce` の入口は `ProduceEntry`（セッションがあれば背景のページを積み、局面の画面を出す。7.6）
- 置き場: ビュー・Presenter・各シーンの `LifetimeScope` は `Presentation/<シーン名>/`。`Presentation` は `UnityEngine.UI` を参照してよい（`VolTech` のクライアントは参照しない）

## 未決事項

- 7.6.1 は、仕様の [Uta案] の規則（[produce.md](../systems/produce.md)・[idol-support.md](../systems/idol-support.md)・[lesson-card.md](../systems/lesson-card.md) の未決事項。ユーザーの確認待ち）を前提にする
- 画面の名称・文言（Uta 独自のものにする。[glossary.md](../glossary.md) の仮称を置き換える）
- Addressables に移ったあとの、マスタの更新確認のタイミングと更新中の表示
- 予測値をどの画面要素に出すか（カードの詳細、スコアのプレビューなど）
- ガチャ結果の演出の範囲（MVP は演出なし。足すときに決める。3D ライブは保留。[ADR 0003](../decisions/0003-defer-3d-live.md)）

（2026-11-01 に解決: 基準解像度・セーフエリア・Windows のウィンドウ、スキルカード獲得・授業・支給・試験結果の画面の種類 → [screen-wireframes.md](../overview/screen-wireframes.md)「共通の方針」・2章の表）

## 実装メモ

### ドリンク・育成アイテム 3/3（レッスン・試験・支給・試験結果の表示と、ドリンクの整理。2026-12-25。[計画](../../plans/2026-12-24-drink-item-client.md)）

- **形**: ドリンクの整理はモーダル `DrinkOrganizeModal`（行は `SkillCardRow`）。表示の値は `DrinkDtoFactory`・`ProduceItemDtoFactory`・`DrinkOrganizeDtoFactory` が作る
- **確かめた範囲**: `unity recompile` はエラー 0、`BuildAll` は `built 36`。EditMode のテスト（676 件、失敗 0）。PlayMode のテスト 6 件（ローカルのサーバーで実行、失敗 0、2 回）。画像の確認は、実装前の試作（1080×1920）で行った
- **未確認**: 局面 `DrinkOrganize` で実際に捨てる通信、実機と 9:16 以外の画面、IL2CPP、Play での手動の確かめ（計画 5.3 の 2）
- **分かっていること**: 「直前の結果」の行は、名前の長いドリンクで差が 3 つ以上出ると、末尾が「…」になる。育成アイテムの発動は行の最後に付くので、先に切れる。再コンパイルやスクリプトの再読み込み、EditMode の全件の直後に、PlayMode の結果のファイルができないことがあった（原因は分かっていない。回し直して通った）
- **計画とのズレ**: ズレは無い

### 画面 6/6（レッスン・試験・試験結果・プロデュース結果。2026-12-08。[計画](../../plans/2026-11-03-client-screens-lesson.md)）

- **DtoFactory**: `LessonDtoFactory`・`LessonCardDtoFactory`・`DeckListDtoFactory`・`ExamResultDtoFactory`・`ProduceResultDtoFactory`。`MemoryDatabase` は直接読まず、カードの表示は `SkillCardRowDtoFactory`（画面 5/6）を `LessonCardDtoFactory` 経由で使い、プレイヤーLv は `PlayerLevelCatalog` から求める。ルートのスコープにシングルトンで登録する。Presenter は登録しない
- **View の IF**: P3 3.2 の表と違い、`Set(<画面>ViewDto)` にまとめた
- **確かめた範囲**: EditMode のテスト（629 件）。PlayMode のテスト 4 件（`ProduceShortestScenarioTests`（`Server`。最短のプロデュースを結果からホームまで通す）を含む。ローカルのサーバーで実行）。Windows の IL2CPP での通しは未確認
- **計画とのズレ**: `ProduceResultPresenter` は `disposed` を持たない（`GoHomeAsync` が `await` のあとに何にも触らないため）。PlayMode のテストの `TryClick` は、いずれかのコンテナーが遷移中なら押さない（Push の途中のページで「ホームへ」を押すと、破棄済みの `PageContainer` に Push の続きが触って落ちたため）。ほかは無し

### 画面 5/6（週の行動選択・授業・支給・スキルカードの選択肢。2026-12-05。[計画](../../plans/2026-11-03-client-screens-week.md)）

- **DtoFactory**: `WeekDtoFactory`・`ClassDtoFactory`・`CardOfferDtoFactory` と、手札（lesson）と共用の行の `SkillCardRowDtoFactory.Create(cardId, enhanced)`（`SkillCardRowViewDto` を作る）。どれも Presentation で `MemoryDatabase` を直接読み、ルートのスコープ（`BootstrapEntry.RegisterUseCases`）にシングルトンで登録する。Presenter は登録しない
- **再サインインでセッションを消す**: サインインに成功したら `TitlePresenter` が `IProduceUseCase.ClearSession()` を呼ぶ。エラーで `Title` に戻って再サインインしたとき、残った `ProduceSessionState` がサインインの値（`HasActiveProduce`・`DiscardedProduce`）より優先されないようにするため

### 画面 4/6（編成・プロデュースの開始と再開。2026-11-16。[計画](../../plans/2026-11-03-client-screens-formation.md)）

- **形**: Application の `IProduceUseCase`（開始・再開・放棄と 7 つの操作。結果は `ProduceStartResultKind`・`ProduceResumeResultKind`・`ProduceStepResultKind`）と状態 `ProduceSessionState`（ルートのスコープ）、Infrastructure の具象 `ProduceUseCase`（業務エラーを `handledCodes` で受けて結果の種類に写す。応答は `ProduceMapper` で `ProduceStateResult`・`ProduceEndResult` に写す）。`Produce` シーンは入口 `ProduceEntry` が背景のページ（`ProduceBackdropPage`）を積み、`ProduceFlow.ShowCurrentAsync` が局面の画面を出す。局面の画面はまだ無いので「この局面の画面は準備中です: <局面>」を出してホームへ戻る（5・6 本目が足す）
- **確かめた範囲**: EditMode のテスト（480 件）。Editor の Play で、ホーム →「プロデュース」→ 編成（既定の育成アイドル、育成アイドルの選択、サポートカードの「選ぶ」「外す」、シナリオの「変更」）→「プロデュース開始」→ `Produce`（背景の「週 1」とパラメータ・体力、準備中のダイアログ）→ `Home`（「再開」が出る）→「再開」→ `Produce` → `Home` →「プロデュース」→「進行中のプロデュースがあります。」→「放棄」→ 確認 →「再開」が消える → 編成の「戻る」でホーム。Windows の IL2CPP のプレイヤーでの通信は未確認
- **計画とのズレ**: 実装メモ（計画の 7 章）を参照。設計とのズレは無い

### 画面 3/6（所持一覧・サポートカードの強化。2026-11-09。[計画](../../plans/2026-11-03-client-screens-owned.md)）

- **形**: Application の `ISupportUseCase`（`LevelUpAsync` は `LevelUpResult`、`LimitBreakAsync` は `LimitBreakResult`。どちらもサーバーと同じ名前・メンバーに `Kind`（`SupportResultKind`）を足した）、Infrastructure の具象 `SupportUseCase`（業務エラーを `handledCodes` で受けて `SupportResultKind` に写す。成功のあとと業務エラーのあと（手元の所持データが古いときに次の表示を直すため。2026-11-16、O11）に `IPlayerUseCase.RefreshAsync()` を呼び、失敗は握りつぶす。ほかのエラー（`Failed`）では取り直さない）。残高・カードのレベル・上限解放・素材の削除は応答の player_diff で基盤がリポジトリに反映する。最大レベル・上限解放の最大・費用・目標レベルは `SupportLevelPlanner`（`MemoryDatabase` を受ける）。一覧の並び・絞り込み・選べるかは `OwnedListFactory`、表示の文字は `OwnedDtoFactory`・`SupportDetailDtoFactory`
- **上限解放の素材は所持一覧の選択モードで選ぶ**: `OwnedArgs`（`OwnedSelectionCondition.ForLimitBreakMaterial`）で `OwnedPresenter` をもう 1 枚積み、`WaitForPopAsync<OwnedSelection>` で結果を受ける（`Home` シーンの中のページ）。編成も同じ選択モード（`ForIdol`・`ForSupportCard(idolId, excludedUids)`）を使う
- **足りない強化は押せない**（2026-11-16、O11）: 「+1」「+5」の費用が手元の強化pt・ゴールドを超えるときは「+1 → Lv N（足りません）」の無効なボタンにする。「最大」は払える目標だけを出し、1 つも上げられなければ「最大（足りません）」
- **押した時点の値**: 強化のボタンを押したとき、詳細の Presenter は `SupportDetailDtoFactory.Create` を呼び直し、その時点のリポジトリの値で目標レベルと確認の文を決める
- **叩き台との差**: 育成アイドルの一覧は `IdolId` の順に固定し、並び・絞り込みはサポートカードだけ（[screen-wireframes.md](../overview/screen-wireframes.md) 10）。詳細と強化は 1 ページ。上限解放の確認は、素材の Lv にかかわらず常に「強化に使った強化pt・ゴールドは戻りません」を出す
- **確かめた範囲**: EditMode のテスト。Editor の Play で、ホーム →「アイドル」→ 所持一覧（タブ・並び・絞り込み・0 件の「ありません」）→ 詳細 → +1・最大（強化pt・ゴールドが減る）→ 上限解放（素材の一覧 → 確認 → 解放数と最大レベルが上がり、素材が一覧から消える）→ 素材の無いカードの案内 → ホームへ戻る
- **O11 の確かめた範囲**（2026-11-16）: 業務エラーのあとの取り直しと、足りない +1・+5 の無効なボタンは、EditMode のテストだけで確かめた（Play では未確認）
- **計画とのズレ**: 実装メモ（計画の 7 章）を参照。ズレは無い。コードレビューの指摘で、「素材にできるカードがあるか」を `OwnedListFactory.HasLimitBreakMaterial` の 1 か所にし、「最大」の目標の計算を 1 回のループにした

### 画面 2/6（ガチャ。2026-11-09。[計画](../../plans/2026-11-03-client-screens-gacha.md)）

- **形**: Application の `IGachaUseCase`（`GetExchangePointsAsync` は `int?`、`DrawAsync` は `DrawResult`（`Kind` が `DrawResultKind`））、Infrastructure の具象 `GachaUseCase`（`IGachaService` を直接呼ぶ。`handledCodes` は通貨不足だけ。成功のあと `IPlayerUseCase.RefreshAsync` を呼び、失敗は握りつぶす）と `GachaMapper`、Presentation の `GachaDtoFactory`・`GachaRatesDtoFactory`・`GachaResultDtoFactory`（文字を作る。View は入れるだけ）。`PortResult<T>`・`ServerReasons` は作らなかった（Presenter が reason で文言を分ける操作が無い）。排出率の計算は `GachaRateCalculator`（`MemoryDatabase` を受けるインスタンス）
- **叩き台（[screen-wireframes.md](../overview/screen-wireframes.md) 9）との差**: ガチャ名の行は固定の「ガチャ」、ガチャの画像は出さない、結果はカードの絵のグリッドではなく 1 枠 1 行の文字、「NEW」は育成アイドルを初めて得たときだけ（サポートカードの新しい行は「所持に追加」）。「もう一度」も確認ダイアログから
- **確かめた範囲**: EditMode のテスト（259 件）。Editor の Play で、ホーム →「ガチャ」→ ページの開閉、排出率のモーダル（35 行）、単発を引いて結果のモーダル（1 行）、引いた後に通貨の表示が 250 減る（player_diff）、通貨 0 で「ガチャ通貨が足りません。」。10 連・「もう一度」・見た目・サーバーを止めたときの共通のダイアログは未確認
- **計画とのズレ**: モーダルの Presenter は `disposed` を持たない（Pop のあとに待つ処理が無く、読まれないため）。行の View を `GachaLineRowView` に改名した（`.meta` ごと移し、Prefab は作り直していない）

### Prefab 1/3（共通部品・Addressables・TMP。2026-11-08。[P1 の計画](../../plans/2026-11-07-client-prefabs-common.md)）

- **確かめた範囲**: `BuildAll()` が `built 10`。もう一度回しても `Prefabs/Parts/` に差分は出なかった。Prefab の中身は `unity command eval` で計画 3.4 の表と突き合わせた（スクリーンショットでの見た目の確認はしていない）。`PrefabContractTests`（7 本）を含む EditMode のテストは、Editor を開いたまま `TestRunnerApi` で 43/43 が通り、`Header` の `titleText` を外すと `AllPrefabs_SerializedReferences_AreAssigned` だけが失敗した。バッチの入口 `BuildAllBatch` は終了コード 0 を 1 回確かめた
- **計画とのズレ・気づいたこと**:
  - `Pages`・`Modals`・`Overlays` に `RectMask2D` が自動で付く（USN の `PageContainer`・`ModalContainer` の `RequireComponent`）
  - `EventSystem` の `InputSystemUIInputModule.AssignDefaultActions` の結果は Prefab に保存されない（`m_ActionsAsset` は空）。実行時は `OnEnable` が、アクションが無いときに既定のアクションを入れるはず（Play では未確認）
  - `UiRoot` のルートの `RectTransform` は scale 0・anchor 0 で保存される（ルートの `Canvas` が実行時に決めるため。推測）
  - **`BuildAll` のたびに `NotoSansJP-Regular SDF.asset` のマテリアルの `_ScaleRatioA`・`_ScaleRatioC` が変わり、`FontAssets.ClearDynamicData()` では戻らない**。毎回 `git restore client/uta/Assets/Fonts/NotoSansJP` で戻し、コミットに含めない（CLAUDE.md「ビルド・テスト・実行」）
  - `PrefabContract.FindPrefabPaths` は、フォルダ（`Assets/Prefabs/Screens` など）が無いと空を返す（画面の Prefab が 0 個のときに通るため）
  - テストの結果は `Temp/uta-test-results.xml` に出すので、`.gitignore` に `test-results.xml` を足していない
  - プレイヤーのビルド（`BuildPlayerContent` を足したあとの IL2CPP）と、フォントの二重の取り込み（画面の Prefab のバンドルとプレイヤーの両方にフォントが入るか。推測）は、ビルドを計画から外したので確かめていない。ビルドするときに `Build/` と `StreamingAssets/aa` の大きさを見る

### Prefab 2/3（Title・Home・ガチャ・所持一覧。2026-11-08。[P2 の計画](../../plans/2026-11-07-client-prefabs-screens-a.md)）

- **確かめた範囲**: `BuildAll()` が `built 20`（部品 10 + 行 3 + 画面 7）。EditMode のテストは、Editor を開いたまま `TestRunnerApi` で 55/55 が通った。見た目は、画面の Prefab を一時的なプレビューのシーンで 1080×1920 の Canvas（`CanvasScaler` は P1 の `UiRoot` と同じ値）に置いて `RenderTexture` に描き、PNG で目で見た。あわせて各子の矩形の大きさを計画 3.2 の計算と突き合わせた（Home の `Stage` 1216、`GachaRatesModal`・`GachaResultModal` の `Panel` 1548・1448、`OwnedPage` の `List` 1296。どれも計画どおり）。Prefab モードで開いて見る手動の確認と、Safe Area の縮みは行っていない
- **叩き台（[screen-wireframes.md](../overview/screen-wireframes.md)）との差**（P2 の計画 決めたこと 10）: ガチャの結果は、絵のグリッドではなく 1 枠 1 行の文字にした。ガチャ名の行・画像・「交換」ボタンは置かない（gacha の C# の計画の範囲）。ホームの「プロデュース中」の帯には、週を出さない（foundation の C# の計画どおり）
- **再生成の差分**（P2 の計画 タスク 5）: もう一度 `BuildAll()` を回すと、`OwnedPage.prefab`（と、別の回では `HomePage.prefab`）に差分が出ることがある。中身は、ネストした部品のインスタンス（`PrefabInstance`）の `stripped` のオブジェクトの fileID の付け直しと、ブロックの並び替えだけだった。値（`m_Modifications` の `propertyPath`・`value`）は同じ。`Screens.asset` のエントリは重複しない。`Prefabs/Parts/Gacha*` には差分が出なかった
- **壊したときの確かめ**: `HomePage` の `Body/Main/Nav/NavGachaButton` を改名して保存すると、`HomePrefabTests` に絞ったテスト（`groupNames`。2 件だけが走った）で `HomePage_FieldsPointToChildren` だけが失敗し、失敗の文に `navGachaButton` と `Body/Main/Nav/NavGachaButton` が入った。改名は `HomePage.prefab` の中の `m_Name` のオーバーライドとして保存され、`Button.prefab` は変わらなかった。`BuildAll()` で戻すと全件が通った
- **計画とのズレ**:
  - **伸ばす H が true の HLG は、`flexibleHeight` を指定しないと 1 を返す**。そのため、行（`Nav`・`DrawRow` など）と部品 `Header`・`TabBar` が、親の VLG の余りを `Stage`・`Main` などと分け合って高くなった（例: `GachaPage` の `Header` が 720）。`ScreenLayout.AddRow` と、部品の `HeaderBuilder`・`TabBarBuilder` で `flexibleHeight: 0` を明示した（部品の変更は P1 の範囲の外）。P3 の計画で、高さを固定する HLG の行を作るときは同じようにする

### Prefab 3/3（編成・プロデュース。2026-11-08。[P3 の計画](../../plans/2026-11-07-client-prefabs-screens-b.md)）

- **作ったもの**: 画面 10（`FormationPage`（`Screens/Formation/`）、`ProduceBackdropPage`・`WeekPage`・`ClassPage`・`SupplyPage`・`CardOfferModal`・`LessonPage`・`DeckListModal`・`ExamResultPage`・`ProduceResultPage`（`Screens/Produce/`）。Addressables の `Screens` に登録）と行 5（`FormationSlotRow`・`SkillCardRow`・`DeckSectionHeaderRow`・`DeckCardRow`・`ExamRankingRow`（`Parts/`。登録しない））。View はフィールドだけ（メソッドと `IXxxView` の実装は formation・week・lesson の C# の計画）。生成の補助は P2 の `ScreenLayout` を使い、P3 だけが使うもの（戻るの無いヘッダー・メニューのボタン・実行時に並べる一覧の入れ物）を `ProduceLayout` に置いた
- **プロデュースのメニュー（[≡]）は Prefab を作らない**。P1 の `Dialog`（`DialogOpener.ChooseAsync`）で出す。[≡] のボタンだけを `WeekPage`・`LessonPage` のヘッダーの `RightSlot` に置いた（両画面はヘッダーの `BackButton` を非アクティブにし、`TitleText` を左寄せにした）
- **手札とスキルカード獲得の選択肢は、行 `SkillCardRow` を共有する**（どちらも名前・消費・説明文・タップで同じ形）
- **確かめた範囲**: `BuildAll()` が `built 35`（P2 の 20 + 行 5 + 画面 10）。`Screens` のエントリは 7 → 17。EditMode のテストは、Editor を開いたまま `TestRunnerApi` で 63/63（`ProducePrefabTests` 8/8）が通った。壊す確かめとして、`WeekPage` のヘッダーを戻るありにし `menuButton` の参照を外して生成すると、`PrefabContractTests`（参照の null）と `ProducePrefabTests`（`BackButton` の `activeSelf`）の 2 件が落ちた
- **見た目**: P2 と同じく、プレビューのシーンで 1080×1920 の Canvas に置いて PNG に描いて見た（画面 10 と行 `FormationSlotRow`・`SkillCardRow`）。配置は計画の表どおりで、日本語と `≡` は豆腐にならなかった。ただし **`CardOfferModal`・`DeckListModal` の `TitleText` と、`SkillCardRow` の `TitleText`・`CostsText` が PNG に描かれなかった**。どれも、それまでの画面に無かった字（獲得・名・消費・「・」など）を含む。原因は、文字の枠が 1 行の高さより低いこと。`Ellipsis` の文字は全部消える。2026-12-25 に確かめ、ドリンク・育成アイテムの 3 本目で直した。描画の途中で Editor が落ち（クラッシュのフォルダは空で、原因は分からない）、残りの行 3 個の PNG と矩形の大きさの出力は取れなかった。`◀`・`＜` の字形と、Prefab モードで開いて見る手動の確認（計画 タスク 5 の手順 4）はしていない
- **再生成の差分**（計画 タスク 5）: 2 回目の `BuildAll()` で、`FormationSlotRow`・`FormationPage`・`OwnedPage` に、ネストした部品のインスタンスの fileID の付け直しと並び替えだけの差分が出た（fileID を伏せて並べ替えると同じ）。`FormationPage` が参照する `FormationSlotRow` の fileID は、付け直しの前後で同じだった。`Screens.asset` に差分は出なかった。`NotoSansJP-Regular SDF.asset` には、P1 から続く `_ScaleRatioA`・`_ScaleRatioC` の差分が出た（計画は「差分が無いこと」としていたが、既知の差分として戻した）
- **計画とのズレ**:
  - 行の View（`FormationSlotRowView` など 5 つ）に、P2 の `GachaLineRowView`（当時の名前は `GachaLineRow`）にならって `[DisallowMultipleComponent]` を付けた（画面の View には付けない。P2 と同じ）
  - `unity command` は、同じ PC で別のプロジェクトの Editor が開いていると、`--project-path` を付けないとそちらに送られることがあった（1 回、テストが別のプロジェクトで走った）。`unity command --project-path <client/uta の絶対パス> ...` で送る

### 画面 1/6（土台・タイトル・ホーム。2026-11-08。[計画](../../plans/2026-11-03-client-screens-foundation.md)）

- **確かめた範囲**: Editor の Play で `Bootstrap` → `Title` → `Home` の遷移（基盤の `ScreenNavigator` がシーンのスコープからページを積む）。Windows の IL2CPP のビルドと診断モード（`-uta-quit-after-check` の終了コード 0）、引数なしの起動でのタイトル → ホーム → 「準備中です。」と 540×960 のウィンドウ（ユーザーが手で確かめた。2026-11-08）
- **計画とのズレ**:
  - `FakePlayerUseCase` はタスク 1 でなくタスク 2 で作った（`DiscardNoticeState`・`MarkDiscardNoticeShown` が入るのがタスク 2 のため）
  - `ApiClient.Create` の `activityHandler` 引数は `errorHandler` の直後に置いた
  - `SignInUseCase.cs`・`StubIdolMaster.cs` は読み替え（R1・R5）で無効になったので作らず、触っていない
  - Play は Editor が背面だとループが進まないため、`EditorApplication.Step()` でフレームを送って確かめた（[unity7-evaluation.md](unity7-evaluation.md) 4章）
- モーダル（`ModalBase`・`DefaultModalBackdrop`）はこの計画では出していない。2 本目で確かめる
