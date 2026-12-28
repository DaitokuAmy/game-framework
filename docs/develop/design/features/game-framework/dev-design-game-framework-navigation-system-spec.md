# NavigationSystem Runtime / DI Lifecycle Spec

## 目的

`NavigationEngine` における Node の runtime 寿命と、サービス登録・解決・注入のタイミングを整理するための仕様メモ。

本メモは、議論の履歴ではなく、最終的な取り扱い方針だけを記載する。

## 対象

- `NavNode`
- `NavNodeTree`
- `NavigationEngineBuilder`
- `WarmUp` / `NavNodeWarmUpHandle.Dispose`
- VContainer 利用時の `Configure` / `Resolver` / `Inject`

## 基本方針

- Node インスタンス自体は `Build()` 時に生成し、`NavigationEngine` の寿命中は常駐させる
- `Setup(...)` は構造構築専用とし、DI 初期化は行わない
- runtime context は利用時に `Standby(...)` で立ち上げ、未使用化時に `Release()` で破棄する
- `Shutdown(...)` は対になるライフサイクルではなく、Node を安全に `Release` 状態まで戻すための強制コマンドとして扱う

## ライフサイクル整理

### 構造フェーズ

- `Setup(...)`
  - `NodeId`
  - 親子関係
  - 構造上必要な参照

`Setup(...)` は 1 回だけ呼ばれる構造初期化であり、runtime context はここで作らない。

### runtime フェーズ

- `Standby(...)`
  - runtime context の開始
  - VContainer 利用時、Session はコンテナを作り、Screen は所属先の Resolver を取得する。各ノードで `Inject(this)` を実行する
- `LoadRoutine(...)`
- `InitializeRoutine(...)`
- `Activate(...)`
- `PreOpen(...)` / `OpenRoutine(...)` / `PostOpen(...)`
- `PreClose(...)` / `CloseRoutine(...)` / `PostClose(...)`
- `Deactivate(...)`
- `Terminate(...)`
- `Unload(...)`
- `Release()`
  - `Standby(...)` で立ち上げた runtime context の終了

### 強制終了

- `Shutdown(...)`
  - 現在の状態に応じて `Deactivate` / `Terminate` / `Unload` / `Release` を安全に流す
  - 目的は「その Node を未使用状態に戻す」こと

## `Standby` / `Release` の意味

`Standby > Release` を runtime context の開始と終了の対として扱う。

- `Standby(...)`
  - その Node が利用される前提を作る
- `Release()`
  - その Node が未使用になったあと、runtime context を破棄する

このため、`Configure` 由来の依存や `Resolver` の寿命は `Standby > Release` の区間に属する。

## `Setup(...)` の責務

`Setup(...)` で行うのは構造構築のみとする。

- 親子関係の接続
- `NodeId` の設定
- runtime に依存しない構造情報の保持

`Setup(...)` では次を行わない。

- `Configure(...)`
- resolver 生成
- `Inject(this)`
- `Standby(...)`

## 通常遷移の仕様

通常の `TransitionTo(...)` では、`LoadRoutine(...)` 実行前に、対象 Node までの path を親から順に `Standby(...)` する。

- 対象 path は `Root -> ... -> target`
- `Standby(...)` は `NavNodeTree` 側で path 制御する
- `NavNode` 自身は、自分自身の `Standby(...)` / `Release()` のみを担当する

不要になった Node は、`Unload(...)` 後に `Release()` 対象となる。

ただし、次のいずれかに該当する Node は保持する。

- 現在 `running` 中の path に含まれる
- いずれかの `WarmUp` path に含まれる

## 遷移経路と Refresh

- `Resolve` / `ResolveBack` はルートと履歴を参照して行き先を解決する。履歴は遷移成功後に確定する。
- 失敗またはキャンセル時は遷移先の処理を終了し、直前の経路を復元する。復元にも失敗した場合は両方の例外をハンドルに保持する。
- `RefreshBaseNodeId` が指定された場合は遷移先の経路に含まれる必要がある。指定ノードを含めた子孫側を再構築する。
- 動的ノードは 1 ID につき 1 インスタンスを使い、開くときに親へ接続する。固定ルートの履歴と動的ノードの親子経路を使って `Back` を解決する。

## WarmUp

- `Loaded` は経路の Standby と対象ノードの Load を行う。`Initialized` は対象の Initialize まで行う。
- 保持ハンドルごとに要求段階を管理する。ハンドルが解放され、遷移経路からも参照されなくなった段階を解放する。
- 動的ノードには先読み時の Session の Resolver を使う。同じ Session の対象画面から開ける。Session を離れると保持を解除する。
- 経路の再構築に影響する先読みは解除する。単一シーンを切り替える未アクティブの `SceneSessionNode` 自体への先読みは拒否する。
- エラーまたはキャンセル後は先読みの登録を解放し、再試行を許可する。

## サービスの解決と所有権

最上位を含む Session が `Standby(...)` 時にコンテナを作る。ScreenNode は最も近い Session の Resolver を借りる。動的ノードは通常遷移と WarmUp のどちらでも Session の Resolver を基準にする。

標準の `ServiceContainer` は登録済みのファクトリを初回解決時に実行し、登録元でインスタンスを共有する。子に登録がなければ親へ解決を委譲する。登録は `Seal()` または最初の `Resolve<T>()` で閉じる。所有するサービスは生成・所有登録の逆順で解放する。

VContainer の有無によって、コンパイル時にコンテナの実装を選ぶ。両構成で `Build()` は最上位 Session にコンテナを作り、`Build(globalResolver)` は渡された Resolver を最上位 Session の親として使う。

VContainer がある場合は `Configure(IContainerBuilder)` で登録し、`Resolver` の型は `IObjectResolver` になる。`Standby(...)` の前に `Inject(this)` を実行する。VContainer がない場合は標準または設定済みの独自コンテナを使い、`Configure(IServiceRegistry)` で登録する。`Resolver` の型は `IServiceResolver` になる。

外部 Resolver はアプリ側が所有し、Session が作ったコンテナは `Release()` で破棄する。Screen の `Release()` で Resolver の借用を終了する。

## 役割分担

### `NavNode`

- 自分自身の `Standby(...)`
- 自分自身の `Release()`
- 自分自身の `Load` / `Initialize` / `Activate` / `Unload`

### `NavNodeTree`

- path の `Standby(...)` 順序制御
- 遷移時の path 差分計算
- `WarmUp` / `NavNodeWarmUpHandle.Dispose` の保持管理
- 不要 path の `Release()` 判定

## 非保証事項

次は `NavigationEngine` の保証対象に含めない。

- `WarmUp` が親の scene / UI / manager 構築まで完了していること
- preload 済み Node が常に即時表示可能であること
- preload 保持理由の内部表現

利用側は、親の構築完了が必要な処理を `InitializeRoutine(...)` へ寄せて扱うことを前提とする。
