# アーキテクチャ索引

このプロジェクトの目的は、ジャンルを問わずゲーム制作に使える GameFramework を作ること。SampleGame で実際にゲームを作りながら、次の二つを進める。

1. **フレームワークを検証する。** 入力から表示、終了時の解放までをつなぎ、API の不足や責務の重複を見つける。ゲームを変えても必要な手順や保証は GameFramework に反映する。
2. **ゲームの作り方を蓄積する。** どの条件で、どの仕組みを選んだかを実装例とともに残す。AI が別のゲームを作るときにも、仕様に応じて同じ判断を再現できるようにする。

最終的には、GameFramework パッケージにゲーム開発用の文書とスキルを同梱し、導入先のリポジトリで AI が利用できるようにする。[配布方針と導入先での検証](ai-development.md) に、汎用化する内容と SampleGame に残す実例の境界をまとめる。

## ゲームを作るときの三つの入口

| 領域 | 最初に決めること | SampleGame で追える例 | 別のゲームで選び直せること |
| --- | --- | --- | --- |
| [アウトゲーム](../sample-game/out-game.md) | 画面を閉じても残す状態と、画面の寿命で終える操作 | ミッション選択 → 難易度選択 → 出撃確認。戻る操作と確認中の取り消し | 画面の階層、遷移先、確定のタイミング |
| [アセット管理](../sample-game/assets.md) | 何を一緒にロードし、誰がいつ解放するか | 同じ Stage を使う複数の Mission、一覧より遅れて届くサムネイル | 素材の分割、ロード方式、キャッシュの寿命 |
| [インゲーム](../sample-game/battle.md) | ゲームの成立条件と、各 Actor に伝える表示の指示 | 接地の観測 → ジャンプの成立 → 空中状態の反映と再生 | センサーの方式、操作対象の数、[基礎状態とアクション](actor-actions.md) の分け方 |

### クラスの実例を読む

| 実例 | 主なクラス | 確認できること |
| --- | --- | --- |
| [一覧のプレビューと画面遷移](references/mission-selection.md) | `SortieMissionSelectScreenPresenter`、`SortieUseCase`、`UIAssetRepository` | 操作の購読、画像の非同期ロードとキャッシュ、選択の確定と遷移 |
| [ジャンプの成立から表示まで](references/player-jump.md) | `PlayerUseCase`、`PlayerModel`、`PlayerActorViewModel`、`PlayerActorPresenter`、`BattleCharacterActorView` | 同じ操作から、保持する状態と一度だけの指示を出し分ける流れ |

### 実装から改善点を見つける

利用側に同じ後始末や順序制御が繰り返し現れたら、別のゲームでも同じ制約が必要かを確かめる。例えば、再生の差し替えで前の State を終了し、待機者に終了理由を返す処理は、攻撃でもパズルの駒でも共通する。`ActorActionPlayer` がこの手順を保証する。どの入力で次の攻撃が成立するか、どの駒を合成できるかは、各ゲームのドメインが決める。

API を見直すときは、利用側で困った具体的な操作、共通に保証したい挙動、ゲーム側に残す選択肢を整理する。利用手順で解決できる点は実装例に、API の契約を変えた点はパッケージの文書と対応する検証に反映する。

## 変更先を決める

| 判断の基準 | 変更先 | 例 |
| --- | --- | --- |
| ゲームの仕様を知らずに共通の処理順や寿命を保証できる | [GameFramework](../../Packages/com.daitokuamy.gameframework/Scripts/Runtime) | Actor の着脱、Action の割り込み、センサーの前回値と今回値 |
| SampleGame の素材を単独で再生するビューアでも必要になる | [SampleGameEngine](../../Assets/SampleGameEngine/Scripts/Runtime) | キャラクターの View、移動部品、ActorData、素材の Request |
| セッション、プレイヤーの役割、出撃条件などゲーム本体の事情を知る | [SampleGame](../../Assets/SampleGame) | ミッションの選択、ジャンプの成立条件、Actor の生成手順、入力設定、マスター |
| Unity で制作する素材や、それらを組み合わせた表示用アセットである | [SampleGameAssets](../../Assets/SampleGameAssets) | Field の Prefab、Stage のシーン、キャラクターのモーション |

例えば接地判定を追加するとき、検出履歴の比較はパッケージ、CharacterController の移動と重力は SampleGameEngine、足元の観測条件とジャンプ可否は SampleGame に置く。観測条件とゲーム上の判断も担当が異なる。[接地からジャンプまでの流れ](../sample-game/battle.md) を参照する。

## 作業から引く

| 作業 | 読む文書 |
| --- | --- |
| SampleGame の開発作業に合わせてスキルを選ぶ | [開発用スキルと依頼例](../sample-game/README.md#samplegame-開発用のスキル) |
| パッケージのシステムや API を変更する | [アセンブリと依存方向](game-framework-architecture.md) · [実装と API 設計の方針](../overview/design-guidelines.md) |
| SampleGame の処理を追加する、クラスの責務を判断する | [SampleGame の実装ルール](../sample-game/README.md) |
| サフィックスから配置先を探す、`internal` と `public` を選ぶ | [クラスの配置と公開範囲](../sample-game/class-placement.md) |
| SampleGame の層を追加する、`.asmdef`・`.asmref`・`InternalsVisibleTo` を確認する | [SampleGame のアセンブリ設計](../sample-game/assembly-design.md) |
| 画面、ダイアログ、入力、画面遷移を追加する | [OutGame と出撃準備](../sample-game/out-game.md) · [NavigationSystem](../overview/navigation-system.md) · [UISystem](../overview/ui-system.md) |
| バトルの初期化、操作、センサー、更新順を変更する | [Battle とゲーム進行](../sample-game/battle.md) |
| Actor の種類や表示状態を追加する | [Actor の組み立てと表示](../sample-game/actors.md) |
| アクションの再生、割り込み、複数 Actor の連携を設計する | [基礎状態とアクション](actor-actions.md) · [PlayableSystem](../overview/playable-system.md) |
| Field、Stage、Prefab、ActorData の置き場所や読み込みを決める | [素材と Actor のアセット](../sample-game/assets.md) · [AssetSystem](../overview/asset-system.md) |
| ゲームの定義データを追加する | [マスター共通ルールとテーブル一覧](../sample-game/master/README.md) |
| UI の見た目や画像を変更する | [UI デザイン](../sample-game/ui-design-guidelines.md) · [UI アセット](../sample-game/ui-assets.md) |

コードの記述は [コーディングガイドライン](../overview/coding-guidelines.md) と [コーディング例](../overview/coding-examples.md)、アセット名は [Unity 命名規則](../overview/unity-naming-guidelines.md) に従う。
