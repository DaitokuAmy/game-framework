# SIGNAL BREAK のレビューと検証

[ゲームデザイン](../../../../planning/game-design/features/sample-game/planning-game-design-sample-game-battle.md) · [実装設計](../../../design/features/sample-game/dev-design-sample-game-signal-break.md)

## 動作確認の手順

[entry.unity](../../../../../Assets/SampleGame/Scenes/entry.unity) を Play Mode で開き、スタート → 出撃 → 初動迎撃 → NORMAL → 出撃で始める。既定は遊撃兵。兵科武器選択で別の兵科を決定すると装備欄が切り替わり、次回もその兵科で始められる。

## 検証条件

- 装備と難易度を変えて出撃し、表示と実際の弾数が一致する。
- 長押し、短押し、空弾倉、パルス再使用待ち、被弾、予告からの退避を確認する。
- 無操作の敗北と全波撃破の勝利がそれぞれ一度だけ確定する。決着前の撤退は戦績に含めない。
- 出撃準備へ戻って再入場し、前回の敵、UI、入力購読が残らない。

## クラスレビュー

- Finding 1 [P1] 出撃条件の欠落。`Assets/SampleGame/Scripts/Runtime/OutGame/Presentation/Presenter/SortieDifficultySelectScreenPresenter.cs:24` で選択位置を捨てていた。兵科と難易度を含む出撃情報を遷移時に確定する。
- Finding 2 [P1] 射撃の二重発火。`Assets/SampleGame/Scripts/Runtime/Battle/Infrastructure/Gateway/UserInputGateway.cs:43` の単発通知と連射の併用は一押しで二重に開始し得る。発射の確定をモデルに集め、確定した弾だけモーションと弾道に反映する。
- Finding 3 [P2] 接地観測と行動の寿命。`Assets/SampleGame/Scripts/Runtime/Battle/Application/UseCase/SessionUseCase.cs:87` からの終了時と戦闘決着時に、移動や射撃入力、照準の捕捉、更新の解除を確認する。

## 実装レビュー

| 優先度 | 観点と修正 | 確認先 |
| --- | --- | --- |
| P1 | 入力処理から戦闘の進行を分離した。Input で要求を渡し、セッションの Logic で消費する。決着時だけ戦績を保存する | [BattleSessionNode.cs](../../../../../Assets/SampleGame/Scripts/Runtime/Battle/Lifecycle/Node/BattleSessionNode.cs#L77)・[BattleFlowUseCase.cs](../../../../../Assets/SampleGame/Scripts/Runtime/Battle/Application/UseCase/BattleFlowUseCase.cs) |
| P1 | ステージ上の壁を通過する弾を修正。射手とトリガーを除外して得た射程を飛翔体に設定する | [WeaponSensorGateway.cs](../../../../../Assets/SampleGame/Scripts/Runtime/Battle/Infrastructure/Gateway/WeaponSensorGateway.cs)・[WeaponActorProcessor.cs](../../../../../Assets/SampleGame/Scripts/Runtime/Battle/Application/Processor/WeaponActorProcessor.cs) |
| P2 | 照準と頭部の重なりを右肩越しのカメラで解消した。近距離の中継機はディザで透過させる | [カメラ Prefab](../../../../../Assets/SampleGameAssets/Actor/Camera/battle/Prefabs/pfb_act_cam_battle.prefab)・[Relay.shader](../../../../../Assets/SampleGameEngine/Shaders/Relay.shader) |
| P2 | 床と遮蔽物を Field の Prefab にまとめ、進入口を Stage、飛行高度を任務で設定する | [BattleMission](../../../design/features/sample-game/master-data/dev-design-sample-game-master-data-battle-mission.md)・[BattleStage](../../../design/features/sample-game/master-data/dev-design-sample-game-master-data-battle-stage.md) |

## 検証記録

- Unity 6000.7.0f1 で [BattleProgressModelTests](../../../../../Assets/SampleGame/Scripts/Tests/Editor/BattleProgressModelTests.cs) の Edit Mode テスト 14 件が成功。全兵科の勝利、装甲と中継機の敗北、個体別の HP と退場、接触通知の有無、回避の成立と再使用、手動と自動の装填、進入口の切り替えが対象。再実行には `unity command test run --mode editor --filter BattleProgressModelTests --json` を使う。
- 初動迎撃 NORMAL で仮想ゲームパッドの LB と右入力で右へ 4 m、仮想キーボードの左 Ctrl 単独で前方へ 4 m 回避した。前方 2 m に厚さ 0.25 m の壁を置いた場合は約 1.55 m で停止した。
- Play Mode の初動迎撃 NORMAL で仮想マウスの射撃と R キーの手動装填を確認。装填中の残り秒数と 27 発から 32 発への復帰、砲撃予告を確認した。仮想ゲームパッドでも RT で射撃し、X で 20 発から満装填に戻ることを確認した。
- 初動迎撃 NORMAL で照準と発射を自動操作し、SABLE AR と NOVA GL でそれぞれ 36 機撃破、中継機耐久 100 % で勝利を確認。NOVA GL の第 2 波では、敵モデル 4 体の個体 ID が Actor と受け判定の両方に一致した。決着時には受け判定、飛翔中の弾、範囲判定がすべて解除された。装甲損壊時と中継機喪失時も、カメラの切り替え、戦果画面、敗北姿勢、BGM 停止を確認した。
- 装填中に砲撃を受けた時、装甲 130 → 106、装填残り 0.78 → 0.67 秒、残弾 31 → 32 を確認。被弾の再生中に装填の ActionHandle は再生中のまま、満装填後は Completed になった。
- 実機ビルド、描画負荷、全兵科と難易度の組み合わせによるバランス調整は未検証。飛行機械は地形を自動回避しない。
