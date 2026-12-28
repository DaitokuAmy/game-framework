# SampleGame UI 画面構造・遷移仕様

SampleGame の UI 刷新に向けて、各画面の役割、決定・戻る操作、重ねて表示する画面を記録する。遷移の構成は PC 版『地球防衛軍6』を参考にしている。新しい UI のレイアウト、文言、画像、アイコン、演出は SampleGame 向けに設計する。

この初稿は作業ツリーの C# と Prefab をもとにしている。表示結果と入力操作は Unity の Play Mode で確認する。

## 画面遷移

実線は接続済みの操作、点線は出撃承認後に呼ばれる未実装の遷移を示す。

```mermaid
flowchart TD
    title["タイトル"] -->|オプション| option["タイトルオプション"]
    option -->|戻る| title
    title -->|スタート| sortie["出撃トップ"]
    sortie -->|出撃| mission["ミッション選択"]
    sortie -->|兵科・武器選択| role["兵科選択"]
    mission -->|項目を決定| difficulty["難易度選択"]
    role -->|項目を決定| info["兵科情報"]
    difficulty -->|閉じる| mission
    difficulty -->|項目を決定| confirm["出撃確認"]
    confirm -->|キャンセル・背景クリック| difficulty
    confirm -.->|出撃を承認| battle["Battle"]
```

出撃準備の各画面は共通の出撃ベース上に表示される。出撃ベースの戻るボタンはナビゲーション履歴を一段戻す。出撃トップ、兵科選択、兵科情報、ミッション選択からの戻り先は、それぞれタイトル、出撃トップ、兵科選択、出撃トップ。難易度選択には専用の閉じるボタンがある。

## 画面一覧

| 画面 | 構成 | 現在の操作 |
| --- | --- | --- |
| タイトル | タイトル表示、スタート、オプション | スタートで出撃トップ、オプションでタイトルオプションへ進む |
| タイトルオプション | オプション見出し、戻る | 戻るでタイトルを開く。設定項目の操作は未接続 |
| 出撃ベース | 出撃準備の共通枠、プレイヤーの兵科・装備・アーマー情報、ヘルプ、戻る | 戻るで履歴を一段戻す |
| 出撃トップ | 出撃準備メニューと説明欄 | 出撃でミッション選択、兵科・武器選択で兵科選択へ進む。戦歴確認、ゲーム設定・操作マニュアル、メニュー内のタイトルに戻るは遷移未接続 |
| 兵科選択 | 兵科一覧、専用アイコン、案内欄 | 選んだ兵科の情報を開く |
| 兵科情報 | 選んだ兵科のアイコン、名前、特徴。兵科選択を暗くして手前に表示 | 閉じると兵科選択に戻る |
| ミッション選択 | ミッション一覧と説明欄 | いずれかの項目の決定で難易度選択を開く |
| 難易度選択 | 難易度一覧、説明欄、閉じるボタン。Backdrop を背面に表示 | 決定で出撃確認を開く。閉じるとミッション選択へ戻る |
| 出撃確認 | 汎用メッセージダイアログ。見出し、本文、出撃ボタン | 出撃の承認で Battle への遷移を要求する。背景クリックによる取り消しで難易度選択に戻る |
| Battle | HUD の Timeline アセットあり | Battle HUD・ポーズへの遷移は未実装 |

決定した兵科は兵科情報に反映する。ミッションの ID は出撃準備セッションが保持する。選んだミッションや難易度を使った Battle 開始は未実装。

## 共通 UI

| UI | 役割 |
| --- | --- |
| Backdrop | 難易度選択など、手前の UI の背面を暗くする |
| Loading / Fader | 読み込み表示と画面のフェード |
| Notification | 通知表示用の常駐画面 |
| Message / Selection | メッセージ確認と項目選択に使う共通ダイアログ。出撃確認は Message を使う |

## 刷新の最初の範囲

出撃トップを起点に、ミッション選択、難易度選択、出撃確認までを一続きの画面として扱う。この範囲で、一覧と説明欄の配置、項目の選択状態、決定・戻る操作、ダイアログ表示中の背景処理を確認できる。使用する入力デバイスと、戻ったときのフォーカス復元は実機確認のうえ仕様化する。

## 実装参照

- 画面登録と遷移ツリー [Introduction](../../../../../Assets/SampleGame/Scripts/Runtime/Common/Lifecycle/AppNavigator.Introduction.cs)・[OutGame](../../../../../Assets/SampleGame/Scripts/Runtime/Common/Lifecycle/AppNavigator.OutGame.cs)・[Battle](../../../../../Assets/SampleGame/Scripts/Runtime/Common/Lifecycle/AppNavigator.Battle.cs)
- 画面操作 [タイトル](../../../../../Assets/SampleGame/Scripts/Runtime/Introduction/Application/TitleUseCase.cs)・[出撃準備](../../../../../Assets/SampleGame/Scripts/Runtime/OutGame/Application/SortieUseCase.cs)・[出撃準備の Presenter](../../../../../Assets/SampleGame/Scripts/Runtime/OutGame/Presentation/Presenter)
- 画面 Prefab [Introduction](../../../../../Assets/SampleGame/UI/Introduction/Prefabs/Screen)・[OutGame](../../../../../Assets/SampleGame/UI/OutGame/Prefabs/Screen)・[Resident](../../../../../Assets/SampleGame/UI/Resident/Prefabs)
- 常駐 UI の読み込み [MainSessionNode](../../../../../Assets/SampleGame/Scripts/Runtime/Main/Lifecycle/Node/MainSessionNode.cs)
