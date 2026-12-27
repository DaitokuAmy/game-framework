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
