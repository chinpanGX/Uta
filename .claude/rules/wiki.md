---
paths:
  - "uta_docs/**"
---

# wiki ページの書式

- 先頭に frontmatter を置く:
  ```
  ---
  title: ページ名
  status: draft | stable | deprecated | deferred
  updated: YYYY-MM-DD
  ---
  ```
- 他ページへのリンクは相対パスの Markdown リンクにする
- 「決まっていること」と「未決事項」を分けて書く
- 推測は推測と明記する
- 運用（Ingest・Query・Lint）と、設計書の 3 段は CLAUDE.md の「wiki の運用」「実装前のルール」
