---
name: sample-game-architecture
description: SampleGame の機能を複数の層に分解する、Session を追加する、DI 登録やアセンブリ参照、internal と public を見直すときに使う。クラスの責務や配置に関する設計相談にも使う。
---

# SampleGame の層とセッション

[実装ルール](../../../docs/develop/architecture/rules/sample-game/README.md) を起点に、依頼された操作を一つ選ぶ。設計相談では、ソースで確認した事実、変更案、判断が変わる具体例を区別する。実装依頼では下記のうち変更する部分をつなぐ。

## 一つの操作を分解する

- 同じ機能の通常経路と、解除・再入場の経路をたどる。入力元、成立条件を持つモデル、UseCase の呼び出し順、出力先、所有者を特定する。例は [ミッション選択](../../../docs/develop/design/features/sample-game/examples/dev-design-sample-game-mission-selection.md) か [ジャンプ](../../../docs/develop/design/features/sample-game/examples/dev-design-sample-game-player-jump.md) を選ぶ。
- [クラスの配置と公開範囲](../../../docs/develop/architecture/rules/sample-game/dev-architecture-sample-game-class-placement.md) で契約と実装を分ける。操作を依頼する側が必要とする機能に絞って Port を定義し、既存の Port で足りるならそこを使う。参照を取れるという理由で Node や Coordinator に処理を集めない。
- UseCase 同士、DomainService 同士、Presenter 同士、Repository 同士、Gateway 同士など、手続きを担当する同じ役割のクラス間の呼び出しを禁止する。処理の組み立てには、アセンブリ設計の依存方向に従い、必要な責務を持つ別の役割を直接使う。複数の UseCase または複数の DomainService が共有する手順は同じ層の internal な `…Processor` に置き、各利用元が new して保持する。DI には登録しない。ゲームの状態を UseCase や Processor に置かず、依存先のフィールド名には役割を含める。[クラスの配置](../../../docs/develop/architecture/rules/sample-game/dev-architecture-sample-game-class-placement.md) を確認する。
- モデルは DomainService 内の `internal ModelStore` が生成・保持・解放する。UseCase は DomainService を使う。複数体を扱う場合は、定義を選ぶ ID と実体を選ぶ ID を区別する。

## セッションに組み込む

1. 新しい遷移先なら、親 Node、遷移経路、Navigator の契約と実装、次へ渡す値を確認する。既存セッション内の機能は、そのスコープで登録できるかを見る。
2. シーンの ServiceInstaller は Inspector で受ける MonoBehaviour を登録する。SessionNode の `Configure` が UseCase、Gateway、Repository、Coordinator などの実装を接続する。複数契約から同じ状態を読むときは、一つのインスタンスを共有する。
3. Node の各段階から SessionUseCase を呼ぶ。ロードが途中で終わる経路も含め、利用を止めてから依存先を解放できる順にする。個別操作は機能別 UseCase に置く。

## 境界を確認する

- [アセンブリ設計](../../../docs/develop/architecture/rules/sample-game/dev-architecture-sample-game-assembly-design.md) と実際の `.asmref` を照合する。DI 登録、公開型の引数、型引数も参照に含む。View から Core など他の `SampleGame.*` を参照する必要が生じたら、View が読む型と Presenter の変換を見直す。
- 参照の変更時はリポジトリのルートで `python .agents/skills/sample-game-architecture/scripts/check_assemblies.py` を実行する。[スクリプト](scripts/check_assemblies.py) は Runtime の層間参照を一覧にし、View と SampleGameEngine の独立性、エンジン参照を持たない層の設定、機能フォルダ直下の `.asmref` を検査する。他の層の参照は一覧と設計文書を照合し、外部パッケージの参照解決や C# の可視性は Unity のコンパイルで確認する。
- 対象セッションを終了して再入場し、購読や Tick が重複せず、前のセッションの選択や Actor が意図せず残らないことを確かめる。基盤の不足が見つかったら、必要な API とゲーム側で判断する範囲を切り分けて報告する。
