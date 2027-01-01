---
name: art-wireframe-review
description: 機能仕様と照合し、画面遷移やワイヤーフレームが実装に渡せるかをレビューする。
---

# ワイヤーフレームのレビュー

- レビュー済みの機能仕様からユーザーストーリーと受け入れ条件を読み、どの画面・操作で達成するか照合する。
- 画面の入口と遷移先、主操作、戻る・取り消す操作が定義されているか確認する。読み込み中、空、エラー、操作不可などは対象機能で生じる状態を確認する。
- 表示項目と情報の優先順位、入力とフォーカス、操作後の反応が、クラス設計や実装へ渡せる粒度か確認する。
- SampleGame の UI では [アートコンセプト](../../../docs/art/direction/features/sample-game/art-direction-sample-game-art-concept.md) と [UI デザインガイドライン](../../../docs/art/direction/rules/sample-game/art-direction-sample-game-ui-design-guidelines.md) を参照する。
- 通過・差し戻し・判断待ちを返す。指摘には対象の画面や状態、根拠、必要な修正を添える。機能仕様の変更が必要な指摘は、画面設計の修正と区別する。
