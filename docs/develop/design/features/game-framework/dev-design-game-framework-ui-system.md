# UISystem Overview

`UISystem` は、ゲーム内 UI を「読み込む」「更新する」「画面を切り替える」「ダイアログの結果を受け取る」ための package です。  
このドキュメントは、Package 導入者が最初に使い方を把握するための入口としてまとめています。

## UIScreenEngine と UIDialogEngine

画面と Dialog は `UIScreenEngine` と `UIDialogEngine` で管理します。アプリケーションがローダーと生成先の Transform を渡して Engine を生成し、不要になったら `Dispose()` します。既存の `UIView`、`UIScreen`、アニメーション付き View を利用できます。

| 型 | 担当 |
|---|---|
| `UIScreenEngine` | Presenter 型をキーとした Screen のロード、表示、非表示、解放 |
| `UIDialogEngine` | Dialog の先読み、表示順、入力制御、結果の返却 |
| `NavigationEngine` / `NavNode` | 画面遷移の経路と履歴、Session 単位の表示リソースの寿命 |

`IUIScreenPrefabLoader.LoadAsync` は Prefab を取得し、`Unload` は取得に成功した参照を一つ解放します。インスタンスは Engine が所有します。Presenter に必要な依存は生成ファクトリから渡します。VContainer を使う場合も、アプリケーション側でファクトリと Engine を組み立てます。

### 更新と非同期処理

アプリケーション側から各 Engine の `Tick(deltaTime)` と `LateTick(deltaTime)` を呼びます。Engine 内部の Host が、登録された View に更新を配信します。

ロードや表示の API は要求を登録して `UniTask` を返します。ローダーの完了確認、Presenter の初期化、View の表示・非表示は独自 Coroutine が Tick 内で進めます。完了通知の継続から同じ Engine に操作を要求しても、実行は次の Tick 以降です。Presenter の初期化ルーチンから Panel Presenter を登録するときは `AddPanelPresenter` を `yield return` します。自分の操作キューに新しい要求を積んで初期化ルーチン内で待つと、現在の操作が終わるまで次の要求を処理できません。

### Screen と Navigation の接続

SessionNode が Screen のロードと解放を所有できます。

```csharp
protected override IEnumerator LoadRoutine(TransitionHandle<INavNode> handle, IScope scope) {
    var load = _screenEngine.LoadAsync<TitleScreen, TitlePresenter>(
        () => new TitlePresenter(_model), scope.Token);
    yield return load.ToCoroutine();
}

protected override void Unload(TransitionHandle<INavNode> handle) {
    _screenEngine.UnloadAsync<TitlePresenter>().Forget();
}
```

対応する ScreenNode は `UIEngineScreenNode<TPresenter>` を継承し、画面固有の型として登録します。

```csharp
public sealed class TitleScreenNode : UIEngineScreenNode<TitlePresenter> {
}
```

`session.AddScreen<TitleScreenNode>(titleId)` で登録できます。親コンテナまたは Session に登録した UIScreenEngine は、基底クラスが Session の Resolver から取得します。

通常遷移、即時遷移、失敗時の復元で表示操作を待機します。同じ Session 内で画面を閉じた場合はロード済み Prefab を保持し、Session を離れると `UnloadAsync` が解放を予約します。

### Panel と Dialog

- `UIPanel` は Screen Prefab の配下に置きます。親 Presenter の初期化ルーチンから `AddPanelPresenter(panel, presenter)` で `UIPanelPresenter<TPanel>` を登録できます。親 Screen の非表示中は Panel Presenter が停止し、再表示時に選択されていた Panel が復帰します。
- `UIPanelContainer` には同じ Screen 内の Panel をキーと一緒に登録します。`ChangeAsync` と `HideCurrentAsync` は切り替えを Engine の Tick で実行します。Navigation の履歴には追加されません。
- `UIDialogPresenter<TScreen, TParameter, TResult>` を実装し、選択時に `Complete(result)` を呼びます。`UIDialogEngine.ShowAsync` は閉じて入力と描画順を更新した後、結果を返します。`PreloadAsync` したインスタンスは閉じても再利用され、`UnloadAsync` で解放されます。`CancelTop()` は最前面の Dialog の終了を要求します。

SampleGame では、`MainSessionNode` が `UI/Resident/Prefabs/Screen` のローディング、暗幕、フェーダー、通知をロードし、メッセージと選択ダイアログの Prefab を先読みします。表示を要求した Session の Resolver で Presenter を生成し、アプリ共通の `UIDialogManager` に表示を依頼します。


## フォーカスの表示

`FocusEffect` は、Unity の EventSystem が選択している項目に見た目を反映するための基底コンポーネントです。選択イベントを受け取る GameObject に付けます。有効化時に現在の選択状態を反映し、選択・選択解除・無効化に応じて `ApplyFocus(bool focused)` を呼びます。

`FocusIndicator` は、選択中だけ Inspector で指定した GameObject を表示します。SampleGame のメッセージ画面では、ボタンの下端のラインを割り当てています。色やマテリアルの切り替え、カーソルの移動などを追加する場合は、`FocusEffect` を継承して `ApplyFocus` を実装します。途中で無効化される演出は、`OnDisable` で終了処理を行い、基底の処理も呼び出します。

## `UIView` はいつ使うか

`UIView` は `UIScreen` ほど大きくない UI 部品を作るときに使います。  
たとえば、一覧アイテム、共通パネル、ステータス表示などです。

```csharp
using GameFramework.UISystem;

public sealed class RewardItemView : UIView
{
}
```

`UIView` 自体には画面切り替え機能はありません。  
開閉や遷移を持たせたいなら `UIScreen`、単なる部品なら `UIView` と考えると整理しやすいです。

## 動的にビューを増やしたいとき

動的生成した `UIView` を `UISystem` の管理下に入れたい場合は、普通の `Instantiate` だけでは足りません。  
`UIView` 側の `InstantiateView()` か `ManualInitialize()` を使って初期化してください。

```csharp
var itemView = InstantiateView(_template, _contentRoot);
```

これを通さないと、生成した View が Engine の Host に登録されず、初期化や更新が実行されません。

## 便利な補助機能

使い始めの段階では必須ではありませんが、次の機能も用意されています。

- `AnimatableUIScreen`
  - 開閉に `UIAnimationComponent` を使いたいとき
- `UIAnimationPlayer`
  - `IUIAnimation` を個別再生したいとき
- `UIViewPool<TView>`
  - view を使い回したいとき
- `RecyclableScrollList`
  - 仮想化されたスクロールリストを作りたいとき
- `SafeAreaPanel`
  - 端末の safe area に追従したいとき
- `TouchAnimation`
  - ボタン押下時の簡易アニメーションを付けたいとき

最初から全部を使う必要はありません。  
まずは `UIScreenEngine`、`UIPanelContainer`、`UIDialogEngine` の 3 つを軸に組み立てるのがおすすめです。
