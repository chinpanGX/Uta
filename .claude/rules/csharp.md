---
paths:
  - "**/*.cs"
---

# C# コーディング規約

書式・命名の正は `.editorconfig`（ルートが共通、各フォルダが差分）。型の名前は `uta_docs/wiki/architecture/naming.md`。主なルール:

- 波括弧は Allman（常に次の行）。`var` を使う
- 型・メソッド・プロパティ・定数・`static readonly` は PascalCase。引数・ローカル変数は camelCase
- private / internal のフィールドは接頭辞なしの camelCase（`_` を付けない）
- interface は `I`、型パラメーターは `T` で始める
- 言語バージョンに関わるルールはフォルダごとの `.editorconfig` で分けている:
  - `client/`・`shared/`・`masterdata/`: Unity にソースで入るため **C# 9 の範囲に収める**（Unity 7 で C# 14 が使えると確認できたら見直す。[ADR 0006](../../uta_docs/wiki/decisions/0006-adopt-unity-7-early.md)）（ファイルスコープ namespace、プライマリコンストラクタ、コレクション式、Index/Range は使わない）
  - `server/`: .NET 10（C# 14）。新しい C# の書き方を許す（ファイルスコープ namespace など）
- `.cs` は BOM 付き UTF-8、改行は LF
- テストのメソッド名は `Method_Condition_Result` の形を許す
- LINQ: client は ZLinq（`.claude/rules/client.md`）、shared・server は標準の `System.Linq`
