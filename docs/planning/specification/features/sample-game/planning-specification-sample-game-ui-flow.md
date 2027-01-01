# SampleGame UI 画面構造・遷移仕様

SampleGame の UI 刷新に向けて、各画面の役割、決定・戻る操作、重ねて表示する画面を記録する。遷移の構成は PC 版『地球防衛軍6』を参考にしている。新しい UI のレイアウト、文言、画像、アイコン、演出は SampleGame 向けに設計する。

この初稿は作業ツリーの C# と Prefab をもとにしている。表示結果と入力操作は Unity の Play Mode で確認する。

## 画面遷移

実線は接続済みの遷移を示す。出撃トップから兵科選択へ進む項目名は、刷新案では「兵装変更」とする。

```mermaid
flowchart TD
    title["タイトル"] -->|オプション| option["タイトルオプション"]
    option -->|戻る| title
    title -->|スタート| sortie["出撃トップ"]
    sortie -->|出撃| mission["ミッション選択"]
    sortie -->|兵装変更| role["兵科選択"]
    mission -->|項目を決定| difficulty["難易度選択"]
    role -->|項目を決定| weapons["武器選択"]
    weapons -->|戻る| role
    difficulty -->|閉じる| mission
    difficulty -->|項目を決定| confirm["出撃確認"]
    confirm -->|キャンセル・背景クリック| difficulty
    confirm -->|出撃を承認| battle["Battle"]
```

出撃準備の各画面は共通の出撃ベース上に表示される。出撃ベースの戻るボタンはナビゲーション履歴を一段戻す。出撃トップ、兵科選択、武器選択、ミッション選択からの戻り先は、それぞれタイトル、出撃トップ、兵科選択、出撃トップ。難易度選択には専用の閉じるボタンがある。

## 出撃準備の刷新案

| 画面 | ノードと表示の分担 | 戻るときの状態 |
| --- | --- | --- |
| 出撃トップ | 既存ノード。出撃などの操作、確定兵装の要約、確定兵科の3Dを表示 | タイトル |
| 兵科選択 | 既存ノード。候補の一覧と要約を表示し、3Dは閲覧中の兵科に切り替える | 出撃トップの「兵装変更」にフォーカス |
| 武器選択 | 兵科選択の子ノード。左に兵科一覧を操作不可で残し、中央の3Dを武器と上半身に寄せる。右に適合する所持武器と性能を表示 | 元の兵科行と全身の構図。武器行の決定で兵科と武器を同時に確定し、同じ一覧で装備中を更新 |
| ミッション選択・難易度選択 | 既存ノード。3Dを隠し、任務・難易度の情報と確定兵装の要約を表示 | 難易度からは元の任務行、任務一覧からは出撃トップ |
| 出撃確認 | 共通メッセージダイアログ。任務・難易度・兵装の要約と出撃・取消を表示 | 取消で元の難易度に復帰 |

背景と3Dプレビューは親の `SortieScreenNode` の表示期間に合わせて管理する。子ノードは画面の表示・入力と、親に渡す構図の指定を担当する。武器一覧の選択や保存の仕様は [PBI-0002](../../../../../backlog/sample-game/pbi-0002-weapon-loadout/README.md)、画面配置は [兵科選択と3Dプレビューのワイヤーフレーム](planning-specification-sample-game-class-selection-wireframes.md) を参照する。

## 現行画面の一覧

| 画面 | 構成 | 現在の操作 |
| --- | --- | --- |
| タイトル | タイトル表示、スタート、オプション | スタートで出撃トップ、オプションでタイトルオプションへ進む |
| タイトルオプション | オプション見出し、戻る | 戻るでタイトルを開く。設定項目の操作は未接続 |
| 出撃ベース | 出撃準備の共通枠、プレイヤーの兵科・装備・アーマー情報、ヘルプ、戻る | 戻るで履歴を一段戻す |
| 出撃トップ | 出撃準備メニューと説明欄 | 出撃でミッション選択、兵科・武器選択で兵科選択へ進む。戦歴確認、ゲーム設定・操作マニュアル、メニュー内のタイトルに戻るは遷移未接続 |
| 兵科選択 | 兵科一覧、装備付き3D、兵科の特徴 | 兵科を選ぶと武器選択を開く |
| 武器選択 | 所持武器、性能、兵装の確定。左の兵科一覧は閲覧のみ | 戻ると保存せず兵科選択へ。武器行を決定すると兵科と武器を保存し、その場で装備中を更新 |
| ミッション選択 | ミッション一覧と説明欄 | いずれかの項目の決定で難易度選択を開く |
| 難易度選択 | 難易度一覧、説明欄、閉じるボタン。Backdrop を背面に表示 | 決定で出撃確認を開く。閉じるとミッション選択へ戻る |
| 出撃確認 | 汎用メッセージダイアログ。見出し、本文、出撃ボタン | 出撃の承認で Battle への遷移を要求する。背景クリックによる取り消しで難易度選択に戻る |
| Battle | 戦闘画面とHUD | 確定兵科、装備、任務、難易度を使って戦闘を開始する |

閲覧中の兵科の特徴は兵科選択に表示する。出撃には保存済みの兵科と装備を使う。ミッションの ID は出撃準備セッションが保持する。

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
