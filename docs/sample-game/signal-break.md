# SIGNAL BREAK　中継線防衛

## 仕様

出撃準備で兵科を選び、任務と難易度を確定する。プレイヤーは中継機のそばに降下し、通信が復旧するまで三波の飛行機械を迎撃する。最終波の指揮機を含む全機撃破で勝利する。装甲または中継機の耐久がゼロになると敗北する。結果画面から出撃準備へ戻り、別の装備や難易度で再挑戦できる。

- 任務ごとに敵数と編成を変える。橙の突撃機は中継機へ接近して自爆する。紫の狙撃機はプレイヤーの足元に着弾を予告する。赤の指揮機は大型で耐久が高い。レーダーと予告円で画面外からの攻撃を読めるようにする。
- 兵科で連射間隔、威力、弾数、装甲が変わる。難易度は敵の耐久、進行速度、被害量に反映する。射撃は押し続けて連射、弾切れで自動装填。パルスは周囲の群れをまとめて攻撃でき、再使用には時間がかかる。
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
| Presentation / View | Presenter が表示に必要な値を渡す。プレイヤーとカメラは既存 Actor を使用する。群れ、弾道、中継機は一括描画し、HUD は戦闘に合わせて表示する |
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

## 実装レビュー

| 優先度 | 観点と修正 | 確認先 |
| --- | --- | --- |
| P1 | 入力処理から戦闘の進行を分離した。Input で要求を渡し、セッションの Logic で消費する。決着時だけ戦績を保存する | [BattleSessionNode.cs](../../Assets/SampleGame/Scripts/Runtime/Battle/Lifecycle/Node/BattleSessionNode.cs#L77)・[DefenseUseCase.cs](../../Assets/SampleGame/Scripts/Runtime/Battle/Application/DefenseUseCase.cs#L62) |
| P1 | ステージ上の壁を通過する弾を修正。射手とトリガーを除外して得た射程で候補を絞る | [WeaponSensorGateway.cs](../../Assets/SampleGame/Scripts/Runtime/Battle/Infrastructure/WeaponSensorGateway.cs#L12)・[DefenseModel.cs](../../Assets/SampleGame/Scripts/Runtime/Battle/Domain/DefenseModel.cs#L96) |
| P2 | 照準と頭部の重なりを右肩越しのカメラで解消した。近距離の中継機はディザで透過させる | [カメラ Prefab](../../Assets/SampleGameAssets/Actor/Camera/battle/Prefabs/pfb_act_cam_battle.prefab)・[SignalBreak.shader](../../Assets/SampleGameAssets/Actor/Stage/SignalBreak.shader#L65) |
| P2 | 起伏のある地形では基地床を無効にした。飛行高度は任務、床の描画はステージで設定する | [BattleMission](master/definitions/battle-mission.md)・[BattleStage](master/definitions/battle-stage.md) |

## 検証記録

- Unity 6000.7.0f1 で再コンパイルし、[DefenseModelTests](../../Assets/SampleGame/Scripts/Tests/Editor/DefenseModelTests.cs) の Edit Mode テスト 8 件が成功。再実行には `unity command test run --mode editor --filter DefenseModelTests --json` を使う。
- Editor の Play Mode でタイトルから初動迎撃 NORMAL に遷移。自動照準でカメラを動かし、Input System の仮想マウスで射撃。全 36 機撃破、中継機 100%、13,500 点。帰還後の戦歴と照合した。
- 全 4 任務への遷移、装甲と中継機それぞれの破壊、再出撃、途中撤退、仮想ゲームパッドの同時入力を確認。撤退前後で撃破数と最高得点が変化しないことを確認した。確認用の保存値は削除済み。
- 未検証の範囲は実機ビルド、実際の操作感、全組み合わせの難易度調整。群れは簡易飛行モデルで、個体ごとの地形回避は行わない。HUD は IMGUI を使っており、既存 UI 部品への統合と描画負荷の計測は残っている。
