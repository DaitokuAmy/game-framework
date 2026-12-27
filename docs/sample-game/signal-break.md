# SIGNAL BREAK　中継線防衛

## 仕様

出撃準備で兵科を選び、任務と難易度を確定する。プレイヤーは中継機のそばに降下し、通信が復旧するまで三波の飛行機械を迎撃する。最終波の指揮機を含む全機撃破で勝利する。装甲または中継機の耐久がゼロになると敗北する。結果画面から出撃準備へ戻り、別の装備や難易度で再挑戦できる。

- 任務ごとに敵数と編成を変える。橙の突撃機は中継機へ接近して自爆する。紫の狙撃機はプレイヤーの足元に着弾を予告する。赤の指揮機は大型で耐久が高い。レーダーと予告円で画面外からの攻撃を読めるようにする。
- 兵科で連射間隔、威力、弾数、装甲が変わる。難易度は敵の耐久、進行速度、被害量に反映する。射撃は押し続けて連射、R / ゲームパッドの X で手動装填、弾切れで自動装填。装填に 1.7 秒かかる。装填中の再入力で時間は延長されず、パルスは使用できる。パルスは周囲の群れをまとめて攻撃でき、再使用には時間がかかる。
- WASD / 左スティックで移動、マウス / 右スティックで照準、左クリック / RT で射撃、右クリック / LT でパルス、Space / A で跳躍。Back で出撃準備へ戻る。
- 撃破数と防衛結果に応じて得点を算出する。出撃メニューで戦績と操作方法を確認できる。

## クラス設計

| 層 | 担当 |
| --- | --- |
| Core | 出撃時の値をまとめる SortiePlan と任務の定義。防衛戦の観測結果を公開する |
| Domain | DefenseModel が敵の出現、進行、攻撃の予告、射撃判定、装填、勝敗を管理する。時間と位置を引数で受け取る |
| DomainService | ModelStore がセッション単位で生成し、DefenseDomainService が操作と結果を公開する |
| Application | SortieUseCase が選択を確定する。SessionUseCase が開始と終了を接続し、DefenseUseCase が戦闘を進める |
| Infrastructure | 入力を Gateway で購読し、戦績は Repository から保存する |
| Presentation / View | Presenter が表示に必要な値を渡す。プレイヤーとカメラは既存 Actor を使用する。敵機は共通の機体を再利用し、弾道と中継機をまとめて描画する。HUD は [uGUI の Screen](ui-assets.md#防衛戦の-hud) として表示する |
| Lifecycle | BattleSessionNode が DI と更新の寿命を接続する |

## クラスレビュー

- Finding 1 [P1] 出撃条件の欠落。`Assets/SampleGame/Scripts/Runtime/OutGame/Presentation/Presenter/SortieDifficultySelectScreenPresenter.cs:24` で選択位置を捨てていた。兵科と難易度を含む出撃情報を遷移時に確定する。
- Finding 2 [P1] 射撃の二重発火。`Assets/SampleGame/Scripts/Runtime/Battle/Infrastructure/UserInputGateway.cs:43` の単発通知と連射の併用は一押しで二重に開始し得る。発射の確定をモデルに集め、確定した弾だけモーションと弾道に反映する。
- Finding 3 [P2] 接地観測と行動の寿命。`Assets/SampleGame/Scripts/Runtime/Battle/Application/SessionUseCase.cs:87` からの終了時と戦闘決着時に、移動や射撃入力、照準の捕捉、更新の解除を確認する。

## 検証条件

- 装備と難易度を変えて出撃し、表示と実際の弾数が一致する。
- 長押し、短押し、空弾倉、パルス再使用待ち、被弾、予告からの退避を確認する。
- 無操作の敗北と全波撃破の勝利がそれぞれ一度だけ確定する。決着前の撤退は戦績に含めない。
- 出撃準備へ戻って再入場し、前回の敵、UI、入力購読が残らない。

## 実装と操作

[entry.unity](../../Assets/SampleGame/Scenes/entry.unity) を Play Mode で開き、スタート → 出撃 → 初動迎撃 → NORMAL → 出撃で始める。既定は遊撃兵。兵科武器選択で別の兵科を決定すると装備欄が切り替わり、次回もその兵科で始められる。

| 兵科 | 主兵装 | 装甲 | 装弾数 | 威力 | 特徴 |
| --- | --- | --- | --- | --- | --- |
| 遊撃兵 | SABLE AR | 130 | 32 | 29 | 全距離向きの連射 |
| 高速射手 | ARC SMG | 85 | 60 | 14 | 短い連射間隔 |
| 爆撃兵 | NOVA GL | 110 | 8 | 74 | 命中地点の半径 4.5 m にも攻撃 |
| 重装兵 | RAIL GUN | 180 | 6 | 175 | 指揮機に有効な高威力の単発弾 |

レーダーは上がカメラの前方。白が自機、水色が中継機。射撃は画面中央に近い機体を補足し、射線上にある遮蔽物までを有効射程とする。パルスは自機から半径 16 m に威力 130 の攻撃を与え、再使用まで 9 秒かかる。狙撃機の予告は 1.6 秒。赤い円の外まで移動すると回避できる。

突撃機の自爆は中継機に被害を与え、撃破得点にならない。各波の全機がいなくなると装填し、装甲 25、中継機耐久 12 を上限まで回復する。最終波の終了時点で両方が残れば成功。撃破得点は突撃機 100、狙撃機 200、指揮機 1500。成功時は残り装甲と耐久の合計の 5 倍を加算し、全体に難易度順で 1～5 倍の補正をかける。決着後は Esc / B で帰還する。

## ステージの編集

| 任務 | Stage | Field | 地形と射線 |
| --- | --- | --- | --- |
| 初動迎撃 | 0001 | [004](../../Assets/SampleGameAssets/Environment/Field/004/Prefabs) | 滑走路中央の射線と左右の高台。右後方の中継機を守る |
| 包囲を破れ | 0002 | [005](../../Assets/SampleGameAssets/Environment/Field/005/Prefabs) | 正面は障壁で狭く、両翼に回り込める。中継機は左後方 |
| 紫電の雨・最後の通信 | 0003 | [006](../../Assets/SampleGameAssets/Environment/Field/006/Prefabs) | 高台を斜めに配置。前後から進入する機体に合わせて射撃位置を変える |

1. Field Prefab で床、手すり、高台、車両、建物を配置する。[共通の部品](../../Assets/SampleGameAssets/Environment/Field/Relay/Prefabs) を入れ替えたら、足場への進入と照準からの射線を Collider も含めて確認する。
2. [Stage](../../Assets/SampleGameAssets/Actor/Stage) 以下の各シーンで Root の子に Field を配置する。プレイヤーの出現姿勢を `player_spawn`、中継機の位置を `relay` で指定する。`approach_front`、`approach_right`、`approach_left` の順に、各波の先頭から 5 機ごとに進入口が切り替わる。これらは LocatorParts のキーで、オブジェクト名とは区別する。
3. 進入口の XZ と中継機の位置から進入方向と距離を求め、編隊に角度と距離の差を付ける。高さは中継機の Y を基準に、機種と [BattleMission](master/definitions/battle-mission.md) の飛行高度補正で決まる。飛行経路に建物が重ならないよう進入口を調整する。編成と敵数も同じマスターで指定する。

### 敵の外観

[機体と装備](../../Assets/SampleGameAssets/Actor/Prop/SignalBreak) の `pfb_act_drone` とテクスチャを全機種で共用する。`DefenseView` が機種ごとに Renderer の sharedMaterial を切り替え、`DroneArmor` が装甲と輪郭に識別色を反映する。突撃機は橙、狙撃機は紫、指揮機は赤で、大型の指揮機は発光の強さが周期的に変化する。被弾時は発光用の共有マテリアルを使う。共通機体は 1,852 三角形、ライフルは 2,664 三角形。元のモデルは [design/SignalBreak](../../design/SignalBreak) に置く。

## プレイヤーのモーション

[Human のモーション](../../Assets/SampleGameAssets/Motion/Human/hum001) は Humanoid としてインポートし、`mdl_mot_hum001_t_pose` の Avatar を共用する。クリップとブレンド時間は [キャラクターの ActorData](../../Assets/SampleGameAssets/Actor/Character/0001/Data/dat_act_chr_0001_battle.asset) に設定する。元の FBX は維持し、使用区間をインポーターで指定する。

- 移動とジャンプの上に、射撃と装填を上半身の加算レイヤーで再生する。装填は `rifle_reload` の 0〜78 フレームを使う。先頭を加算の基準姿勢にして、`ReloadState` がクリップの長さと装填時間から速度を決める。左手が離れている間は銃を右手に追従させる。
- `DefenseUseCase` はモデルの装填残り時間が正になった時に装填を指示し、ゼロに戻った時に解除する。手動装填、空弾倉、ウェーブ間の補給が対象。装填の可否と残弾数はモーションの完了に依存しない。
- 被弾は別の上半身加算レイヤーで再生する。`hit_reaction_short` の 0〜13 フレームを等速で使う。装甲が減った時に再生し、中継機だけが被弾した時は再生しない。決着時は勝敗の姿勢を優先する。
- 決着時に `IPlayerActorViewPort.ShowResult` で武器操作を止めて基礎状態を `ResultState` に切り替える。ジャンプ中なら戻り先を設定してからジャンプを中断する。両手を使うので銃を非表示にする。勝利は `victory` の 0〜87 フレーム、敗北は `defeat` の 0〜30 フレームを使い、戦果表示中は最後の姿勢を保つ。

## 決着演出

`DefenseUseCase` は決着したフレームに移動を止め、一度だけ戦績を記録する。その後の 3.6 秒は戦闘の判定を進めず、カメラと戦果表示に同じ進行率を渡す。Esc / B による帰還は演出中にも受け付ける。

- [カメラの Prefab](../../Assets/SampleGameAssets/Actor/Camera/battle/Prefabs/pfb_act_cam_battle.prefab) に `Default` と `Debrief` を登録する。`CameraActorPresenter` は勝利時にプレイヤーの正面へ回り込み、失敗時には倒された対象から上空へ引く。装甲損壊時の被写体はプレイヤー、中継機喪失時は破壊地点。`CameraActorView` が遮蔽物を確認し、Cinemachine の仮想カメラを切り替える。
- `DefenseHudScreenPresenter` は戦果を初回に設定し、以降は進行率と確定スコアを渡す。戦績の保存、勝敗判定、カメラ制御はスコアのカウントアップ完了に依存しない。

## 音声

[AudioConductor v2.5.1](https://github.com/CyberAgentGameEntertainment/AudioConductor/blob/v2.5.1/docs/README_JA.md) を SampleGameEngine から使用する。[Battle の音声フォルダ](../../Assets/SampleGameAssets/Audio/Battle) に BGM の設定、キューシート、オリジナル曲を置く。`DefenseView` が戦闘開始時に `Conductor` を生成し、`Relay` キューをループ再生する。決着時は勝利で 3.2 秒、敗北で 1.2 秒かけてフェードアウトする。途中撤退を含めて戦場の破棄時に解放する。射撃・装填・爆発・パルスは短い効果音を個別に再生する。

## 実装レビュー

| 優先度 | 観点と修正 | 確認先 |
| --- | --- | --- |
| P1 | 入力処理から戦闘の進行を分離した。Input で要求を渡し、セッションの Logic で消費する。決着時だけ戦績を保存する | [BattleSessionNode.cs](../../Assets/SampleGame/Scripts/Runtime/Battle/Lifecycle/Node/BattleSessionNode.cs#L77)・[DefenseUseCase.cs](../../Assets/SampleGame/Scripts/Runtime/Battle/Application/DefenseUseCase.cs#L62) |
| P1 | ステージ上の壁を通過する弾を修正。射手とトリガーを除外して得た射程で候補を絞る | [WeaponSensorGateway.cs](../../Assets/SampleGame/Scripts/Runtime/Battle/Infrastructure/WeaponSensorGateway.cs#L12)・[DefenseModel.cs](../../Assets/SampleGame/Scripts/Runtime/Battle/Domain/DefenseModel.cs#L96) |
| P2 | 照準と頭部の重なりを右肩越しのカメラで解消した。近距離の中継機はディザで透過させる | [カメラ Prefab](../../Assets/SampleGameAssets/Actor/Camera/battle/Prefabs/pfb_act_cam_battle.prefab)・[SignalBreak.shader](../../Assets/SampleGameAssets/Actor/Stage/SignalBreak.shader#L65) |
| P2 | 床と遮蔽物を Field の Prefab にまとめ、進入口を Stage、飛行高度を任務で設定する | [BattleMission](master/definitions/battle-mission.md)・[BattleStage](master/definitions/battle-stage.md) |

## 検証記録

- Unity 6000.7.0f1 で [DefenseModelTests](../../Assets/SampleGame/Scripts/Tests/Editor/DefenseModelTests.cs) の Edit Mode テスト 10 件が成功。全兵科の勝利、装甲と中継機の敗北、遮蔽物、手動と自動の装填、進入口の切り替えが対象。再実行には `unity command test run --mode editor --filter DefenseModelTests --json` を使う。
- Play Mode の初動迎撃 NORMAL で仮想マウスの射撃と R キーの手動装填を確認。装填中の残り秒数と 27 発から 32 発への復帰、砲撃予告を確認した。仮想ゲームパッドでも RT で射撃し、X で 20 発から満装填に戻ることを確認した。
- 初動迎撃 NORMAL で照準と発射を自動操作し、36 機撃破、中継機耐久 100 % で勝利を確認。装甲損壊時と中継機喪失時も、カメラの切り替え、戦果画面、敗北姿勢、BGM 停止を確認した。
- 装填中に砲撃を受けた時、装甲 130 → 106、装填残り 0.78 → 0.67 秒、残弾 31 → 32 を確認。被弾の再生中に装填の ActionHandle は再生中のまま、満装填後は Completed になった。
- 実機ビルド、描画負荷、全兵科と難易度の組み合わせによるバランス調整は未検証。飛行機械は地形を自動回避しない。
