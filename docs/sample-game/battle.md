# Battle の初期化とゲーム進行

[SampleGame の実装ルール](README.md) · [Actor の組み立て](actors.md) · [マスター](master/README.md)

## 出撃から解放まで

[AppNavigator](../../Assets/SampleGame/Scripts/Runtime/Main/Lifecycle/AppNavigator.Battle.cs) が確定した出撃条件 `SortiePlan` を [BattleSessionNode](../../Assets/SampleGame/Scripts/Runtime/Battle/Lifecycle/Node/BattleSessionNode.cs) に渡す。Node は `battle.unity` と DI スコープを用意し、各段階を [SessionUseCase](../../Assets/SampleGame/Scripts/Runtime/Battle/Application/SessionUseCase.cs) に接続する。バトル中の空間は Stage Actor として管理する。

| 段階 | SessionUseCase の仕事 |
| --- | --- |
| `LoadAsync` | 以前のモデルをクリアし、マスターをロードする。Mission の `BattleStageId` から Stage を、暫定の `player_001` から Player を解決する |
| 同じロード処理内 | Stage を生成し、Stage の ViewPort から `player_spawn` の Pose を得る。そこに Player を生成し、Camera を生成する。Player の追従先を Camera の ViewPort に渡し、DomainService で Mission・Stage・Player のモデルを初期化する |
| `Activate` | Stage のシーンをアクティブにし、ViewModelPort で Player の Body を有効化する。接触の初回観測を済ませてからユーザー入力を開始する |
| `Deactivate` | ユーザー入力、接触観測の順で止め、Player の Body を無効化し、以前のアクティブシーンを復元する |
| `Unload` | 追従先を参照する Camera から Player、Stage の順に削除し、モデルをクリアする |

セッションの前後に必要な処理をここに集める。操作ごとの進行は [PlayerUseCase](../../Assets/SampleGame/Scripts/Runtime/Battle/Application/PlayerUseCase.cs) や [CameraUseCase](../../Assets/SampleGame/Scripts/Runtime/Battle/Application/CameraUseCase.cs) に置く。複数のモデルは [ModelStore](../../Assets/SampleGame/Scripts/Runtime/Battle/DomainService/ModelStore/ModelStore.cs) が作り、[BattleDomainService](../../Assets/SampleGame/Scripts/Runtime/Battle/DomainService/BattleDomainService.cs) が操作を提供する。

## 入力と継続移動

[入力アセット](../../Assets/SampleGame/Gameplay/Input/dat_gameplay_input_action_battle.inputactions) の Action を [UnityUserInputSource](../../Assets/SampleGame/Scripts/Runtime/Battle/Infrastructure/UnityUserInputSource.cs) が解決し、入力値と通知を公開する。[UserInputGateway](../../Assets/SampleGame/Scripts/Runtime/Battle/Infrastructure/UserInputGateway.cs) は有効期間中に購読と Tick を登録し、操作に応じて UseCase を呼ぶ。

- `Move` は変化した入力を PlayerUseCase に保持し、入力がゼロになった瞬間にも停止を伝える。移動キーを押し続けたまま視点を回す場合に備え、`TickMove` で毎回カメラの水平前方から移動方向を求める。
- `LookAt` は Tick で読み、`CameraUseCase.Look` を `TickMove` より先に呼ぶ。ポインターの移動量とスティックの継続入力で時間の扱いを変える。[CameraActorPresenter](../../Assets/SampleGame/Scripts/Runtime/Battle/Presentation/CameraActorPresenter.cs) が向きを保持し、後更新で追従対象の位置と合わせて View に反映する。
- `Jump` は押下通知を `PlayerUseCase.Jump` に渡す。`Back` はセッションを退出する操作なので `SessionUseCase.Back` に渡す。

## 接地の観測とジャンプの成立

「床を検出した」「ゲーム上は接地中」「落下姿勢を表示する」は、それぞれ別の処理が決める。例えばジャンプ直後は足元に床が残っていても上昇中のため、再ジャンプを許可しない。

1. [PlayerGroundContactQuery](../../Assets/SampleGame/Scripts/Runtime/Battle/Infrastructure/PlayerGroundContactQuery.cs) が足元を検索し、自身と床として扱えない傾斜を除いて `ContactObservation<SurfaceHit>` を返す。
2. [PlayerContactSensorGateway](../../Assets/SampleGame/Scripts/Runtime/Battle/Infrastructure/PlayerContactSensorGateway.cs) が `Enable` 時と以降の後更新でセンサーを進め、検出の有無を `PlayerUseCase.ObserveGround` に渡す。
3. UseCase が Player の ViewPort から鉛直速度を読み、観測値と上昇中かどうかを DomainService に渡す。[PlayerModel](../../Assets/SampleGame/Scripts/Runtime/Battle/Domain/PlayerModel.cs) が `IsGrounded` を確定する。UseCase はその結果から `SetAirborne` を呼ぶ。
4. ジャンプ要求時は `TryStartPlayerJump` を通してモデルが接地中か確認し、成立と同時に接地を解除する。UseCase は成立時に `IPlayerActorViewModelPort.SetAirborne(true)` と `IPlayerActorViewPort.Jump(speed)` を呼ぶ。前者は再 Bind できる表示状態、後者は一度の初速適用と再生を担う。
5. [CharacterMovementBodyComponent](../../Assets/SampleGameEngine/Scripts/Runtime/Actor/Component/CharacterMovementBodyComponent.cs) は水平移動と重力を合成して `CharacterController.Move` を呼び、床や天井への衝突結果で鉛直速度を補正する。重力の有効設定とドメインの接地状態は独立している。

センサーを増やす場合、形状や追従対象は個別の Query に渡す。[ContactSensor](../../Packages/com.daitokuamy.gameframework/Scripts/Runtime/CollisionSystem/NoEngine/ContactSensor.cs) の `Previous` が未観測の初回は、検出済みでも `DidStartDetecting` は成立しない。毎 Tick 伝えるか、開始・終了時だけ伝えるかは Gateway が決める。接地では、床の検出が同じでも上昇状態が変わるため、毎回観測結果を渡す。

## 防衛戦の進行

[防衛戦の仕様と検証](signal-break.md) を参照。`BattleSessionNode` は Activate のスコープで `DefenseUseCase.Tick` を Logic に登録する。`UserInputGateway` が Input で射撃とパルスを渡し、Logic がそれを消費する。入力の有無にかかわらず戦闘は進む。`WeaponSensorGateway` が射手を除外して測った射程と、カメラの照準を `DefenseInput` に渡す。

`ModelStore` が生成する `DefenseModel` が武器、敵、中継機、勝敗を扱う。`IDefenseState` は次の更新まで有効で、Presenter はその場で表示に変換する。射撃の成立時に `PlayerUseCase` から既存の加算モーションを再生する。決着後は操作を止め、`IDefenseRecordRepository` で一回だけ記録する。

## 更新順を変更するとき

[UpdateOrder と LateUpdateOrder](../../Assets/SampleGameEngine/Scripts/Runtime/UpdateOrder.cs) と各登録元を合わせて読む。以下は現在の Battle で使う順序。

| 更新枠 | 呼ばれる処理 |
| --- | --- |
| 通常の Input → View → Body | 視点と移動入力を反映 → Player の `TickView` → `TickBody` |
| 後更新の Body | Player の `LateTickView` → `LateTickBody`。同じ枠内では登録順 |
| 後更新の EventReceiver | 移動後の足元を観測 |
| 後更新の Camera | Camera の `LateTickPresenter` → `LateTickBody` |

View の通常更新時点で読める移動結果は直前の Body 更新のもの。新たな処理が移動前と移動後のどちらの情報を必要とするかを確認する。退出時は、更新対象が消えた後に入力やセンサーが残らないことを確認する。
