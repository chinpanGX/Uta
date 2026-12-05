---
paths:
  - "client/**"
---

# client/（Unity）の規約

Unity のコマンド（コンパイルの確認・EditMode / PlayMode のテスト・Prefab の生成・IL2CPP のビルド）は `.claude/skills/running-unity/SKILL.md`。

## LINQ は ZLinq

**クライアントの LINQ 形式の実装は ZLinq を使う**（[ADR 0023](../../uta_docs/wiki/decisions/0023-client-linq-with-zlinq.md)。2026-11-09。ユーザーの判断）

- client の手書きの asmdef には、`ZLinq.DropInGenerator` の `Everything` を、asmdef ごとの `AssemblyAttributes.cs` で付けてある。そのため標準の書き方（`using System.Linq;`）のまま ZLinq になる
- LINQ を書くファイルは、`using System.Linq;` に加えて `using ZLinq;` を書く（`ThenBy`・`ToList` などの続く呼び出しは `ZLinq` 名前空間の拡張メソッドで、無いとコンパイルエラーになる）
- 結果は構造体の `ValueEnumerable<…>` になる。`IEnumerable<T>` を受け取る所へ渡すときは `ToArray()`・`ToList()` で確定させる
- 返り値の型を `IEnumerable<T>` にしない

## Git

- Unity の `.meta` ファイルは必ずコミットする。`client/uta/Library/` などの自動生成物は入れない（`.gitignore`）
- Unity が生成する `.csproj` / `.sln` は `client/<プロジェクト名>/` 直下（現在は `client/uta/`）のみ除外する。`server/` と `shared/` のプロジェクトファイルはコミットする
