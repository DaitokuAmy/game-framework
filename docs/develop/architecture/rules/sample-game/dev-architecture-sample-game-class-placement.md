# サフィックスから引くクラスの配置と公開範囲

[実装ルール](README.md) · [アセンブリ設計と参照表](dev-architecture-sample-game-assembly-design.md)

**型の責務から置き場所を決め、型名を直接使うアセンブリから公開範囲を決める。** 表には SampleGame の Runtime にある実例と現在の宣言を載せた。新規の型は、同じサフィックスでも利用者が違えば公開範囲を選び直す。

## Lifecycle・Presentation・View のどこに書くか

| 判断すること | [ミッション選択画面](../../../design/features/sample-game/examples/dev-design-sample-game-mission-selection.md) | [プレイヤーのジャンプ](../../../design/features/sample-game/examples/dev-design-sample-game-player-jump.md) |
| --- | --- | --- |
| **Lifecycle** が何を組み合わせ、いつ解放するか | `SortieMissionSelectScreenNode` が画面型と Presenter 型を指定し、基底の ScreenNode が開閉と解放を管理する | `PlayerActorCoordinator` が Actor に Body、View、ViewModel、Presenter を組み付け、ID ごとに管理する |
| **Presentation** がどの通知や操作をどこへつなぐか | `SortieMissionSelectScreenPresenter` が選択・確定の通知を購読し、`SortieUseCase` に渡す | `PlayerActorPresenter` が ViewModel を View に Bind し、ジャンプ指示を `SetVerticalVelocity` と `PlayJumpAsync` に分けて呼ぶ |
| **View** が何を表示し、何を通知するか | `SortieMissionSelectUIScreen` が行を生成し、選択した行の番号を通知する | `BattleCharacterActorView` が空中状態を表示に反映し、Body の移動コンポーネントに初速を渡して Clip を再生する |

`SortieUseCase` は画面遷移中の確定操作を抑止し、選択したミッションの記録を DomainService に依頼する。ジャンプの成立条件は `PlayerModel` が判定し、`PlayerUseCase` は DomainService から結果を受けて表示側に伝える。

## internal にできるか

| 型を直接使う範囲 | 新規の型で選ぶ公開範囲 | 例 |
| --- | --- | --- |
| 一つのクラスの中で完結する | ネスト型の `private` | `BattleCharacterActorView.JumpState`。ファイルは State ごとに partial で分けられる |
| 同一アセンブリ内で完結する | トップレベルの `internal` | `PlayerGroundContactQuery` を Infrastructure の Gateway で使う |
| 契約は複数層で使う。具象型の生成と登録は実装層で完結する | 契約は `public`、具象型は `internal` にできる | Application の `IDialogNavigator` と Lifecycle の `DialogNavigator` |
| フレンド指定のない別アセンブリが具象型を直接参照する | 具象型も `public` | Presentation の Presenter が View アセンブリの具象 View 型を参照する |
| Lifecycle が DomainService、Application、Infrastructure、Presentation の具象型を生成・登録する | [Lifecycle への内部公開](dev-architecture-sample-game-assembly-design.md#lifecycle-への内部公開) により、具象型やコンストラクタを `internal` にできる | `internal` の `ModelStore` と、`public` の DomainService の `internal` コンストラクタ |

型とメンバーは別々に判断する。例えば `public` の `UIScreenManager` でも、Lifecycle からだけ呼ぶ `Tick` と `LateTick` は `internal`。既存の `public` 型を狭める場合は、他の Runtime、Editor、テスト、派生型、公開 API の引数や戻り値での利用も調べる。

## サフィックス別の配置

### ゲームの定義・状態・操作

| 名前の目印 | 配置先 | 現行の例と公開範囲 | 責務 |
| --- | --- | --- | --- |
| `I…Master` | Core | public `IBattleStageMaster` | 複数層が読むゲーム定義の項目を公開する |
| `…TableData`、`Record` | Infrastructure | public `BattleStageTableData` とネスト型 `Record` | テーブルの保存形式を扱う。Record が Master の契約を実装する |
| `…Model` | Domain | public `PlayerModel`、`SortieModel` | ゲーム上の状態と、操作が成立する条件を持つ |
| `ModelStore` | DomainService | internal `ModelStore`。Battle と OutGame に各一つの型 | モデルを内部で生成し、保持・取得・解放する |
| `…DomainService` | DomainService | public `BattleDomainService`、`SortieDomainService` | Store から対象を取得し、モデルを操作して結果を返す |
| `…Processor` | Application または DomainService | internal。複数の UseCase または複数の DomainService が利用する手順を、その利用元と同じ層に置く |
| `…UseCase` | Application | public `PlayerUseCase`、`SortieUseCase` | 一連の操作を実行し、判定結果を各 Port や遷移先へ伝える。イベントの購読は入力元に応じて Presenter や Gateway に置く |
| `SessionUseCase` | Application | public `SessionUseCase` | 入場準備、有効化、終了処理など、セッション全体の進行を扱う。個別操作は該当する UseCase に置く |

### 入力・ロード・外界の観測

| 名前の目印 | 配置先 | 現行の例と公開範囲 | 責務 |
| --- | --- | --- | --- |
| `I…Repository`、`I…Gateway` | Application | public `IMasterRepository`、`IUserInputGateway` | UseCase が要求する取得操作や、入力・観測の開始と終了を定義する |
| `…Repository` | Infrastructure | public `ActorAssetRepository`、`MasterRepository` | キーからアセットやマスターを取得する。ロードした資産の解放手順を扱う |
| `…InputSource` | Infrastructure | public `UnityUserInputSource` | シーンに配置し、入力アセットから操作を取得する |
| `…Gateway` | Infrastructure | public `UserInputGateway`、`PlayerContactSensorGateway` | 入力の購読やセンサーの更新を管理し、必要な情報を UseCase に渡す |
| `…Query` | Infrastructure | internal `PlayerGroundContactQuery` | Gateway が使う個別の検出方法を実装する |
| `…Request`、`…Loader` | Infrastructure または SampleGameEngine | public `TableDataRequest<TAsset>`、`UIScreenPrefabLoader`、`BattleCharacterActorDataRequest` | 読み込み方法やアセットの指定を表す。素材と共有する ActorData の Request は Engine 側にある |

### View・Presentation・Application の境界

| 名前の目印 | 配置先 | 現行の例と公開範囲 | 責務 |
| --- | --- | --- | --- |
| `…UIScreen` | View または SampleGameEngine | public `SortieMissionSelectUIScreen`、`BackdropUIScreen` | 表示を組み立て、UI の操作を通知する。素材と共有する画面は Engine 側にもある |
| `…ActorView`、`…ActorData`、`…BodyComponent` | SampleGameEngine | public `BattleCharacterActorView`、`BattleCharacterActorData`、`CharacterMovementBodyComponent` | Actor の表示・再生、表示用アセット、Body の移動処理を分担する |
| `…ScreenPresenter`、`…DialogPresenter`、`…ActorPresenter` | Presentation | public `SortieMissionSelectScreenPresenter`、`MessageDialogPresenter`、`PlayerActorPresenter` | View の Bind・購読を管理し、操作通知を UseCase へ渡す。表示の指示を View の操作に変換する |
| `I…ViewPort` | Application | public `IPlayerActorViewPort`、`IStageActorViewPort` | 特定の View に対する操作を定義する。各 Presenter が対応する ViewPort を直接実装する |
| `I…ViewModelPort` | Application | public `ISortieViewModelPort`、`IPlayerActorViewModelPort` | UseCase が表示用の状態を更新するための操作を定義する |
| `I…ViewModel` | View または SampleGameEngine | public `ISortieMissionSelectViewModel` | Bind する View が読み取る値と変更通知を定義する。契約は利用する View のアセンブリに置く。View のネスト型など、対象が明らかな場合は `IViewModel` でよい |
| `…ViewModel` | Presentation または SampleGameEngine | public `SortieViewModel`、`PlayerActorViewModel`、`BattleStageActorViewModel` | 更新用と読み取り用の契約をつなぐ型は Presentation。Stage のように Engine 内の表示用に閉じる型は Engine に置ける |

### Lifecycle と、その依存先

| 名前の目印 | 配置先 | 現行の例と公開範囲 | 責務 |
| --- | --- | --- | --- |
| `…Bootstrap`、`…SessionNode`、`…ScreenNode` | Lifecycle | public `SampleGameBootstrap`、`BattleSessionNode`、`SortieMissionSelectScreenNode` | 遷移経路、DI 登録、生成と解放の時期を管理する。ゲーム操作は UseCase に依頼する |
| `…ServiceInstaller` | 登録するシーン参照の所属先 | public `BattleServiceInstaller` は Infrastructure、`MainServiceInstaller` は Lifecycle | Inspector で受け取る MonoBehaviour を登録する。Gateway などの組み立ては SessionNode に置く |
| `I…ActorCoordinator` | Application | public `IPlayerActorCoordinator` | Actor の生成・削除と、生成済みの Actor の Port を取得する契約 |
| `…ActorCoordinator` | Lifecycle | public `StageActorCoordinator`、`PlayerActorCoordinator` | 専用の ActorManager を持ち、Actor を組み立てて解放する。表示操作は取得した Port に依頼する |
| `I…Navigator`、`…Navigator` | 契約は Application、実装は Lifecycle | public `IAppNavigator` と `AppNavigator`、public `IDialogNavigator` と internal `DialogNavigator` | UseCase からの遷移要求を Node やダイアログの操作につなぐ |
| `I…Service`、`…Service` | 表示側が使う契約は Presentation、寿命を管理する実装は Lifecycle | public `ILoadingScreenService` と internal `LoadingScreenService` | ローディング画面など、常駐 UI の操作を提供する。ゲームのルールを扱う `…DomainService` は上表を参照 |

既存の Node や Coordinator は `public` だが、Application が利用するのは Navigator や Coordinator の契約。新規の具象型を Lifecycle で生成・登録し、他層が契約だけを使うなら `internal` にできる。`public` の基底型や公開メソッドにその型が現れる場合は、公開範囲の整合も確認する。

## 同じ層の手続き型間の依存

- UseCase、DomainService、Presenter、Repository、Gateway は、同じ層の別の手続き型のメソッドやプロパティを使わない。Infrastructure の Repository から Gateway を使う場合も対象とし、契約経由では実装側の層で判断する。
- 処理を組み立てるときは、[アセンブリ設計](dev-architecture-sample-game-assembly-design.md) の依存方向に従い、必要な責務を持つ型や契約を使う。例えば UseCase は、担当する処理に必要な DomainService や Port を直接使う。同じ層で共有する手順は Processor に置ける。

## UseCase を境にした処理の流れ

矢印は呼び出しや通知が進む向きを示す。アセンブリの参照方向は、各型が直接使う契約で決まる。表の層名は [アセンブリ設計](dev-architecture-sample-game-assembly-design.md) の参照表に対応する。

### UseCase への入力

| 入力元 | 経路 |
| --- | --- |
| 画面の操作 | View の通知 → Presenter（Presentation）→ UseCase（Application） |
| 通信や入力デバイスの通知 | 外部からの通知 → Gateway（Infrastructure）→ UseCase（Application） |
| 開発用の操作 | デバッグメニューや EditorWindow → UseCase（Application） |

### UseCase からの出力

ゲーム上の判断や状態更新が必要な場合は、UseCase（Application）が DomainService を呼び、Model（Domain）で処理した結果を受け取る。UseCase は処理の目的に応じて必要な経路を組み合わせる。

| 目的 | 経路 |
| --- | --- |
| 外部データの取得・保存 | UseCase → `I…Repository`（Application）→ Repository（Infrastructure）→ 外部のデータソース |
| 外部システムやデバイスの操作 | UseCase → `I…Gateway`（Application）→ Gateway（Infrastructure）→ 外部システムやデバイス |
| View に再生などの操作を指示する | UseCase → `I…ViewPort`（Application）→ Presenter（Presentation）→ View |
| 表示する状態を更新する | UseCase → `I…ViewModelPort`（Application）→ ViewModel（Presentation）→ `I…ViewModel`（View または SampleGameEngine）を通じた変更通知 → View が自分の表示に反映 |

ViewModel は更新用と読み取り用の両契約を実装する。読み取り用の契約は、その契約を使う View のアセンブリに置く。例えば [ミッション選択](../../../design/features/sample-game/examples/dev-design-sample-game-mission-selection.md) では、Presentation が Application と View を参照し、View は自分のアセンブリにある読み取り用契約を購読する。

実装・レビューでは [クラス間連携](../../checklists/sample-game/dev-architecture-sample-game-class-interactions.md) の確認項目を使う。

## UseCase と DomainService の共通処理

- 複数の UseCase または複数の DomainService が共有する手順は、同じ層の `internal sealed class …Processor` に切り出す。各利用元で `new` し、フィールドに保持する。Processor の DI 登録や、Processor を介した同じ役割のクラスの呼び出しは禁止する。[バトルの例](../../../design/features/sample-game/dev-design-sample-game-battle.md) では決着と途中撤退で敵機の受け判定を外し、Actor を返却する手順を共有する。
- フレームをまたぐゲームの状態は Model が持つ。UseCase と Processor には処理の実行に必要な依存先を保持する。フィールド名は `IWeaponSensorGateway` に対する `_weaponSensorGateway` のように、用途と役割が分かる名前にする。

## 配置を判断する実例

**ミッション選択画面に表示項目を足す場合**

[SortieViewModel](../../../../../Assets/SampleGame/Scripts/Runtime/OutGame/Presentation/ViewModel/SortieViewModel.cs) は [更新用の Port](../../../../../Assets/SampleGame/Scripts/Runtime/OutGame/Application/Interface/ISortieViewModelPort.cs) と [画面が読む契約](../../../../../Assets/SampleGame/Scripts/Runtime/OutGame/View/Interface/ISortieMissionSelectViewModel.cs) を実装する。[OutGameSessionNode](../../../../../Assets/SampleGame/Scripts/Runtime/OutGame/Lifecycle/Node/OutGameSessionNode.cs) が一つのインスタンスを両方の契約で登録する。画面が読む値を追加するときは読み取り側の契約を確認し、UseCase からの更新が必要なら Port にも操作を追加する。

**プレイヤーの表示に操作を足す場合**

[PlayerActorCoordinator](../../../../../Assets/SampleGame/Scripts/Runtime/Battle/Lifecycle/ActorCoordinator/PlayerActorCoordinator.cs) は ID から ViewPort を返す。[PlayerActorPresenter](../../../../../Assets/SampleGame/Scripts/Runtime/Battle/Presentation/Presenter/PlayerActorPresenter.cs) が [IPlayerActorViewPort](../../../../../Assets/SampleGame/Scripts/Runtime/Battle/Application/ViewPort/IPlayerActorViewPort.cs) の操作を [BattleCharacterActorView](../../../../../Assets/SampleGameEngine/Scripts/Runtime/Actor/View/BattleCharacterActorView.cs) に反映する。ジャンプのような再生指示はこの経路を使う。再 Bind 時にも必要な空中状態は [PlayerActorViewModel](../../../../../Assets/SampleGame/Scripts/Runtime/Battle/Presentation/ViewModel/PlayerActorViewModel.cs) に渡す。
