---
name: develop-design-review
description: 機能実装前に仕様書またはクラス設計書をレビューし、通過、差し戻し、判断待ちを返す。仕様レビューとクラス設計レビューの工程で使う。
---

# 機能仕様とクラス設計のレビュー

## 仕様レビュー

- [機能仕様書のテンプレート](../../../docs/planning/specification/templates/planning-specification-feature-specification.md) に沿って、解く課題、ユーザーストーリー、得たい価値、今回の範囲が明確か確認する。挙動・設定・受け入れ条件を、そのストーリーと照合する。
- ゲームデザインで決めた目的・ルールと、仕様書の挙動が対応しているか確認する。
- 通常時、境界条件、失敗・取り消し時の挙動を特定できるか確認する。入力、状態、遷移や出力、設定先は対象に必要なものを確認する。
- 各受け入れ条件について、何を操作し何を観測すれば合否を判定できるか確認する。

## クラス設計レビュー

- [クラス設計書のテンプレート](../../../docs/develop/design/templates/dev-design-class-design.md) の3節を確認する。クラス一覧で責務と所属アセンブリが分かるか、主要 API で呼び出し側と契約を判断できるか、複数の連携例が一覧と API に整合しているかを確認する。
- レビュー済みの仕様とクラス設計を照合し、責務、処理の流れ、状態の所有者、生成・登録と解放、失敗時の振る舞いを確認する。
- [実装と API 設計の方針](../../../docs/develop/design/rules/dev-design-guidelines.md) と [アーキテクチャ索引](../../../docs/develop/architecture/README.md) から適用する規約を選ぶ。
- SampleGame の層間連携を扱う場合は [クラス間連携](../../../docs/develop/architecture/checklists/sample-game/dev-architecture-sample-game-class-interactions.md) を使い、契約と実装の所属アセンブリを確認する。

## 判定

確認した文書と、判定を左右した箇所・根拠・必要な修正を返す。仕様自体の変更が必要なら設計の差し戻しと区別して報告する。人の判断や確認材料がないと判定できない場合は、通過にせず不足事項を返す。
