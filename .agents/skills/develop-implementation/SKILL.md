---
name: develop-implementation
description: このリポジトリの C# 実装・修正・テスト追加で、変更に合う規約と検証手順を選ぶ。
---

# C# の実装と修正

1. 変更する型と通常の呼び出し経路を確認する。[C# チェックリスト](../../../docs/develop/coding/checklists/dev-coding-csharp.md) から変更に関係する項目を選び、参照先の [ガイドライン](../../../docs/develop/coding/rules/dev-coding-guidelines.md) と [実装例](../../../docs/develop/coding/rules/dev-coding-examples.md) の該当箇所を読む。
2. SampleGame の機能を変更するときは [開発スキルの索引](../../../docs/develop/architecture/rules/sample-game/README.md#samplegame-開発用のスキル) から対象の領域を選ぶ。SampleGame や SampleGameEngine の層・型の配置・公開範囲・DI を変えるときは [sample-game-architecture](../sample-game-architecture/SKILL.md) を使う。GameFramework の API・寿命・依存方向を変えるときは [アーキテクチャ索引](../../../docs/develop/architecture/README.md#作業から引く) から該当する設計資料を選ぶ。
3. 変更後はチェックリストの該当項目を変更した型全体で確認する。機能開発ワークフローでは変更した C# のパスを工程結果に含め、整形と結合検証をランナーへ渡す。直接の修正では [指定ファイルの整形](../../../tools/develop/README.md#c-の整形)、[Roslyn の規約検査](../../../tools/develop/roslyn/README.md#指定ファイルを検査する)、変更に関係するテストで確認する。
