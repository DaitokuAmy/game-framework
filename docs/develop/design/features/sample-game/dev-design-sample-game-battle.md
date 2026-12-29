# Battle の初期化とゲーム進行

[SampleGame の実装ルール](../../../architecture/rules/sample-game/README.md) · [Actor の組み立て](dev-design-sample-game-actors.md) · [マスター](../../rules/sample-game/dev-design-sample-game-master-data.md)

## 出撃から解放まで

[AppNavigator](../../../../../Assets/SampleGame/Scripts/Runtime/Common/Lifecycle/AppNavigator.Battle.cs) が確定した出撃条件 `SortiePlan` を [BattleSessionNode](../../../../../Assets/SampleGame/Scripts/Runtime/Battle/Lifecycle/Node/BattleSessionNode.cs) に渡す。Node は `battle.unity` と DI スコープを用意し、各段階を [SessionUseCase](../../../../../Assets/SampleGame/Scripts/Runtime/Battle/Application/UseCase/SessionUseCase.cs) に接続する。バトル中の空間は Stage Actor として管理する。

| 段階 | SessionUseCase の仕事 |
| --- | --- |
| `LoadAsync` | 以前のモデルをクリアし、マスターをロードする。Mission の `BattleStageId` から Stage を、暫定の `player_001` から Player を解決する |
| 同じロード処理内 | Stage を生成し、Stage の ViewPort から `player_spawn` の Pose を得る。そこに Player を生成し、Camera を生成する。Player の追従先を Camera の ViewPort に渡し、DomainService で Mission・Stage・Player のモデルを初期化する |
| 防衛戦の準備 | `SessionUseCase.PrepareBattleProgressAsync` が標準装備 ID から武器を、任務の 3 種の敵機 ID から機種別の定義を取得する。`WeaponActorProcessor` が装備者 ID を指定して `WeaponActorCoordinator` に主武器の生成を依頼し、敵機は EnemyActorProcessor が機種ごとの Prefab を EnemyActorCoordinator に登録する。装備と敵編成は `BattleRoster` にまとめて DomainService に渡す |
| `Activate` | Stage のシーンをアクティブにし、ViewModelPort で Player の Body を有効化する。接触の初回観測を済ませてからユーザー入力を開始する |
| `Deactivate` | ユーザー入力、接触観測の順で止め、Player の Body を無効化し、以前のアクティブシーンを復元する |
| `Unload` | 追従先を参照する Camera から Player、Stage の順に削除し、モデルをクリアする |

セッションの前後に必要な処理をここに集める。操作ごとの進行は [PlayerUseCase](../../../../../Assets/SampleGame/Scripts/Runtime/Battle/Application/UseCase/PlayerUseCase.cs) や [CameraUseCase](../../../../../Assets/SampleGame/Scripts/Runtime/Battle/Application/UseCase/CameraUseCase.cs) に置く。複数のモデルは [ModelStore](../../../../../Assets/SampleGame/Scripts/Runtime/Battle/DomainService/ModelStore/ModelStore.cs) が作り、[BattleDomainService](../../../../../Assets/SampleGame/Scripts/Runtime/Battle/DomainService/BattleDomainService.cs) が操作を提供する。

## Battle シーンの直接再生

Unity Editor で `Assets/SampleGame/Scenes/battle.unity` を開いて Play を押す。Starter の `BattleBootstrapStarter` で、ミッション ID、兵科 ID、武器 ID、難易度を切り替えられる。既定は `mission_001`、兵科 `0001`、武器 `0001`、難易度インデックス `0`。レーザーを試す場合は兵科と武器を両方 `0002` にする。

Starter は entry シーンを起動し、Battle のマスターから未強化の装備を解決する。出撃条件を `SortiePlan` に揃えてから、通常出撃と同じステージ、Actor、HUD の初期化を実行する。直接再生で出撃したバトルの戦績は保存しない。

## 入力と継続移動

[入力アセット](../../../../../Assets/SampleGame/Gameplay/Input/dat_gameplay_input_action_battle.inputactions) の Action を [UnityUserInputSource](../../../../../Assets/SampleGame/Scripts/Runtime/Battle/Infrastructure/UnityUserInputSource.cs) が解決し、入力値と通知を公開する。[UserInputGateway](../../../../../Assets/SampleGame/Scripts/Runtime/Battle/Infrastructure/Gateway/UserInputGateway.cs) は有効期間中に購読と Tick を登録し、操作に応じて UseCase を呼ぶ。

- `Move` は変化した入力を PlayerModel に保持し、入力がゼロになった瞬間にも停止を伝える。移動キーを押し続けたまま視点を回す場合に備え、`TickMove` で毎回カメラの水平前方から移動方向を求める。
- `LookAt` は Tick で読み、`CameraUseCase.Look` を `TickMove` より先に呼ぶ。ポインターの移動量とスティックの継続入力で時間の扱いを変える。[CameraActorPresenter](../../../../../Assets/SampleGame/Scripts/Runtime/Battle/Presentation/Presenter/CameraActorPresenter.cs) が向きを保持し、後更新で追従対象の位置と合わせて View に反映する。
- `Jump` は押下通知を `PlayerUseCase.Jump` に渡す。`Back` は `PauseUseCase.Back` に渡し、戦闘中はポーズを開閉する。決着後は出撃準備へ戻る。

## ポーズと撤退

Esc / B でポーズを開く。[ポーズ画面の Prefab](../../../../../Assets/SampleGame/UI/Battle/Prefabs/Screen/pfb_ui_battle_pause_screen.prefab) は共通のメッセージダイアログを元にし、「戦闘再開」を初期選択にする。「撤退する…」を選ぶと、出撃準備へ戻ることと戦績に記録されないことを示す。確認を取り消すとポーズに戻り、撤退を確定すると出撃準備へ遷移する。

`PauseUseCase` はバトル入力の有効期間内でポーズを管理する。戦闘の時間と接触観測を止め、ダイアログはゲーム内時間と独立して開閉する。再開またはセッション退出で元の時間倍率に戻す。ポーズ中はカーソルを解放し、戦闘入力を止める。

## プレイヤーの拘束

拘束の検証はバトル中のデバッグメニュー `Battle/Player Restraint` で行う。接地中に「開始」を選ぶと `PlayerUseCase.TryStartRestraint` が成立を判定し、倒れ込みからじたばたループに進む。「解除」は別の起き上がり Action に切り替え、再生終了後に移動・待機の Base へ戻す。既存の敵 AI への接続時は、のしかかりの命中確定から拘束開始を呼ぶ。

PlayerModel は拘束中と起き上がり中を保持する。どちらも装甲へのダメージは反映し、被弾リアクションとプレイヤー操作を抑える。

## 接地の観測とジャンプの成立

「床を検出した」「ゲーム上は接地中」「落下姿勢を表示する」は、それぞれ別の処理が決める。例えばジャンプ直後は足元に床が残っていても上昇中のため、再ジャンプを許可しない。

1. [PlayerGroundContactQuery](../../../../../Assets/SampleGame/Scripts/Runtime/Battle/Infrastructure/PlayerGroundContactQuery.cs) が足元を検索し、自身と床として扱えない傾斜を除いて `ContactObservation<SurfaceHit>` を返す。
2. [PlayerContactSensorGateway](../../../../../Assets/SampleGame/Scripts/Runtime/Battle/Infrastructure/Gateway/PlayerContactSensorGateway.cs) が `Enable` 時と以降の後更新でセンサーを進め、検出の有無を `PlayerUseCase.ObserveGround` に渡す。
3. UseCase が Player の ViewPort から鉛直速度を読み、観測値と上昇中かどうかを DomainService に渡す。[PlayerModel](../../../../../Assets/SampleGame/Scripts/Runtime/Battle/Domain/PlayerModel.cs) が `IsGrounded` を確定する。UseCase はその結果から `SetAirborne` を呼ぶ。
4. ジャンプ要求時は `TryStartPlayerJump` を通してモデルが接地中か確認し、成立と同時に接地を解除する。UseCase は成立時に `IPlayerActorViewModelPort.SetAirborne(true)` と `IPlayerActorViewPort.Jump(speed)` を呼ぶ。前者は再 Bind できる表示状態、後者は一度の初速適用と再生を担う。
5. [CharacterMovementBodyComponent](../../../../../Assets/SampleGameEngine/Scripts/Runtime/Actor/BodyComponent/CharacterMovementBodyComponent.cs) は水平移動と重力を合成して `CharacterController.Move` を呼び、床や天井への衝突結果で鉛直速度を補正する。重力の有効設定とドメインの接地状態は独立している。

センサーを増やす場合、形状や追従対象は個別の Query に渡す。[ContactSensor](../../../../../Packages/com.daitokuamy.gameframework/Scripts/Runtime/CollisionSystem/NoEngine/ContactSensor.cs) の `Previous` が未観測の初回は、検出済みでも `DidStartDetecting` は成立しない。毎 Tick 伝えるか、開始・終了時だけ伝えるかは Gateway が決める。接地では、床の検出が同じでも上昇状態が変わるため、毎回観測結果を渡す。

## 防衛戦の進行

[防衛戦のゲームデザイン](../../../../planning/game-design/features/sample-game/planning-game-design-sample-game-battle.md) と [防衛戦の実装設計](dev-design-sample-game-signal-break.md) を参照。BattleSessionNode が戦闘中に呼ぶ `BattleFlowUseCase.Tick` は、各処理をどの順番で進めるかを決める。操作対象ごとに ViewPort を設け、対応する Presenter と View に表示を任せる。銃口の発光は `BattleWeaponActorView` が射撃シーケンスから再生する。敵機の着弾予告は `EnemyActorPresenter` が [予告 Vfx Prefab](../../../../../Assets/SampleGameAssets/Vfx/Battle/Prefabs/pfb_vfx_battle_impact_warning.prefab) を再生し、予告終了や退場時にハンドルを解放する。中継機の信号と残骸は Relay Prefab の `BattleRelayDisplayGimmick` が ActorBody の後更新で描画する。

| 操作 | 責務を持つクラス |
| --- | --- |
| 入力と射撃 | `UserInputGateway` が射撃、パルス、装填を `WeaponUseCase` に渡す。`BattleProgressDomainService` を介して `WeaponModel` に入力を記録する。Logic で一度だけ消費し、発射可否、弾数、装填を更新する。発射が成立したら `WeaponActorProcessor` がプレイヤーの加算モーションと武器の表示を指示する |
| 飛翔と命中 | `WeaponActorProcessor` が `WeaponSensorGateway` に射線を問い合わせ、`IProjectileViewPort.Play` の戻り値を Gateway に登録する。`ProjectilePresenter` が `ProjectileManager` を所有し、`IProjectileHandle` が弾の位置と停止操作を公開する |
| 敵機 | `ModelStore` が `AutoIdModelStorage<EnemyModel>` で個体を生成・取得・削除する。`EnemyActorProcessor` は同じ個体 ID を使って Actor を作り、ViewPort から取得したルートを Gateway に登録する。`EnemyActorPresenter` が姿勢、被弾表示、着弾予告を更新する。被弾表示は敵機 Prefab の `MaterialSwapStateGimmick` が装甲を差し替える。退場時は受け判定を解除してから Body を返却する |
| 中継機と演出 | `RelayActorCoordinator` が中継機の配置と解放、`RelayActorPresenter` が耐久表示と破壊演出を担当する。`BattleEffectPresenter` が爆発と戦闘音の再生を担当する |
| 決着 | `ResultUseCase` が移動停止、戦績の保存、決着時のカメラと戦果表示を進める。`HudScreenPresenter` は画面の有効期間に ViewModel をバインドする |

[SessionUseCase](../../../../../Assets/SampleGame/Scripts/Runtime/Battle/Application/UseCase/SessionUseCase.cs) と [BattleFlowUseCase](../../../../../Assets/SampleGame/Scripts/Runtime/Battle/Application/UseCase/BattleFlowUseCase.cs) は、それぞれのコンストラクタで [WeaponActorProcessor](../../../../../Assets/SampleGame/Scripts/Runtime/Battle/Application/Processor/WeaponActorProcessor.cs) と [EnemyActorProcessor](../../../../../Assets/SampleGame/Scripts/Runtime/Battle/Application/Processor/EnemyActorProcessor.cs) を生成する。武器の判定解除や敵の返却は決着時にも途中撤退時にも必要なため、同じ Processor の手順を使う。

UseCase は処理の順序と依存先を示す。更新をまたぐゲームの状態は DomainService 経由で Model に保持する。例えば移動入力は PlayerModel が解除まで保持し、回避中に届いた武器入力は WeaponModel がその更新で破棄する。接触通知の待ち行列と決着後の経過時間は BattleProgressModel に置く。注入フィールドには `_weaponSensorGateway` や `_battleProgressDomainService` のように役割を含める。

弾の移動区間と Prefab の `SphereReceiveCollider` の接触を `HitDetectionEngine` が検出する。Gateway は接触した個体 ID を `WeaponHitUseCase` に渡す。次の Logic で `BattleProgressDomainService` が ID から個体を引き、`EnemyModel` が HP を更新する。すでに退場した個体への通知は破棄する。`BattleProgressModel` はウェーブ、中継機の耐久、得点と勝敗を管理する。`IBattleState` から参照する敵一覧はストアと共有するため、過去のスナップショットとして保持しない。

## 更新順を変更するとき

[UpdateOrder と LateUpdateOrder](../../../../../Assets/SampleGameEngine/Scripts/Runtime/UpdateOrder.cs) と各登録元を合わせて読む。以下は現在の Battle で使う順序。

| 更新枠 | 呼ばれる処理 |
| --- | --- |
| 通常の Input → Logic → View → Body | 操作入力を反映 → 防衛戦の進行 → Player の `TickView` → `TickBody` |
| 後更新の Collision | 飛翔体を更新 |
| 後更新の Body | Player の `LateTickView` → `LateTickBody`。同じ枠内では登録順 |
| 後更新の EventReceiver | 移動後の足元を観測し、弾の移動区間と敵機の接触を検出 |
| 後更新の Camera | Camera の `LateTickPresenter` → `LateTickBody` |

View の通常更新時点で読める移動結果は直前の Body 更新のもの。新たな処理が移動前と移動後のどちらの情報を必要とするかを確認する。退出時は、更新対象が消えた後に入力やセンサーが残らないことを確認する。
