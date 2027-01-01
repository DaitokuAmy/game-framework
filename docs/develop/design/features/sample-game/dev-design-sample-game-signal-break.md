# SIGNAL BREAK の実装設計

[ゲームデザイン](../../../../planning/game-design/features/sample-game/planning-game-design-sample-game-battle.md) · [レビューと検証](../../../testing/features/sample-game/dev-testing-sample-game-signal-break.md)

## クラス設計

| 層 | 担当 |
| --- | --- |
| Core | 出撃時の値をまとめる SortiePlan と任務の定義。防衛戦の観測結果を公開する |
| Domain | EnemyModel は個体の HP、移動と攻撃、WeaponModel は射撃と装填、PlayerModel は装甲、RelayModel は中継機の位置と耐久、BattleProgressModel はウェーブと戦果を管理する |
| DomainService | ModelStore が AutoIdModelStorage で敵機を管理し、BattleProgressDomainService が接触通知の解決、出現と退場を進める |
| Application | SortieUseCase が選択を確定する。SessionUseCase が出撃準備と終了を担当する。BattleFlowUseCase は戦闘中の更新、ResultUseCase は決着後の処理を担当する。SessionUseCase と BattleFlowUseCase で共通する操作は EnemyActorProcessor と WeaponActorProcessor に置く |
| Infrastructure | 入力と武器の接触をそれぞれの Gateway から UseCase に渡し、戦績は Repository から保存する |
| Presentation / View | Presenter が表示に必要な値を渡す。プレイヤーとカメラは既存 Actor を使用する。敵機は個体ごとに Actor を生成し、機種ごとに Body を再利用する。HUD は [uGUI の Screen](../../../../art/direction/features/sample-game/art-direction-sample-game-ui-assets.md#防衛戦の-hud) として表示する |
| Lifecycle | BattleSessionNode が DI と更新の寿命を接続する |

## ステージの編集

| 任務 | Stage | Field | 地形と射線 |
| --- | --- | --- | --- |
| 初動迎撃 | 0001 | [004](../../../../../Assets/SampleGameAssets/Environment/Field/004/Prefabs) | 滑走路中央の射線と左右の高台。右後方の中継機を守る |
| 包囲を破れ | 0002 | [005](../../../../../Assets/SampleGameAssets/Environment/Field/005/Prefabs) | 正面は障壁で狭く、両翼に回り込める。中継機は左後方 |
| 紫電の雨・最後の通信 | 0003 | [006](../../../../../Assets/SampleGameAssets/Environment/Field/006/Prefabs) | 高台を斜めに配置。前後から進入する機体に合わせて射撃位置を変える |

1. Field Prefab で床、手すり、高台、車両、建物を配置する。[共通の部品](../../../../../Assets/SampleGameAssets/Environment/Prop/001/Prefabs) を入れ替えたら、足場への進入と照準からの射線を Collider も含めて確認する。
2. [Stage](../../../../../Assets/SampleGameAssets/Actor/Stage) 以下の各シーンで Root の子に Field を配置する。プレイヤーの出現姿勢を `player_spawn`、中継機の位置を `relay` で指定する。`approach_front`、`approach_right`、`approach_left` の順に、各波の先頭から 5 機ごとに進入口が切り替わる。これらは LocatorParts のキーで、オブジェクト名とは区別する。
3. 進入口の XZ と中継機の位置から進入方向と距離を求め、編隊に角度と距離の差を付ける。高さは中継機の Y を基準に、機種と [BattleMission](master-data/dev-design-sample-game-master-data-battle-mission.md) の飛行高度補正で決まる。飛行経路に建物が重ならないよう進入口を調整する。編成と敵数も同じマスターで指定する。

### 敵の外観

[敵機](../../../../../Assets/SampleGameAssets/Actor/Enemy/0001) は突撃機の `pfb_act_enm_0001_00` を親に、狙撃機の `01`、指揮機の `02` を Prefab Variant として用意する。メッシュとテクスチャを共用し、装甲を機種別に設定する。`EnemyActorCoordinator` が機種ごとに ActorBody を再利用し、個体ごとの `EnemyActorPresenter` が飛行姿勢と被弾表示を更新する。Prefab ルートの `SphereReceiveCollider` が通常機と狙撃機では半径 0.85 m、指揮機では 2.5 m の受け判定を持つ。`DroneArmor` が装甲と輪郭に識別色を反映する。突撃機は橙、狙撃機は紫、指揮機は赤で、大型の指揮機は発光の強さが周期的に変化する。被弾時は発光用の共有マテリアルを使う。共通機体は 1,852 三角形、[ライフル](../../../../../Assets/SampleGameAssets/Actor/Weapon/0001) は 2,664 三角形。元のモデルは [SampleGame のアセットリスト](../../../../art/asset-management/features/sample-game/art-asset-management-sample-game-asset-list.md) に置く。

## ドッジロール

- `PlayerModel` が接地、回避の成立、砲撃を回避できる時間と再使用を管理する。落下と中継機へのダメージには回避を適用しない。
- `DodgeRollState` は [回避用の全身クリップ](../../../../../Assets/SampleGameAssets/Motion/Human/hum001/anim_mot_hum001_dodge_roll.fbx) を再生する。腰の前進に合わせた累積距離の差分を Body へ渡し、重力と合わせて一回の `CharacterController.Move` で処理する。壁で止まった分を次のフレームに持ち越さない。

## プレイヤーのモーション

[Human のモーション](../../../../../Assets/SampleGameAssets/Motion/Human/hum001) は Humanoid としてインポートし、`mdl_mot_hum001_t_pose` の Avatar を共用する。クリップとブレンド時間は [キャラクターの ActorData](../../../../../Assets/SampleGameAssets/Actor/Character/0001/Data/dat_act_chr_0001_battle.asset) に設定する。元の FBX は維持し、使用区間をインポーターで指定する。

- 移動とジャンプの上に、射撃と装填を上半身の加算レイヤーで再生する。装填は `rifle_reload` の 0〜78 フレームを使う。先頭を加算の基準姿勢にして、`ReloadState` がクリップの長さと装填時間から速度を決める。左手が離れている間は銃を右手に追従させる。
- `WeaponActorProcessor` はモデルの装填残り時間が正になった時に装填を指示し、ゼロに戻った時に解除する。手動装填、空弾倉、ウェーブ間の補給が対象。装填の可否と残弾数はモーションの完了に依存しない。
- 被弾は別の上半身加算レイヤーで再生する。`hit_reaction_short` の 0〜13 フレームを等速で使う。装甲が減った時に再生し、中継機だけが被弾した時は再生しない。決着時は勝敗の姿勢を優先する。
- 戦果演出の開始時に `IPlayerActorViewPort.ShowResult` で武器操作を止めて基礎状態を `ResultState` に切り替える。ジャンプ中なら戻り先を設定してからジャンプを中断する。両手を使うので銃を非表示にする。勝利は `victory` の 0〜87 フレーム、敗北は `defeat` の 0〜30 フレームを使い、戦果表示中は最後の姿勢を保つ。

## 決着演出

決着したフレームに戦闘の進行を止め、最後の撃破や破壊のエフェクトを再生する。`ResultUseCase.Start` はカーソルのロックを解除し、移動を止め、一度だけ戦績を記録する。[Battle Config](../../../../../Assets/SampleGame/Gameplay/Config/dat_gameplay_battle_config.asset) の `Result Delay Seconds` で指定した時間を置いてから戦果演出を始める。初期値は 1.5 秒で、0 秒なら即座に始まる。戦果演出の 3.6 秒間はカメラと戦果表示に同じ進行率を渡す。Esc / B による帰還は演出中にも受け付ける。

- [カメラの Prefab](../../../../../Assets/SampleGameAssets/Actor/Camera/battle/Prefabs/pfb_act_cam_battle.prefab) に `Default` と `Debrief` を登録する。`CameraActorPresenter` は勝利時にプレイヤーの正面へ回り込み、失敗時には倒された対象から上空へ引く。装甲損壊時の被写体はプレイヤー、中継機喪失時は破壊地点。`BattleCameraActorView` が遮蔽物を確認し、Cinemachine の仮想カメラを切り替える。
- `HudScreenPresenter` が画面に ViewModel をバインドする。`ResultUIView` が戦果と進行率を購読し、スコアを表示する。戦績の保存、勝敗判定、カメラ制御はスコアのカウントアップ完了に依存しない。

## 音声

MainSession の `AudioManager` が AudioConductor を生成・破棄する。共通設定は [AudioConductorSettings](../../../../../Assets/SampleGameAssets/Audio/dat_aud_conductor_settings.asset) に置く。バトルの `SessionUseCase` は [BattleConfig](../../../../../Assets/SampleGame/Gameplay/Config/dat_gameplay_battle_config.asset) のキーを `ICueSheetRegistry` に渡す。実装の `AudioManager` が `AudioAssetRepository` からロードして登録する。BGM は [Audio/Bgm](../../../../../Assets/SampleGameAssets/Audio/Bgm)、SE は [Audio/SE](../../../../../Assets/SampleGameAssets/Audio/SE) 以下のシート別フォルダに配置する。Audio カテゴリキーは `aud` とし、AudioClip は `adc_aud_`、CueSheet と設定は `dat_aud_` で始める。SE のキューシートは `SE/Battle/dat_aud_se_battle.asset` のように、用途を表す PascalCase のフォルダに配置する。BGM は曲ごとに 1 CueSheet と 1 Cue を用意し、アセットキー・シート名・Cue 名を揃える。SE は用途に応じて `se_builtin`、`se_common`、`se_battle` に分ける。`se_builtin` はローカルの Addressables としてビルドに同梱し、更新の有無に関わらず使えるようにする。`se_common` は更新可能な Addressables として MainSession の開始時から終了まで保持する。`se_battle` などの機能別シートは、そのセッションで読み込んで退出時に解放する。

Presenter は注入された `AudioManager` を使う。Prefab 上の `ButtonUIView` などは、MainSession が接続した `Sound.PlayOneShot` から登録済みの SE を鳴らせる。`BattleEffectPresenter` が決着時の BGM フェードを制御する。バトル終了時にバトル用キューシートの音声を停止し、登録を解除してから、Repository がアセットを解放する。[SESignalEvent](../../../../../Assets/SampleGameEngine/Scripts/Runtime/Audio/SESignalEvent.cs) は `SECueReference` にシート名と Cue ID を保存する。Inspector では SE のキューシートとキューを選べる。BattleConfig の爆発音とパルス音には、AudioConductor の Cue Enum Definition が生成した `SeBattle` を使う。キューを追加・変更したら Unity の `Tools > Audio Conductor > Generate Cue Enums` で再生成する。発射音、マガジン、ボルト、回避、被弾のタイミングは [各 Actor のシーケンス](dev-design-sample-game-actors.md#アクションの途中でイベントを発生させる) で調整する。爆発とパルスは発生通知で再生する。

銃口、爆発、パルスには [ParticleSystem](../../../../../Assets/SampleGameAssets/ParticleSystem) の単発 Prefab を使う。元の素材は `3rdParty/EffectTexturesAndPrefabs` の HitEffect_A、Explosion_A、HitEffect_B。バトルセッションで登録する `VfxManager` が再生終了時にプールへ戻す。
