# UISystem

## 決定事項

- ダイアログの View は `AnimatableUIScreen` を直接継承する。選択結果は個別 View のボタンから Presenter に通知する。共通の `IDialog`、専用 View 基底、背面キャンセルボタンは削除した。
- ダイアログの実際の描画順はエンジンが決め、Presenter に設定する。暗幕はその順序に追従し、Navigator は描画順をコンストラクタで渡さない。
- 同じ Presenter 型のダイアログを複数重ねて表示できる。Unity でメッセージを二枚重ね、上の一枚だけをキャンセルできることを確認した。
- メッセージ画面と選択画面の表示には、Navigator から型付きのパラメーターを渡す。View への反映は Presenter が担当する。
- Resident の選択画面は、メッセージ画面と同じ青灰色のパネル・文字・操作ボタンに揃える。選択肢の一覧とスクロールは維持する。
- SampleGame の画面が Presenter に公開する操作通知は `IReadOnlyObservableEvent` に揃える。Presenter は購読をスコープに登録し、画面内部では既存の R3 のボタン入力を利用する。
- Main セッションは `UIDialogManager.LoadAsync` で共通ダイアログの先読みと Presenter の生成関数の登録を行う。表示時はパラメーターを渡し、同じ型を重ねるときは登録済みの生成関数を使う。
- Main セッションはロードスコープの終了時に、各 Screen と Dialog のロードに対応する `Unload` を呼ぶ。表示中の Dialog はエンジンの破棄で解放する。通常動作中に個別に解放するときは `UnloadAsync` を待つ。
- 両マネージャーの `LoadAsync` は呼び出し側の Resolver を必須引数に取り、Presenter の生成と依存の注入を担当する。
- Unity でタイトル起動時の先読みと、同じメッセージダイアログを二枚重ねて上の一枚だけ閉じる動作を確認した。
