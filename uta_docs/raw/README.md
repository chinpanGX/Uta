# uta_docs/raw

変更しない一次資料の置き場。

- 調査ログ、ライブラリの README 抜粋、検証結果、観察メモなど
- 一度置いたファイルは書き換えない（訂正は新ファイルで）
- ファイル名は `YYYY-MM-DD-件名.md` を推奨
- 既存作品の素材（画像・音源・データ）は置かない（[ADR 0001](../wiki/decisions/0001-ip-policy.md)）

置いた内容は `uta_docs/wiki/` に反映し、`index.md` を更新する。変更の記録はコミットメッセージに書く（[ADR 0018](../wiki/decisions/0018-change-log-from-git.md)）。

- [2026-10-26-reference-structure-research.md](2026-10-26-reference-structure-research.md) — 参考作品の構造調査メモ
- [2026-11-01-wiki-log.md](2026-11-01-wiki-log.md) — 2026-11-01 まで wiki に置いていた更新履歴（追記しない）
- [2026-11-01-masterdata-unity-spike.md](2026-11-01-masterdata-unity-spike.md) — マスタを Unity に取り込む計画のための、アドオンのツールでの確認
- [2026-11-08-naming-and-layers-decisions.md](2026-11-08-naming-and-layers-decisions.md) — 命名規則と層の中身（マスタの参照範囲、エンティティと Repository、クライアントの Application）の相談で決まったこと
- [2026-11-08-presentation-rules-decisions.md](2026-11-08-presentation-rules-decisions.md) — 上の続き。Presentation 層のルール（Args と ViewDto、DtoFactory、読み取り専用のリポジトリの IF）
- [2026-11-08-naming-remaining-decisions.md](2026-11-08-naming-remaining-decisions.md) — 上の 2 本の続き。Request と Result、`ProduceView` と `Uta` 接頭辞の改名、Catalog の IF をやめる、命名規則の置き場、ADR の分け方
- [2026-11-09-player-level-from-exp.md](2026-11-09-player-level-from-exp.md) — プレイヤー Lv を経験値の累計から計算する決定（2026-11-03。wiki に未反映）と論点
- [2026-12-09-device-server-lan.md](2026-12-09-device-server-lan.md) — 実機をつなぐサーバーを、クラウドから LAN 内のサブ PC に変える決定と、比べた案
