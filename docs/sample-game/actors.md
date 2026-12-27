# Actor の組み立てと表示

[SampleGame の実装ルール](README.md) · [Battle の操作と更新順](battle.md) · [ActorSystem の契約](../architecture/game-framework-architecture.md)

Actor はキャラクター、ステージ、カメラなど、表示対象を扱う単位。ゲームのルールはモデルに置き、Actor に対する操作は UseCase が Application の契約を通して依頼する。入力元やゲーム上の状態機械を Actor ごとに用意する前提は置かない。

## 生成・取得と操作を分ける

| 対象 | Coordinator が管理すること | 生成後に UseCase が行うこと |
| --- | --- | --- |
| [Stage](../../Assets/SampleGame/Scripts/Runtime/Battle/Lifecycle/StageActorCoordinator.cs) | 加算シーンのルートから一つの Actor を構築し、アクティブシーンを切り替え・復元する | `TryGetStageViewPort` で取得した Port に `TryGetLocatorPose` を依頼する |
| [Player](../../Assets/SampleGame/Scripts/Runtime/Battle/Lifecycle/PlayerActorCoordinator.cs) | ID、Prefab キー、データキー、配置 Pose を受けて構築し、View と Body の更新を登録する | ID から取得した ViewPort で移動やジャンプを指示し、ViewModelPort に空中状態や Body の有効状態を設定する |
| [Camera](../../Assets/SampleGame/Scripts/Runtime/Battle/Lifecycle/CameraActorCoordinator.cs) | ID ごとに生成し、後更新で Presenter と Body を進める | Camera の ViewPort に Player の追従先を渡し、回転を指示する |

各 Coordinator は専用の `ActorManager<TKey>` を持つ。複数体の検索には `TryGetActor(id, out var actor)` を使い、Actor から Presenter または ViewModel を Port 型で取得する。Coordinator に同じ ID の辞書や「現在の一体」のキャッシュを重ねない。Stage が単体で持つシーンのロード要求や復元先は、加算シーンの寿命に固有の情報。

例えばスポーン位置の取得は、`SessionUseCase` が Stage の Port を取得し、[StageActorPresenter](../../Assets/SampleGame/Scripts/Runtime/Battle/Presentation/StageActorPresenter.cs) を経由して [BattleStageActorView](../../Assets/SampleGameEngine/Scripts/Runtime/Actor/BattleStageActorView.cs) に問い合わせる。配置時点の値には `Pose`、カメラが継続して追う対象には `Transform` を使う。

## ViewPort と ViewModelPort の選択

一回のジャンプで両方の Port を使う箇所は [クラス実例](../architecture/references/player-jump.md) にまとめている。

| 操作 | 依頼先 | 理由 |
| --- | --- | --- |
| 空中姿勢、Body の有効状態を設定する | [IPlayerActorViewModelPort](../../Assets/SampleGame/Scripts/Runtime/Battle/Application/IPlayerActorViewModelPort.cs) | ViewModel が最新値を持ち、View が後から Bind しても反映できる |
| 生成したキャラを跳ばす、現在の鉛直速度を読む | [IPlayerActorViewPort](../../Assets/SampleGame/Scripts/Runtime/Battle/Application/IPlayerActorViewPort.cs) | 対象の View が必要で、再 Bind 時にジャンプを繰り返すと困る |
| 演出が終わるまで待ってから次の表示を始める | 対象の ViewPort に完了を待てる操作を定義する | 進行を決める UseCase が待つ範囲を選べる。現在の `Jump` は開始だけを依頼する |

[PlayerActorViewModel](../../Assets/SampleGame/Scripts/Runtime/Battle/Presentation/PlayerActorViewModel.cs) は書き込み用の Port と、View が読む `BattleCharacterActorView.IViewModel` を実装する。[PlayerActorPresenter](../../Assets/SampleGame/Scripts/Runtime/Battle/Presentation/PlayerActorPresenter.cs) が有効化時に両者を Bind し、無効化時に購読を解除する。View は通知された値を Animator などに反映する。再生中の状態を毎フレーム読み戻してゲームの状態を復元する必要はない。

## Actor と Body の寿命

1. Coordinator が Repository 経由で必要な [アセット](assets.md) を取得する。Prefab のインスタンスやシーンルートから ActorBody を構築する。Player と Camera はセッションのシーンに配置する。
2. Manager で Actor を生成する。Player では `SetBody` → `SetViewModel` → `SetPresenter` → `SetView` → `SetActive(true)` の順。`SetView` で Body が View に Attach されるため、Body の参照を使う初期化は `AttachInternal` に置く。
3. Actor の有効化で View が準備され、次に Presenter が Bind する。Player は Actor を有効に保ったまま、`IsBodyActive` を通じて Body の GameObject とコリジョンを切り替える。Body 無効中は標準の View と Body の Tick が止まり、Presenter の購読は継続する。入力の停止は Gateway の有効期間で制御する。
4. Actor を削除すると View は Detach される。購読を解除し、借りたコンポーネントの設定を戻す。Body も終了するなら削除前に参照を退避し、`DeleteActor` の後に所有元が `Dispose` する。現行の Player と Camera の `Delete` は Body の GameObject まで破棄する。Body を引き継ぐ経路では所有元が Body を保持し、旧 Actor から外れてから次の Actor に渡す。
5. Coordinator の破棄時は Scheduler 登録を解除し、残る Actor と所有する Body を解放して Manager を破棄する。シーンの先行破棄やロード中の終了も考慮する。

Body に伴う移動・重力などは ActorBodyComponent、View の着脱に伴う表示処理は ActorView や ActorViewComponent に置く。標準の 3D 構成を拡張するなら `ActorBody3DBuilder.BuildInternal` を使う。[Body の構成テスト](../../Packages/com.daitokuamy.gameframework/Scripts/Tests/Runtime/ActorBodyCompositionTests.cs) · [更新テスト](../../Packages/com.daitokuamy.gameframework/Scripts/Tests/Runtime/ActorBodyTickTests.cs)

## 基礎状態とアクション

[BattleCharacterActorView](../../Assets/SampleGameEngine/Scripts/Runtime/Actor/BattleCharacterActorView.cs) は `GameFramework.ActorSystem.ActorView` を直接継承し、表示の進行に [ActorActionPlayer](../../Packages/com.daitokuamy.gameframework/Scripts/Runtime/ActorSystem/Actor/ActorActionPlayer.cs) を使う。Player 固有の操作は SampleGame の Presenter が受け、キャラクターとして共通の再生を SampleGameEngine の View に委ねる。

1. View の有効化時に再生用のレイヤーと Player を作り、`SetBase<LocomotionState>()` で [LocomotionState](../../Assets/SampleGameEngine/Scripts/Runtime/Actor/BattleCharacterActorView.LocomotionState.cs) を選ぶ。一つの Base の中で AnimatorController が Idle、移動、Falling を切り替える。
2. ドメインでジャンプが成立すると、Presenter が初速を反映し、View に再生を依頼する。[JumpState](../../Assets/SampleGameEngine/Scripts/Runtime/Actor/BattleCharacterActorView.JumpState.cs) は [ClipState](../../Assets/SampleGameEngine/Scripts/Runtime/Actor/BattleCharacterActorView.ClipState.cs) を継承し、全身のクリップを再生する。
3. View の `TickInternal` が Player を進める。ジャンプの Clip が終わると、LocomotionState は最新の空中状態と移動結果を読む。まだ空中なら Falling、接地していれば地上の姿勢になる。View の無効化時にレイヤーと Player を破棄する。
4. [ShootState](../../Assets/SampleGameEngine/Scripts/Runtime/Actor/BattleCharacterActorView.ShootState.cs) と [ReloadState](../../Assets/SampleGameEngine/Scripts/Runtime/Actor/BattleCharacterActorView.ReloadState.cs) は同じ武器操作用の Player に登録し、上半身の加算レイヤーを使う。射撃はクリップの完了で終了し、装填はゲーム側の通知で終了する。
5. [被弾](../../Assets/SampleGameEngine/Scripts/Runtime/Actor/BattleCharacterActorView.HitReactionState.cs) は別の Player と加算レイヤーで扱う。戦闘終了時は各アクションを止め、全身の Base を [ResultState](../../Assets/SampleGameEngine/Scripts/Runtime/Actor/BattleCharacterActorView.ResultState.cs) に切り替える。[モーション設定](signal-break.md#プレイヤーのモーション)

Base と Action の判断基準、終了理由、溜め攻撃・コンボ・投げ技・パズルへの応用は [基礎状態とアクション](../architecture/actor-actions.md) を参照する。これらの応用例は SampleGame では未実装。[割り込みと完了待ちのテスト](../../Packages/com.daitokuamy.gameframework/Scripts/Tests/Runtime/ActorActionPlayerTests.cs)
