# NavigationSystem Overview

## 目的

`NavigationSystem` は、画面遷移を `SessionNode` / `ScreenNode` の階層で管理する仕組みです。

利用者は主に次の 3 つを定義します。

- どんな画面構造にするか
- どこからどこへ遷移できるか
- 各画面で何を読み込み、いつ解放するか

## まず押さえること

### Node の役割

- `SessionNode`
  - アプリの最上位や機能・シーン単位のまとまり
- `ScreenNode`
  - 実際の画面やダイアログ

典型的には次のような構造になります。

```text
SessionNode（最上位）
└─ SessionNode
   ├─ ScreenNode
   └─ ScreenNode
      └─ ScreenNode
```

### Lifecycle と Router は別物

- `Lifecycle`
  - Node の親子関係を定義する
- `Router`
  - 実際の遷移ルールを定義する

「どこに属する画面か」と「どこへ遷移できるか」は分けて考えるのが基本です。

## 基本的な使い方

### 1. Lifecycle を定義する

```csharp
var builder = NavigationEngineBuilder.Create()
    .SetRoot<AppSessionNode>(Id.Root, root => {
        root.AddSession<MainSessionNode>(Id.Main, session => {
            session.AddScreen<HomeScreenNode>(Id.Home)
                .AddScreen<SettingsScreenNode>(Id.Settings);
        });
    });
```

ここで定義するのは構造だけです。  
この時点では、まだ遷移ルールは決まりません。

### 2. 必要なら Router を定義する

```csharp
builder = builder.SetRouter(
    NavNodeTreeRouterBuilder.Create()
        .AddRoot(Id.Home, home => {
            home.Connect(Id.Settings);
        })
        .Build());
```

`Router` を作ると、`Back()` や遷移履歴を使った制御ができます。  
`Router` を使わない場合は、`TransitionTo(...)` を直接呼ぶ形が中心になります。

### 3. Engine を生成する

```csharp
var engine = builder.Build();
```

アプリ全体で使うコンテナがある場合は、親 Resolver を渡して構築できます。

```csharp
var engine = builder.Build(globalResolver);
```

## `NavigationEngine` の主な API


- `TransitionTo(nodeId, ...)` は固定ノードまたは動的ノードへ遷移します。遷移先を設定する場合は型付きのオーバーロードを使います。
- `Back(depth)` は、動的ノードの親または Router の経路をたどります。
- `Reset()` は現在の経路をルートから開き直します。
- `WarmUp(nodeId, level)` は先読みの保持ハンドルを返します。
- `Tick()` を毎フレーム呼び出します。

既存コードを移行する際は、Builder を `NavigationEngineBuilder`、毎フレームの呼び出しを `Tick()`、Router の設定を `SetRouter(router)` に変更してください。

## 自前の Node を作る

利用者が最も触るのは `SessionNode` / `ScreenNode` の実装です。
最初は「Root は全体」「Session はまとまり」「Screen は実画面」と分けて考えると分かりやすくなります。

### 最小構成の例

```csharp
public static class ScreenIds {
    public const int Root = 1;
    public const int MainSession = 100;
    public const int Home = 1000;
    public const int Settings = 1001;
}

public sealed class AppSessionNode : SessionNode {
}

public sealed class MainSessionNode : SessionNode {
}

public sealed class HomeScreenNode : ScreenNode {
}

public sealed class SettingsScreenNode : ScreenNode {
}
```

これを Lifecycle に登録します。

```csharp
var engine = NavigationEngineBuilder.Create()
    .SetRoot<AppSessionNode>(ScreenIds.Root, root => {
        root.AddSession<MainSessionNode>(ScreenIds.MainSession, session => {
            session.AddScreen<HomeScreenNode>(ScreenIds.Home)
                .AddScreen<SettingsScreenNode>(ScreenIds.Settings);
        });
    })
    .Build();
```

### `ScreenNode` の基本実装例

利用者が最もよく書くのは `ScreenNode` です。  
最初の 1 画面は次のような形で実装すると整理しやすくなります。

```csharp
public sealed class HomeScreenNode : ScreenNode {
    private HomeScreenView _view;

    protected override IEnumerator LoadRoutine(TransitionHandle<INavNode> handle, IScope scope) {
        _view = HomeScreenView.Create();
        _view.SetVisible(false);
        yield break;
    }

    protected override IEnumerator InitializeRoutine(TransitionHandle<INavNode> handle, IScope scope) {
        _view.Initialize();
        yield break;
    }

    protected override void Activate(TransitionHandle<INavNode> handle, IScope scope) {
        _view.OnClickSettings += OnClickSettings;
    }

    protected override void Deactivate(TransitionHandle<INavNode> handle, IScope scope) {
        _view.OnClickSettings -= OnClickSettings;
    }

    protected override IEnumerator OpenRoutine(TransitionHandle<INavNode> handle, IScope scope) {
        _view.SetVisible(true);
        yield return _view.PlayOpenAnimation();
    }

    protected override IEnumerator CloseRoutine(TransitionHandle<INavNode> handle, IScope scope) {
        yield return _view.PlayCloseAnimation();
        _view.SetVisible(false);
    }

    protected override void Unload(TransitionHandle<INavNode> handle, IScope scope) {
        _view.Dispose();
        _view = null;
    }

    private void OnClickSettings() {
        // 遷移用のサービスやナビゲータを呼ぶ
    }
}
```

この例では次の分担になっています。

- `LoadRoutine(...)`
  - View やアセットを用意する
- `InitializeRoutine(...)`
  - 用意したものを初期化する
- `Activate(...)`
  - イベント購読を開始する
- `Deactivate(...)`
  - イベント購読を解除する
- `OpenRoutine(...)` / `CloseRoutine(...)`
  - 表示演出を行う
- `Unload(...)`
  - `LoadRoutine(...)` で作ったものを解放する

### `SessionNode` の基本実装例

`SessionNode` には、そのセッション配下で共有したい前提を置きます。

```csharp
public sealed class MainSessionNode : SessionNode {
    private MainSessionContext _context;

    protected override IEnumerator LoadRoutine(TransitionHandle<INavNode> handle, IScope scope) {
        _context = new MainSessionContext();
        yield break;
    }

    protected override IEnumerator InitializeRoutine(TransitionHandle<INavNode> handle, IScope scope) {
        _context.Initialize();
        yield break;
    }

    protected override void Unload(TransitionHandle<INavNode> handle, IScope scope) {
        _context.Dispose();
        _context = null;
    }
}
```

複数の `ScreenNode` で共有する前提があるなら、`ScreenNode` ごとに重複実装せず `SessionNode` 側へ寄せると扱いやすくなります。

### 最上位 Session の基本実装例

`SetRoot` で最上位の `SessionNode` を一つ指定します。

```csharp
public sealed class AppSessionNode : SessionNode {
}
```

最上位 Session に固有の処理があれば、この派生クラスに追加します。

## 何をどこに書くべきか

### よく使うフック

- `LoadRoutine(...)`
  - アセット、Prefab、データなどの読み込み
- `InitializeRoutine(...)`
  - 読み込み後の初期化
- `Activate(...)`
  - 画面を使い始めるタイミングの処理
- `Deactivate(...)`
  - 画面を使い終えるタイミングの処理
- `Unload(...)`
  - `LoadRoutine(...)` で確保したものの解放
- `Release()`
  - `Standby(...)` で立ち上がった runtime context の解放

`ScreenNode` では、さらに次の表示演出用フックを使えます。

- `PreOpen(...)`
- `OpenRoutine(...)`
- `PostOpen(...)`
- `PreClose(...)`
- `CloseRoutine(...)`
- `PostClose(...)`

### 実装時の目安

- `LoadRoutine(...)`
  - その Node 自身で完結する読み込み
- `InitializeRoutine(...)`
  - 親 Node の構築結果に依存する初期化
- `Activate(...)`
  - 購読開始、入力受付開始、表示中だけ必要な処理
- `Deactivate(...)`
  - 購読解除、入力停止
- `Unload(...)`
  - 読み込んだリソースの解放

特に重要なのは、親 Node の構築に依存する処理を `LoadRoutine(...)` に書かないことです。  
そうした処理は `InitializeRoutine(...)` に寄せてください。

## runtime の寿命

### Node インスタンスは常駐する

Node 自体は `Build()` 時に生成され、`NavigationEngine` の寿命中は常駐します。

### runtime context は利用時に作られる

現在の設計では、runtime context は利用時に `Standby(...)` で立ち上がります。

- `Build()` しただけでは `Standby(...)` されない
- 遷移時や `WarmUp` 時に、必要な path が `Standby(...)` される
- 不要になった Node は `Release()` で runtime context が破棄される

このため、Node の寿命と、DI や注入済み依存の寿命は同じではありません。

## Session のサービス登録と解決

各 Session は `Standby(...)` 時にサービスを登録します。ScreenNode は最も近い Session の `Resolver` を借ります。動的 Screen も、通常遷移と WarmUp の両方で Session を解決の基準にします。Node の実装内では `Resolve<T>()` でサービスを取得できます。

VContainer がインストールされていない場合は、`Configure(IServiceRegistry)` で標準または独自コンテナに登録します。この構成の `Resolver` は `IServiceResolver` です。

```csharp
protected override void Configure(IServiceRegistry registry) {
    registry.Register(resolver => new InventoryPresenter(resolver.Resolve<InventoryService>()));
    registry.Register(_ => new InventoryService());
}
```

標準の `ServiceContainer` はファクトリを初回 `Resolve` 時に実行します。子で見つからないサービスは親に問い合わせ、親で生成したサービスは親が所有します。生成した `IDisposable` はコンテナが逆順に解放します。`RegisterInstance(instance)` は既存インスタンスを借用し、`ownsInstance: true` を指定すると所有権を引き受けます。

### コンテナの構築方法

`Build()` は最上位 Session にコンテナを作ります。`Build(globalResolver)` はアプリ側で管理する Resolver を親として使います。

- **VContainer がある場合**は、`Configure(IContainerBuilder)` で登録します。この構成の `Resolver` は `IObjectResolver` です。`Standby(...)` の前に `Inject(this)` が実行されます。
- **VContainer がない場合**は、`Configure(IServiceRegistry)` で登録します。この構成の `Resolver` は `IServiceResolver` です。独自の Session コンテナを使う場合は `SetSessionContainerFactory(...)` を設定します。ファクトリは親 Resolver と登録コールバックを受け取り、構築した Resolver と Navigation が破棄する所有対象を返します。

いずれの構成でも、Navigation は Session の子コンテナを `Release()` で解放し、外部 Resolver はアプリ側が所有します。

## 動的ノードと部分 Refresh

`RegisterDynamicNode<ShopScreenNode>(Id.Shop, Id.Main)` は、しばしば複数の画面から開くショップなどを登録します。第 2 引数は接続を許す固定ノードです。そのノード自身と配下から開けます。

`TransitionTo(Id.Shop)` は現在ノードの直下で同じショップを開き、`Back()` は開いた元に戻ります。固定起点や複数段の動的経路を指定する場合は `TransitionToPath(fixedNodeId, dynamicNodeIds)` を使います。Router には固定ノードを登録します。

`new NavigationTransitionOptions(refresh: true, refreshBaseNodeId: Id.Settings)` を渡すと、遷移先の経路を指定ノードから再構築します。起点を省略するとルートから再構築します。

## WarmUp

`WarmUp(id, NavNodeWarmUpLevel.Loaded)` は親経路を Standby にし、対象ノードをロードします。`Initialized` は対象の初期化まで実行します。遷移せずに完了を待つには `WarmUpAsync` を使用します。先読み中も `Tick()` を継続してください。

先読みを保持する間はハンドルを保存し、不要になったら `Dispose()` を呼びます。動的ノードの先読みは接続予定の Session に属します。その Session から離れると保持が解除されます。


## 自前の Node を実装するときの注意点

- `Lifecycle` と `Router` の責務を混ぜない
- `LoadRoutine(...)` に親依存の初期化を書かない
- 表示中だけ必要な購読やハンドラは `Activate(...)` / `Deactivate(...)` に寄せる
- `LoadRoutine(...)` で確保したものは `Unload(...)` で解放する
- `Configure(...)` には、その Session 配下で共有したい依存だけを置く
- Node ID は一箇所で管理する
- `NavigationEngine` をアプリ全体で直接散発的に触るより、用途別の窓口クラスを 1 つ用意したほうが扱いやすい

## どの Node を選ぶか

- アプリの最上位、大きな画面グループ、シーン単位のまとまり
  - `SessionNode`
- 実際の画面、ダイアログ、子画面
  - `ScreenNode`

シーン切り替えを伴うセッションには、`SceneSessionNode` や `AdditiveSceneSessionNode` も利用できます。

## まとめ

`NavigationSystem` は、「画面遷移」だけでなく「画面の所属構造」「ロード順序」「解放順序」をまとめて扱うための仕組みです。

利用時は次の考え方を基準にすると扱いやすくなります。

- 構造は `Lifecycle`
- 遷移ルールは `Router`
- 読み込みは `LoadRoutine(...)`
- 親依存の初期化は `InitializeRoutine(...)`
- 利用時の runtime 開始は `Standby(...)`
- 未使用化時の runtime 解放は `Release()`
