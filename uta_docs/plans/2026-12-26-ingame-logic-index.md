---
title: 実装計画: 相談・おでかけ、サポートカードの発動、後回しのカード効果（索引）
status: draft
updated: 2026-12-26
spec: ../wiki/overview/game-spec.md, ../wiki/systems/produce.md, ../wiki/systems/idol-support.md, ../wiki/systems/lesson-card.md
---

# 実装計画: 相談・おでかけ、サポートカードの発動、後回しのカード効果（索引）

[game-spec.md](../wiki/overview/game-spec.md)「上級の次」の 2〜4 を、6 本の計画に分けて作る。このページは順番と、共通の決まりだけを書く。索引は実装しないので、`status` は `draft` のままにする。各計画の状態は、それぞれの frontmatter が正。

## 順番

| 順 | 段 | 計画 | 前提 |
|---|---|---|---|
| 1 | A | [相談・おでかけ 1/2 ドメインとサーバー](2026-12-26-consult-outing-server.md) | なし |
| 2 | A | [相談・おでかけ 2/2 画面](2026-12-26-consult-outing-client.md) | 1 |
| 3 | B | [サポートカードの発動 1/2 ドメインとサーバー](2026-12-26-support-activation-server.md) | 2 |
| 4 | B | [サポートカードの発動 2/2 画面](2026-12-26-support-activation-client.md) | 3 |
| 5 | C | [後回しのカード効果 1/2 ドメインとサーバー](2026-12-26-deferred-effects-server.md) | 4 |
| 6 | C | [後回しのカード効果 2/2 画面](2026-12-26-deferred-effects-client.md) | 5 |

## 共通の決まり

- 1 本ずつ、上の順に実装する。並行しない。`StateVersion`・`RuleVersion`・`Common` のキーを、段ごとに順に動かすため
- 各段の 1/2 が `main` に入ってから 2/2 が入るまで、クライアントはその段の新しい局面を進められない。続けて実装する
- 仕様の規則は、2026-12-26 にユーザーが了承した（#110）
- 3章の C# は、書いてある型・名前・引数のとおりに書く。省略した本体は「処理」の箇条書きのとおりに書く
- 新しい `.cs` は BOM 付き UTF-8・LF。`shared/`・`client/`・`masterdata/` は C# 9 の範囲で書く（`shared/` は `record`・`init` を使わない）。`shared/`・`client/` の新しいファイルの `.meta` は、Unity に作らせて同じ PR に入れる
- 期待値を書き換えてよい既存のテストは、各計画の「期待値の書き換え」の表にあるものだけ。ほかが落ちたら、止まって報告する
- 数値の一覧（行数・件数）は、コードと仕様を読んで数えたもの。計画のコードは試しに当てていない
