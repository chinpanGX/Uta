---
title: 実装計画: Android の実機を LAN 内のサーバーにつなぐ（スモークと IL2CPP の計算の一致）
status: ready
updated: 2026-12-09
spec: ../wiki/overview/game-spec.md
---

# 実装計画: Android の実機を LAN 内のサーバーにつなぐ（スモークと IL2CPP の計算の一致）

[game-spec.md](../wiki/overview/game-spec.md) の完了条件 7 の残り（Android の実機のスモークと、IL2CPP の計算の一致）を、LAN 内のサブ PC のサーバーにつないで終える。2026-11-17 に後へ回した [android-smoke の計画](2026-11-11-android-smoke.md) のタスク 4・5 を、接続先を `adb reverse` から LAN の IP に変えて行う。接続の決定は [build-ci.md](../wiki/architecture/build-ci.md) 4章（2026-12-09。比べた案は [raw/2026-12-09-device-server-lan.md](../raw/2026-12-09-device-server-lan.md)）。

## この計画で決めたこと

1. **サーバーはサブ PC（Windows）で動かす**（2026-12-09。ユーザーの判断）。リポジトリを clone し、CLAUDE.md「ビルド・テスト・実行」のローカルのサーバーと同じ手順（Docker Desktop の PostgreSQL・user-secrets の接続文字列・`migrate`）で起動する。違いは、待ち受けを LAN に広げる `--urls http://0.0.0.0:5000` を付けることだけ（`dotnet run --project server/Uta.Server --urls http://0.0.0.0:5000`）。サーバーのコードと `launchSettings.json` は変えない（`ServerHost.Run` は `args` をそのまま `WebApplication.CreateBuilder` に渡し、コマンドラインの `--urls` は launch profile の `applicationUrl` より優先される）
2. **公開しない**: ルーターのポートは開けない。サブ PC の Windows Defender ファイアウォールに、受信の規則を 1 つだけ足す（TCP 5000、プロファイルは「プライベート」、リモートアドレスは「ローカル サブネット」）。サブ PC のネットワークのプロファイルが「プライベート」であることを確かめる。PostgreSQL は `compose.yaml` のまま `127.0.0.1` だけで待ち受ける（LAN に出さない）
3. **サブ PC の IP を固定する**: ルーターの DHCP の予約（アドレスの固定）で、サブ PC の LAN の IP が変わらないようにする（ユーザーが行う。ルーターの機種で手順が違うので、計画には書かない）。IP が変わると、4 の値を書き換えて APK を作り直す
4. **接続先は、Android のプレイヤーではコードに書いた LAN の URL を使う**（2026-12-09。ユーザーの判断。「接続先をコードに書いてビルドすればいい」）。`ServerEndpoint` に定数 `LanServerUrl`（`"http://<サブ PC の IP>:5000"`）を足し、`#if UNITY_ANDROID && !UNITY_EDITOR` のときの既定の URL にする。Editor と Windows のプレイヤーの既定は今の `http://localhost:5000` のまま、`-uta-server-url` の起動引数で上書きできるのも今のまま。Android で起動引数を渡す手段は作らない（2026-11-16 の決定のまま）
   - リポジトリは公開だが、LAN の IP（プライベート アドレス）はインターネットから届かないので、書いてよいとした。シークレットではない
   - **IP の値はユーザーが調べてから入れる**（2026-12-09 の時点で未定）。計画の 3.1 には仮の値 `http://192.0.2.1:5000`（文書用の予約アドレス。どこにもつながらない）を書いておく。**タスク 1 を渡す前に、進行役がユーザーから IP をもらい、3.1 の `LanServerUrl` の行だけを本当の値に書き換えてコミットする**（5.2 のテストの仮の値は書き換えない）。5.2 のテストが「仮の値のままでない」ことを確かめるので、書き換え忘れはテストで落ちる
5. **アカウントのファイル**: `AccountFileName` は URL から名前を作るので、Android のアカウントは `account-http___<IP の . を _ にしたもの>_5000.dat`（例: `192.168.1.20` なら `account-http___192_168_1_20_5000.dat`）になる。IP を変えると別のアカウントになる（今の仕組みのまま。変えない）
6. **平文の HTTP/2（h2c）**: YetAnotherHttpHandler は自前のネイティブで通信するので、Android の平文の通信の制限（Network Security Config）にかからないと見込む（推測。[build-ci.md](../wiki/architecture/build-ci.md) 4章）。タスク 3 で確かめ、拒否されたら止まる（`AndroidManifest`・Network Security Config を足すかはユーザーが決める）
7. **IL2CPP の計算の一致も、この計画に入れる**（2026-12-09。ユーザーの判断）。Test Runner の Android のプレイヤー実行で、[build-ci.md](../wiki/architecture/build-ci.md) 5.2 の `SharedDomainReplay` を回す。サーバーは使わない
8. **ビルドは `build-android` のビルド用の worktree で行う**（[build-ci.md](../wiki/architecture/build-ci.md) 1章・3章。CLAUDE.md の worktree の例外）。手順は、android-smoke の計画で後へ回したタスク 4・5 の下書き（「この計画では行わない」と書いた部分）を元に、この計画の 4章に書き直した。作業はメインのチェックアウト（`C:/Work/Uta`）で行い、ビルドだけを `build-android` で行う（CLAUDE.md「Git」）
9. 端末: ユーザーの手元にある（2026-12-09。arm64・Android 8.0 以上・USB デバッグ）。機種名と Android の版はタスク 3 で実装メモに書く

## ユーザーの確認が要ること

なし（1〜4・7 は 2026-12-09 に確認した）。ただし、**タスク 1 の前に、サブ PC の LAN の IP をもらう**（決めたこと 4）。

## 0. ゲート（自動マージの判定）

### 0.1 受け入れ条件

Unity と実機が要るものは `local:`。PR 本文の「ローカル検証」に結果を書く。

```gate-accept
python3 -I .claude/skills/linting-wiki/lint_wiki.py
local: unity recompile --format json
local: EditMode のテスト（全件）
local: Android の実機のスモーク（build-ci.md 5.1）
local: Android の Test Runner のプレイヤー実行（build-ci.md 5.2）
```

### 0.2 変更してよい範囲

```gate-scope
client/uta/Assets/Scripts/Bootstrap/ServerEndpoint.cs
client/uta/Assets/Tests/EditMode/ServerEndpointTests.cs*
uta_docs/wiki/architecture/build-ci.md
uta_docs/wiki/architecture/repository-layout.md
uta_docs/wiki/architecture/master/masterdata-pipeline.md
uta_docs/wiki/architecture/unity7-evaluation.md
uta_docs/wiki/overview/game-spec.md
```

### 0.3 止まる条件

```gate-stop
- 仕様・ADR と食い違った、仕様に書いていない挙動を決める必要が出た
- テストを消す・緩める・スキップする、許容値を緩めたくなった
- 変更してよい範囲（0.2）の外を変える必要が出た（AndroidManifest・Network Security Config・link.xml・Managed Stripping・パッケージの版を含む）
- 受け入れ条件（0.1）が、直しても通らない
- サブ PC の IP がもらえていない（タスク 1 を始めない）
- 実機が LAN のサーバーにつながらない（Unavailable・平文の通信の拒否・タイムアウト）、Unity の Android のビルド（Gradle・IL2CPP の arm64・NDK）が Uta のコード以外の原因で落ちる
```

### 0.4 wiki・ADR の更新対象

```gate-wiki
uta_docs/wiki/architecture/build-ci.md
uta_docs/wiki/architecture/repository-layout.md
uta_docs/wiki/architecture/master/masterdata-pipeline.md
uta_docs/wiki/architecture/unity7-evaluation.md
uta_docs/wiki/overview/game-spec.md
```

`game-spec.md`（ゲームの仕様）を変えるので、この計画の実装の PR はゲートが needs-human を付ける。マージはユーザーが行う。

## 1. 目的と前提

- 目的: 完了条件 7 を Android の実機で満たす。スモーク（起動 → ログイン → ガチャ 1 回、もう一度起動してサインイン）と、IL2CPP の計算の一致（レッスンの再生）
- 前提（実装に入る前に確かめる。無ければ止まって報告する）:
  - PR chinpanGX/Uta#92（LAN 内のサーバーに変える決定）が `main` に入っている。この計画は、計画用のブランチ（`claude/plan-<件名>`）ではなく #92 のブランチ `claude/device-server-lan` に書いた（2026-12-09。ユーザーの指示。決定と、それを前提にした計画を 1 本の PR で通すため。どちらもゲームの仕様を変えるので、マージはユーザーが行う）。計画は #92 の中で `status: ready` にしてからマージする
  - `BuildCommands.BuildAndroidIl2Cpp`（`client/uta/Assets/Scripts/Editor/BuildCommands.cs`）と、`Assets/Tests/SharedDomainReplay/`（android-smoke の計画で作った。Windows では通った）がある
  - Unity 7（`7000.0.0a12`）の Editor に Android のモジュールが入っている（[build-ci.md](../wiki/architecture/build-ci.md) 3章の「SDK・NDK・JDK」）
  - ユーザーの手元に Android の端末と、サブ PC（Windows）がある
- 作らないもの: Android で接続先を実行時に変える手段（設定画面・起動引数・ファイル）、サーバーの常駐（サービス化・自動起動）、TLS、Tailscale、クラウド（dev 環境）
- `$ADB` は [build-ci.md](../wiki/architecture/build-ci.md) 3章の同梱の `adb.exe`。`<Unity>` は `7000.0.0a12` の `Unity.exe`

## 2. 触るファイル

パスはリポジトリのルートから。`client/uta/Assets/` は `Assets/` と略す。

| 操作 | パス | 中身 | タスク |
|---|---|---|---|
| 変更 | `Assets/Scripts/Bootstrap/ServerEndpoint.cs` | 3.1 | 1 |
| 作成 | `Assets/Tests/EditMode/ServerEndpointTests.cs`（`.meta` は Unity が作る） | 5.2 | 1 |
| 変更 | `uta_docs/wiki/architecture/build-ci.md` | 冒頭（計画へのリンク）・4章（4.1 を足す）・5.1・6章を決定に合わせる（タスク 2）、冒頭（このページの状態）・3章・5.3 を結果に直す（タスク 5） | 2・5 |
| 変更 | `uta_docs/wiki/architecture/repository-layout.md` | 11.1 を決定に合わせる（タスク 2）、7章・8章の表を結果に直す（タスク 5） | 2・5 |
| 変更 | `uta_docs/wiki/architecture/master/masterdata-pipeline.md` | 8章の表の Android の状態 | 5 |
| 変更 | `uta_docs/wiki/architecture/unity7-evaluation.md` | 2章の表に Android の結果を足す、3.3・5章の Android の記述を結果に直す | 5 |
| 変更 | `uta_docs/wiki/overview/game-spec.md` | 完了条件 7 の記述、dev 環境の項、順 8 の行 | 5 |

触らないもの: サーバーのコード・`launchSettings.json`・`compose.yaml`、`BuildCommands.cs`、`ProjectSettings.asset`、`BootstrapEntry.cs`（`ServerEndpoint.Resolve(args)` の呼び方は変えない）。

## 3. 型とシグネチャ

### 3.1 `ServerEndpoint`（`Assets/Scripts/Bootstrap/ServerEndpoint.cs`）

今の `Resolve(string[])` と `AccountFileName(string)` は残す。足すもの・変えるもの:

```csharp
public static class ServerEndpoint
{
    // サブ PC の LAN の URL。Android のプレイヤーの既定（build-ci.md 4章）。IP はユーザーからもらった値にする
    public const string LanServerUrl = "http://192.0.2.1:5000"; // 仮の値。タスク 1 の前に進行役が本当の値に書き換える（決めたこと 4）

    // Editor・Windows の既定（今の値のまま）
    public const string LocalServerUrl = "http://localhost:5000";

#if UNITY_ANDROID && !UNITY_EDITOR
    private const string DefaultUrl = LanServerUrl;
#else
    private const string DefaultUrl = LocalServerUrl;
#endif

    private const string UrlOption = "-uta-server-url";

    // 今の Resolve(string[]) は、Resolve(commandLineArgs, DefaultUrl) を返すだけにする
    public static string Resolve(string[] commandLineArgs);

    // 足す。起動引数の -uta-server-url があればその値、無ければ defaultUrl。ループは今の Resolve のまま
    public static string Resolve(string[] commandLineArgs, string defaultUrl);

    public static string AccountFileName(string serverUrl); // 変えない
}
```

- `LanServerUrl` の値は `http://` + IPv4 アドレス + `:5000`。ホスト名は使わない（Android から Windows のホスト名の名前解決ができる保証が無い）
- C# 9 の範囲（`client/` は C# 9）。名前空間は `Uta.Client.Bootstrap` のまま

## 4. タスク

### タスク 1: `ServerEndpoint` に LAN の URL を足す（実装担当）

**始める前に（進行役）**: ユーザーからサブ PC の LAN の IP をもらい、3.1 の `LanServerUrl` の行の `192.0.2.1` を本当の値に書き換えてコミットしてから渡す（決めたこと 4）。もらえなければ始めない。EditMode の全件の今の件数を回して実装メモに書く（5.1 の期待する件数の元）。

触る: 2章のタスク 1 の行。参照: 決めたこと 4・5、3.1、5.2。

手順（実装担当）:
1. 3.1 のとおり `ServerEndpoint.cs` を直す（`LanServerUrl` の値は 3.1 に書いてあるものをそのまま写す）
2. 5.2 の `ServerEndpointTests` を書く。新しい `.cs` は BOM 付き UTF-8・LF（`.claude/rules/csharp.md`）。`.meta` は作らない（Unity が作る）

確かめ方: 5.1 の表のタスク 1 の行。実装担当は書くだけで、`unity recompile` と EditMode のテストは進行役が回す（Editor が要るため）。

### タスク 2: サブ PC でサーバーを起動し、手順を build-ci.md に書く（進行役とユーザー）

触る: 2章の表のタスク 2 の分（`build-ci.md` の冒頭・4章・5.1・6章、`repository-layout.md` の 11.1）。

手順:
1. ユーザーに、サブ PC で次を頼む（Windows の PowerShell。リポジトリのルートで）。終わったら結果を聞く
   1. Docker Desktop と .NET 10 SDK を入れ、リポジトリを clone する（`main` の最新）
   2. `server/.env.example` を `server/.env` に写して `POSTGRES_PASSWORD` を書く
   3. `docker compose --env-file server/.env -f server/compose.yaml up -d --wait`
   4. `dotnet user-secrets set "ConnectionStrings:Default" "<接続文字列>" --project server/Uta.Server`（値は手元の PC と同じ形。リポジトリに入れない）
   5. `dotnet run --project server/Uta.Server -- migrate`
   6. ファイアウォールの規則を足す（管理者の PowerShell。1 回だけ）: `New-NetFirewallRule -DisplayName "Uta server (LAN)" -Direction Inbound -Protocol TCP -LocalPort 5000 -Profile Private -RemoteAddress LocalSubnet -Action Allow`。`Get-NetConnectionProfile` の `NetworkCategory` が `Private` であることを確かめる（`Public` なら、Windows の設定でネットワークを「プライベート」にする）
   7. `dotnet run --project server/Uta.Server --urls http://0.0.0.0:5000` で起動し、ログに `Now listening on: http://0.0.0.0:5000` を含む行が出ることを確かめる（ログは JSON の形なので、行の中の値に出る）。初回の起動で Windows のファイアウォールのダイアログが出たら、「プライベート ネットワーク」だけを許可する（「パブリック」は許可しない）
   8. 手元の PC（同じ LAN）から `Test-NetConnection <サブ PC の IP> -Port 5000` の `TcpTestSucceeded` が `True` になることを確かめる
2. 手順 1 の結果を見て、[build-ci.md](../wiki/architecture/build-ci.md) を直す:
   - 冒頭: 「実装計画は [plans/2026-11-11-android-smoke.md](…)」の後に「と plans/2026-12-09-android-lan-smoke.md へのリンク（LAN 内のサーバーにつなぐ）」を足す
   - 4章: 「接続先（サブ PC の LAN の IP）の渡し方、…計画で決める（6章）」の箇条を、決めたこと 4（Android は `ServerEndpoint.LanServerUrl` の定数。IP が変わったら書き換えて APK を作り直す）に直す。「（2026-11-16 の案。使わない）」の `adb reverse` の箇条は消す。`-uta-server-url` の箇条の「（…LAN の IP の渡し方は上の計画で決める）」を「（Android の接続先は `LanServerUrl`）」に直す。h2c の箇条の「計画のタスク 4 で確かめる」を「LAN 内のサーバーにつなぐ計画のタスク 3 で確かめる」に直す。アカウントのファイルの箇条の `account-http___localhost_5000.dat` を、決めたこと 5 のファイル名に直す。サブ PC の起動の手順（上の 1 の 2〜8。ファイアウォールの規則とプロファイルを含む）を「### 4.1 サブ PC でのサーバーの起動と確かめ方」として 4章の末尾に足す。4.1 の番号は 1 から振り直す（上の 1 の 2 → 4.1 の 1、…、8 → 7。PostgreSQL の起動 `docker compose … up` が 4.1 の手順 2、サーバーの起動 `dotnet run … --urls …` が 4.1 の手順 6）
   - 5.1: 手順 1 を「サブ PC でサーバーを起動する（4.1 の手順 2・6）」に、手順 2 を `adb install -r <APK>`・`adb shell pm clear com.chinpangx.uta` だけに（`adb reverse` を消す）直す。冒頭の注記（「下の手順 1・2 のサーバーの起動と接続（`adb reverse`）は 2026-11-16 の案のもので、…書き直す」）を消す
   - 6章: 「実機に LAN 内のサーバーの接続先を渡す方法（…）」の行を消す（決まったため）
3. [repository-layout.md](../wiki/architecture/repository-layout.md)（`updated` を実施日に）11.1: 環境の表の「LAN 内のサブ PC」の行の API の列「`dotnet run`（ローカル（開発）と同じ手順）」を「`dotnet run --urls http://0.0.0.0:5000`（build-ci.md 4.1 へのリンク）」に直す。表の下の箇条の「接続先の渡し方は LAN 内のサーバーにつなぐ計画で決める」を「Android の接続先は `ServerEndpoint.LanServerUrl`（build-ci.md 4章へのリンク）」に直す
4. `python3 -I .claude/skills/linting-wiki/lint_wiki.py` のエラーが 0（リンクは、書き込むページからの相対パスで書く）

止まる条件: 手順 1 の 8 が `False`（ファイアウォール・プロファイルを確かめても通らない）。

### タスク 3: Android のビルドとスモーク（進行役とユーザー。スパイク）

android-smoke の計画で後へ回したタスク 4 の下書きを、この計画に合わせて書き直したもの。タスク 1・2 の後。

手順:
1. ユーザーに、端末を USB でつなぎ USB デバッグを許可するよう頼む。`"$ADB" devices -l` に端末が `device` で出るのを確かめる。`"$ADB" shell getprop ro.product.cpu.abi` が `arm64-v8a`、`ro.build.version.sdk` が 26 以上であることを確かめる。機種名（`ro.product.model`）と Android の版（`ro.build.version.release`）を実装メモに書く
2. ビルド用の worktree を用意する（初回だけ。`C:/Work/Uta-wt/build-android` が既にあれば 3 へ）: メインのチェックアウトで `git worktree add --detach C:/Work/Uta-wt/build-android HEAD` → `git worktree lock --reason "ビルド専用。Library を消さない（build-ci.md 1章）" C:/Work/Uta-wt/build-android`
3. `git -C C:/Work/Uta-wt/build-android checkout --detach <タスク 1 のコミット>`。メインのチェックアウトの `client/uta/Assets/Packages/` を `C:/Work/Uta-wt/build-android/client/uta/Assets/Packages/` にコピーし直す（NuGet の DLL は Git に入っていないため）
4. ビルドする（`run_in_background`。初回は Library の作成と Android のインポートで長い）:
   `<Unity> -batchmode -nographics -projectPath C:/Work/Uta-wt/build-android/client/uta -buildTarget Android -executeMethod Uta.Client.Editor.BuildCommands.BuildAndroidIl2Cpp -logFile <スクラッチパッド>/android-build.log`
   終了コード 0 と `C:/Work/Uta-wt/build-android/client/uta/Build/Android/Uta.apk` ができたことを確かめる。ビルドのあと `git -C C:/Work/Uta-wt/build-android status --short` に出たファイルは、消さずに実装メモに書く（ビルド用の worktree のものはコミットしない）
5. ユーザーに、サブ PC でサーバーを起動してもらう（[build-ci.md](../wiki/architecture/build-ci.md) 4.1 の手順 2・6。タスク 2 で書いたもの）。端末とサブ PC が同じ Wi-Fi にいることも確かめてもらう
6. `"$ADB" install -r C:/Work/Uta-wt/build-android/client/uta/Build/Android/Uta.apk`、`"$ADB" shell pm clear com.chinpangx.uta`、`"$ADB" logcat -c`。logcat を絞らずに `"$ADB" logcat > <スクラッチパッド>/android-logcat.txt` で背面で取り始める（クラッシュの行は `Unity` のタグに出ないため）。`adb reverse` は実行しない
7. ユーザーに、[build-ci.md](../wiki/architecture/build-ci.md) 5.1 の手順 4 を頼む。終わったら知らせてもらい、進行役が `"$ADB" shell am force-stop com.chinpangx.uta`（手順 5）を実行してから、手順 6 を頼む。終わったら、`AskUserQuestion` で 2 つ聞く: 「手順 4・6 でエラーのダイアログが出ましたか」（出なかった／出た）、「手順 4 でガチャの結果が表示されましたか」（表示された／されなかった）
8. logcat を止め、5.1 の「通ったとみなすもの」を確かめる。接続先が `LanServerUrl` だと分かる行が logcat にあれば実装メモに写す（無ければ「ログに無い」と書く。ログを足すコードは書かない）

止まる条件（当たったら、回避の実装を書かずに止まり、ログの該当箇所を添えて報告する。Windows で代えるかはユーザーが決める。[build-ci.md](../wiki/architecture/build-ci.md) 5.3）:

- 手順 1 で端末がつながらない。長いビルドの前に止まる
- 手順 4 で、Uta のコードや設定ではなく Unity の Android のビルド（Gradle・`AndroidPlayerBuildProgram`・IL2CPP の arm64・NDK）が失敗する
- 手順 4 で、Uta のコードや設定が原因で失敗し、直すのに計画にない設計判断が要る（Managed Stripping・`link.xml`・パッケージの版を変えるなど）
- 手順 7 で、起動しない・通信できない（`Unavailable`・平文の通信の拒否・タイムアウト）・型が見つからない（`MissingMethodException`・`ExecutionEngineException`・VContainer の解決の失敗）・マスタを読めない。通信できないときは、先にサブ PC のサーバーのログに要求が届いているかと、ファイアウォール・ネットワークのプロファイル（4.1）をユーザーに確かめてもらい、それでも通らなければ止まる

境界: アプリのデータを消してから始める（1 回目はサインアップの経路、5.1 の手順 6 がサインインの経路）。ガチャ通貨は初期付与で単発を引ける。

確かめ方: 5.1 の表のタスク 3 の行。

### タスク 4: Android の実機で Test Runner を回す（進行役）

android-smoke の計画で後へ回したタスク 5 の下書きを、この計画に合わせて書き直したもの。タスク 3 の後。サーバーは使わない。

手順:
1. 端末が `"$ADB" devices` に `device` で出ていることを確かめ、ユーザーに画面のロックを外したままにしてもらう
2. `build-android` の worktree が、タスク 3 で回したのと同じコミットであることを確かめる（違えばタスク 3 の手順 3）
3. 実行する（`run_in_background`）:
   `<Unity> -batchmode -projectPath C:/Work/Uta-wt/build-android/client/uta -buildTarget Android -runTests -testPlatform Android -assemblyNames Uta.Client.Tests.SharedDomainReplay -testResults <スクラッチパッド>/android-replay.xml -logFile <スクラッチパッド>/android-replay.log`
4. [build-ci.md](../wiki/architecture/build-ci.md) 5.2 の「通ったとみなすもの」（Android）を確かめる

止まる条件: 仕組みが動かない（テスト用のプレイヤーのビルド・インストール・起動の失敗）、30 分たっても結果のファイルができずログが 5 分以上増えない、テストが落ちる。Test Runner はテスト用のプレイヤーを開発ビルドで作り、パッケージ名を `com.UnityTestRunner.UnityTestRunner` に変えて入れる（Test Framework 1.9.0 のソースによる。実行で確かめていない）。インストールや起動で止まったときは、`"$ADB" shell pm list packages | grep -i unitytestrunner` の結果も報告に添える。

確かめ方: 5.1 の表のタスク 4 の行。

### タスク 5: 結果を wiki に記録する（進行役）

1. [unity7-evaluation.md](../wiki/architecture/unity7-evaluation.md)（`updated` を実施日に）。3.3 の「**Android / iOS** の実機ビルド（Android は、LAN 内のサーバーにつないで確かめる。…）」と、5章の「Android / iOS の実機ビルド（3.3）。…Android は LAN 内のサーバーにつないで確かめる…」を、Android は確かめた（<実施日>。2章）として iOS だけを残す形に直す。3.3 の「Managed Stripping を上げたとき・iOS / Android での VContainer」の項目は、既定の Stripping の Android で通ったなら、見出しの「iOS / Android」を「iOS」に、括弧の中を「（既定の Stripping の Windows・Android の IL2CPP では通った）」に直す。2章の表の末尾に 2 行足す（列は表の既存の列に合わせる。日付は実施日）:
   - 項目「Android の実機（IL2CPP・arm64）のスモーク。LAN 内のサブ PC のサーバーに h2c でつなぎ、起動 → サインアップ → ガチャ単発 → 再起動 → サインイン」、結果（端末の機種名・Android の版と、5.1 の「通ったとみなすもの」の結果）、方法「手動（build-ci.md 5.1 へのリンク）」
   - 項目「Test Runner の Android のプレイヤー実行と、IL2CPP の計算の一致（`SharedDomainReplay`）」、結果（`<test-run>` の件数と `platform=`）、方法「バッチモードの `-runTests -testPlatform Android`（build-ci.md 5.2 へのリンク）」
2. [build-ci.md](../wiki/architecture/build-ci.md): 冒頭の「このページの状態」と 3章の「確かめていないもの」を、確かめた結果に直す（確かめたものは「確かめたもの」の箇条に移し、日付を付ける）。5.3 の最後の段落の「計算の一致は 5.2 の Windows の結果で代えた」の後に「。<実施日> に Android の実機で確かめた」を足す。`updated` を実施日に
3. [repository-layout.md](../wiki/architecture/repository-layout.md)（`updated` を実施日に）: 7章の「Android は LAN 内のサーバーにつないで確かめる」を「Android は <実施日> に LAN 内のサーバーにつないで確かめた」に直す。8章の表の 2 行（`shared/` の `file:` 取り込みの行と、MasterMemoryAddons のバイナリの行）の「**未確認**: Android・iOS」「Android・iOS は未確認」を、Android で確かめた結果（タスク 3 のスモークで通ったなら「Android（IL2CPP）でも通った（<実施日>）。iOS は未確認」）に直す
4. [masterdata-pipeline.md](../wiki/architecture/master/masterdata-pipeline.md)（`updated` を実施日に）: 8章（アドオンの改善バックログ）の表の「Unity での読み込みの確認」の行の状態の列の「Android・iOS は未確認」を、タスク 3 のスモークで通ったなら「Android の IL2CPP のプレイヤーでも確認済み（<実施日>）。iOS は未確認」に直す
5. [game-spec.md](../wiki/overview/game-spec.md)（`updated` を実施日に）: 完了条件の表の下の dev 環境の項の「Android の実機の確かめ（条件 7 の残り）は、デプロイを待たず、LAN 内のサブ PC のサーバーにつないで行う」を「…つないで行った（<実施日>）」に直す。完了条件 7 の確かめ方の列の「Android の実機（スモークと一致）は、LAN 内のサブ PC のサーバーにつないで確かめる（…）」を、「Android の実機（スモークと一致）は、<実施日> に LAN 内のサブ PC のサーバーにつないで確かめた（build-ci.md 5章へのリンク）」に直す。「実装計画の単位と順」の順 8 の行の「（2026-11-17。Android の実機はクラウド化の後に回した）」の後に「。<実施日> に Android の実機で確かめた（この計画へのリンク）」を足す
6. この計画を `status: done` にし、`updated` を実施日にする
7. `python3 -I .claude/skills/linting-wiki/lint_wiki.py` のエラーが 0（リンクは、書き込むページからの相対パスで書く）

タスク 3・4 のどちらかが止まる条件に当たり、ユーザーが Windows で代えると決めたときは、1〜5 のうち確かめたものだけを書き、確かめていないものは「確かめていない（理由）」と書く。この計画は `in-progress` のままにする。

## 5. 動作検証

### 5.1 タスクごとの確かめ方

`unity recompile`・EditMode のテストの回し方は CLAUDE.md「ビルド・テスト・実行」と `running-unity` スキル（`client/uta` で、Editor を開いたまま）。

| タスク | コマンド | 期待する結果 |
|---|---|---|
| 1 | `unity recompile --format json` → EditMode の全件 | エラー 0・警告 0。失敗 0。`ServerEndpointTests` の 4 件が通る（全体は、タスク 1 の前に実装メモに書いた件数 + 4） |
| 2 | サブ PC で `dotnet run --project server/Uta.Server --urls http://0.0.0.0:5000`、手元の PC で `Test-NetConnection <IP> -Port 5000`。`python3 -I .claude/skills/linting-wiki/lint_wiki.py` | ログに `Now listening on: http://0.0.0.0:5000`。`TcpTestSucceeded : True`。lint のエラー 0 |
| 3 | `BuildAndroidIl2Cpp`（タスク 3 の手順 4）→ 実機で [build-ci.md](../wiki/architecture/build-ci.md) 5.1 | 終了コード 0 と `Uta.apk`。5.1 の「通ったとみなすもの」が全部そろう |
| 4 | `-runTests -testPlatform Android -assemblyNames Uta.Client.Tests.SharedDomainReplay`（タスク 4 の手順 3） | `<test-run>` が `total="3" passed="3" failed="0"`、`Player_IsIl2CppPlayer` の `<output>` の `platform=Android` |
| 5 | `python3 -I .claude/skills/linting-wiki/lint_wiki.py` | 終了コード 0 |

### 5.2 足すテストケース

`Assets/Tests/EditMode/ServerEndpointTests.cs`（名前空間 `Uta.Client.Tests`、`using NUnit.Framework;`・`using Uta.Client.Bootstrap;`。既存の EditMode のテストの書き方に合わせる）:

| テスト | 入力 | 期待 |
|---|---|---|
| `Resolve_WithUrlOption_ReturnsOptionValue` | `Resolve(new[] { "Uta.exe", "-uta-server-url", "http://10.0.0.5:5000" }, "http://default:5000")` | `"http://10.0.0.5:5000"` |
| `Resolve_WithoutUrlOption_ReturnsDefault` | `Resolve(new[] { "Uta.exe" }, "http://default:5000")` | `"http://default:5000"` |
| `Resolve_OptionWithoutValue_ReturnsDefault` | `Resolve(new[] { "Uta.exe", "-uta-server-url" }, "http://default:5000")` | `"http://default:5000"`（値の無い最後の引数は無視する。今のループのまま） |
| `LanServerUrl_IsSetToLanAddress` | `ServerEndpoint.LanServerUrl` | `Assert.AreNotEqual("http://192.0.2.1:5000", ServerEndpoint.LanServerUrl)`（仮の値のままでない）と `Assert.That(ServerEndpoint.LanServerUrl, Does.Match(@"^http://\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}:5000$"))` |

### 5.3 受け入れ

1. 進行役（Editor を開いたまま）: `unity recompile --format json` がエラー 0・警告 0。EditMode の全件が失敗 0
2. タスク 3 の 5.1 の「通ったとみなすもの」がそろった（実機のスモーク）
3. タスク 4 の `total="3" passed="3" failed="0"`・`platform=Android`
4. `python3 -I .claude/skills/linting-wiki/lint_wiki.py` のエラー 0

この計画は `server/`・`shared/` を触らないので、`dotnet build Uta.slnx`・サーバーのテストは回さない。

## 6. 未決事項

なし。サブ PC の LAN の IP は、設計の判断ではなく入力の値なので、未決事項にしない（タスク 1 の前提。もらえなければタスク 1 を始めない: 0.3）。

## 7. 実装メモ

| タスク | 状態 | コミット | 計画とのズレ・確認できていないこと |
|---|---|---|---|
| 計画 | ready | 29e4456 ほか | レビュー: 実装可能性 2 回目で、タスク 1 は「質問せずに書ける」。整合性 2 回目の Important 3 件（4.1 の番号、2章の表と本文の食い違い、repository-layout.md 11.1 の行）と、両方の Minor を直した（3 回目は出していない）。未対応の Minor: 用語集に「サブ PC」「スモーク」が無い（任意）。build-ci.md 1章の `tools/worktree-pool.sh` の記述が CLAUDE.md（2026-12-08）と食い違うのは、この計画の範囲の外（既存の古さ） |
