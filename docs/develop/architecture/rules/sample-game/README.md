# SampleGame の責務と実装ルール

[アーキテクチャ索引](../../README.md) でパッケージとアプリの分担を確認したら、追加する操作を一つ選び、**誰が受け取り、誰が成立を決め、誰に結果を伝え、いつ解放するか**を追う。出撃準備とバトルは同じ規則で分解する。

| 追いたい操作 | 実装例 |
| --- | --- |
| クラス名から配置先を探し、`internal` と `public` を選ぶ | [サフィックス別の配置と公開範囲](dev-architecture-sample-game-class-placement.md) |
| 新しい層のフォルダを作る、アセンブリの参照を確認する | [アセンブリ設計と参照表](dev-architecture-sample-game-assembly-design.md) |
| ミッションを選び、出撃を確定する | [OutGame](../../../design/features/sample-game/dev-design-sample-game-out-game.md) |
| 出撃条件、群れの判定、結果と戦績を追う | [バトル仕様](../../../../planning/game-design/features/sample-game/planning-game-design-sample-game-battle.md) |
| ステージを開き、プレイヤーを動かす | [Battle](../../../design/features/sample-game/dev-design-sample-game-battle.md) |
| 生成済みの Actor を操作する、表示を差し替える | [Actor](../../../design/features/sample-game/dev-design-sample-game-actors.md) |
| 溜め攻撃、コンボ、投げ技、パズルの出現演出を設計する | [基礎状態とアクション](../../../design/features/game-framework/dev-design-game-framework-actor-actions.md) |
| 配置や表示の素材、ゲームの定義を追加する | [アセット](../../../design/features/sample-game/dev-design-sample-game-assets.md) · [マスター](../../../design/rules/sample-game/dev-design-sample-game-master-data.md) |

## SampleGame 開発用のスキル

このリポジトリの `.agents/skills/` にあるスキルを作業に応じて選ぶ。依頼にスキル名を添えて明示的に指定することもできる。各スキルには調査の起点、実装時の判断、動作確認の観点をまとめた。

| 作業の例 | スキル | 主な確認対象 |
| --- | --- | --- |
| 新しいセッションを追加する、クラスの配置を決める | [$sample-game-architecture](../../../../../.agents/skills/sample-game-architecture/SKILL.md) | 層の分担、アセンブリ、公開範囲、DI、解放順 |
| 出撃画面に選択肢を追加し、戻ったときに復元する | [$sample-game-ui](../../../../../.agents/skills/sample-game-ui/SKILL.md) | Prefab、Bind、フォーカス、購読、画面遷移 |
| 壁を検出して壁キックできるようにする | [$sample-game-battle](../../../../../.agents/skills/sample-game-battle/SKILL.md) | 入力、観測、ドメインの成立判定、更新順 |
| 新しい Actor を表示する、溜め攻撃を被弾で中断する | [$sample-game-actor](../../../../../.agents/skills/sample-game-actor/SKILL.md) | 生成・削除、Port、Body、基礎状態、割り込み |
| 既存の Field から別の Stage を組む | [$sample-game-assets](../../../../../.agents/skills/sample-game-assets/SKILL.md) | 配置、素材キー、ロード、キャッシュと解放 |
| 爆発や着弾の見え方を作る、ゲーム内で描画を確認する | [$sample-game-vfx](../../../../../.agents/skills/sample-game-vfx/SKILL.md) | レイヤー、共用素材、描画順、再生経路 |
| 既存の Stage を使う Mission を追加する | [$sample-game-master](../../../../../.agents/skills/sample-game-master/SKILL.md) | スキーマ、参照 ID、TableData、Repository |

複数の領域にまたがる場合は、変更する部分だけ組み合わせる。例えば溜め攻撃では、押下・解放と溜め量の判定を Battle、再生の差し替えを Actor で扱う。既存の Stage を選ぶミッションを増やすだけなら、マスターから参照するキーを確認し、Stage の複製は不要。

## コードを置く場所

[Scripts/Runtime](../../../../../Assets/SampleGame/Scripts/Runtime) の `OutGame`、`Battle` などが機能の単位で、その下を責務で分ける。`SampleGame.Battle` 内では `PlayerUseCase` のように名前空間から明らかな接頭辞を省く。型を追加するときは [サフィックス別の配置](dev-architecture-sample-game-class-placement.md) で責務を照合し、[アセンブリの参照表](dev-architecture-sample-game-assembly-design.md) で生成側と利用側からのアクセスを確認する。

| 所属 | 担当 | 実装例 |
| --- | --- | --- |
| Core | 機能間で読む定義の契約 | `IBattleMissionMaster` で公開する項目 |
| Domain | ゲーム中の事実と、状態を変更できる条件 | `PlayerModel` が接地中のジャンプを成立させ、接地を解除する |
| DomainService | モデルを取得してルールを実行し、結果を返す | `BattleDomainService` がジャンプの成立と初速を返す |
| DomainService 内の ModelStore | セッションのモデルを内部で生成、保持、取得、解放する | 単体の Sortie と ID ごとの Mission を管理する |
| Application | UseCase が一連の操作と結果に応じた次の処理を組み立てる。外部へ依頼する契約を定義する | 出撃確認を待ち、確定した ID を次のセッションへ渡す |
| Infrastructure | Repository がデータを取得・解放し、Gateway がデバイス入力や外界の観測を伝える | 入力アセット、物理検索、加算シーンのロード |
| Presentation | Presenter が View と UseCase をつなぎ、ViewModel が表示用の状態を持つ | 画面の選択イベントを購読する、ジャンプ指示を速度の適用と再生に変換する |
| View | Core を含む他の `SampleGame.*` 層に依存せず、表示状態の Bind、描画・演出・UI 操作を扱う | OutGame の UIScreen が一覧の行を並べる。素材と共有する ActorView は SampleGameEngine に置く |
| Lifecycle | 依存の組み立て、登録、生成と解放の時期を管理する | SessionNode、ScreenNode、ActorCoordinator |

## 入力から出力まで

- **操作の入口**を発生元に合わせる。View の通知は Presenter、入力デバイスは InputSource を使う Gateway、接触の観測はセンサーを使う Gateway が受けて UseCase を呼ぶ。UseCase 自身はイベントを購読しない。同じ「戻る」をボタンとパッドから呼ぶ場合、両方から同じ UseCase の操作を呼べる。
- **ゲームの判断**は DomainService を通してモデルに依頼する。`Core`、`Domain`、`DomainService` は Unity 非依存。`ModelStore` は `internal` とし、Lifecycle に DI 登録のための内部アクセスを許可している。UseCase は Store を直接参照しない。[内部公開の設定](../../../../../Assets/SampleGame/Scripts/Runtime/Common/DomainService/AssemblyInfo.cs)
- **進行の単位**で UseCase を分ける。セッション開始・終了は `SessionUseCase`、プレイヤー操作は `PlayerUseCase`、視点操作は `CameraUseCase` が扱う。一つの操作が複数の Actor に及ぶ場合も、関係者の特定、ドメインへの依頼、結果を各表示へ渡す順序を一つの関数から追えるようにする。
- **出力先**を選ぶ。後から表示した View にも必要な値は ViewModelPort に設定する。生成済みの View への指示・問い合わせには ViewPort を使う。画面遷移は Navigator、データ取得は Repository に依頼する。Application が必要なインターフェースを定義し、外側の実装を Lifecycle で接続する。

### 呼び出し順と依存方向

例えば `PlayerUseCase` からジャンプを指示すると、実行時には Presenter を経て View に届く。コード上は UseCase が Application 内の `IPlayerActorViewPort` を呼び、Presentation の `PlayerActorPresenter` がその契約を実装する。これが依存性逆転の適用箇所になる。

```text
実行時の呼び出し    PlayerUseCase → PlayerActorPresenter → BattleCharacterActorView
型への依存          PlayerUseCase → IPlayerActorViewPort ← PlayerActorPresenter
```

操作を増やすときは、既存の Port に必要な契約を定義できるか確認する。UseCase が Presenter の具象型や Unity のコンポーネントを検索し始めたら、取得した参照で何をしたいのかを Port の操作として表す。

### 複数の Actor を扱う例

投げ技なら、試行の開始とヒット通知を別の関数で受ける。ヒット時の関数から両者の状態をドメインに判定させ、結果を受けて二人とカメラを操作する。ゲーム上の一つの技が、複数の Actor の複数の再生に対応する。[投げ技の設計例](../../../design/features/game-framework/dev-design-game-framework-actor-actions.md) を参照する。

## 登録と解放

1. [SampleGameBootstrap](../../../../../Assets/SampleGame/Scripts/Runtime/Common/Lifecycle/SampleGameBootstrap.cs) でノードの親子関係と遷移経路を確認する。Main が常駐 UI を持ち、Game の下で OutGame と Battle が切り替わる。
2. セッションで使う UseCase、DomainService、ModelStore、Repository、Gateway、Coordinator は `SessionNode.Configure` で登録する。シーンの ServiceInstaller は Inspector で指定した MonoBehaviour の登録に使う。Node の各段階からゲームの操作は UseCase に依頼する。
3. 有効期間に合わせて購読と Tick を登録し、無効化時に解除する。再表示する View は Bind のたびに前の購読を解除する。イベント名は `…Event` とし、通知元だけが発行できる `ObservableEvent` と読み取り専用の公開口を活用する。
4. ロードのキャンセル、再入場、シーン終了で、途中まで作ったものも解放できるか確認する。セッションに残す資産と、画面や Actor 単位で破棄するインスタンスは所有者が異なる。[寿命とスコープの判断基準](../../../design/rules/dev-design-guidelines.md)

## 変更をレビューするとき

- 同じ操作を UI、パッド、NPC から依頼したとき、同じゲームルールで判定できるか。
- View の再生成で、現在の表示状態が復元され、一度限りの演出が再発しないか。
- 同種の対象が複数ある場合、ID から正しいモデルと Actor を取得し、対象ごとに解放できるか。
- 既存 API で実現できない場合は、必要な操作と不足する契約を示す。例えばステージ上の座標を取得する責務は Stage の ViewPort にある。参照を持つ Coordinator に操作を追加すると、表示の具体的な責務まで Lifecycle に広がる。
