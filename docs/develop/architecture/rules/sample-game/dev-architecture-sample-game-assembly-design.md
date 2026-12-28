# SampleGame のアセンブリ設計

[実装ルール](README.md) · [サフィックス別の配置と公開範囲](dev-architecture-sample-game-class-placement.md) · [GameFramework パッケージの構成](../dev-architecture-game-framework.md)

**機能でフォルダを分け、層でアセンブリを分ける。** 例えば、Battle と OutGame の `SessionUseCase` は名前空間が異なるが、どちらも `SampleGame.Application` に入る。`internal` が効く単位はこのアセンブリであり、機能ごとの名前空間にはアクセス制限がない。

## ファイルの所属を決める

[Runtime](../../../../../Assets/SampleGame/Scripts/Runtime) の [Common](../../../../../Assets/SampleGame/Scripts/Runtime/Common) に層ごとの `.asmdef` を置き、各機能の `.asmref` から同じ層の定義を参照する。`.asmref` はそのフォルダ以下のコードを既存のアセンブリに参加させる。別のアセンブリの型を使えるかは、所属先の `.asmdef` の `references` で決まる。

| Runtime 直下 | コードが所属する層 |
| --- | --- |
| Common | 下表の SampleGame 8 層。各 `.asmdef` と同じフォルダに共有実装を置く |
| Main | Lifecycle、Presentation |
| Game | Core、Domain、DomainService、Application、Infrastructure、Lifecycle |
| Introduction | Application、Lifecycle、Presentation、View |
| OutGame | Domain、DomainService、Application、Infrastructure、Lifecycle、Presentation、View |
| Battle | Domain、DomainService、Application、Infrastructure、Lifecycle、Presentation、View |

例えば [Battle/Presentation](../../../../../Assets/SampleGame/Scripts/Runtime/Battle/Presentation/SampleGame.Presentation.asmref) と [OutGame/Presentation](../../../../../Assets/SampleGame/Scripts/Runtime/OutGame/Presentation/SampleGame.Presentation.asmref) は同じ `SampleGame.Presentation` を参照する。新しい機能に層を追加するときは、必要なフォルダに対応する `.asmref` を置く。機能間の共有が必要になったら、その責務を持つ `Common/<層>` を候補にする。

## セッション間のサービス利用

- Battle と OutGame は Game の子、Game は Main の子になる。子セッションは自分と親のコンテナに登録されたサービスを利用できる。
- 子セッションは親のサービスやリポジトリの契約を使う。親が所有するモデルの取得や状態変更は、その親のサービスが担当する。
- 保存リポジトリのように Game が所有するサービスは、利用先が Battle と OutGame にまたがる場合も `Game/<層>` に定義し、Game のコンテナに登録する。Common は特定のセッションが所有しない定義や実装に使う。

## コンパイル時の参照

各行のアセンブリが直接参照するプロジェクト内の Runtime アセンブリを示す。`SampleGame.` の接頭辞を省略し、Unity と外部パッケージの参照は省いた。`Engine` は独立した `SampleGameEngine` を指す。

| 定義 | SampleGame 内の直接参照 | Engine | GameFramework | noEngineReferences |
| --- | --- | --- | --- | --- |
| [Core](../../../../../Assets/SampleGame/Scripts/Runtime/Common/Core/SampleGame.Core.asmdef) | なし | なし | NoEngine | true |
| [Domain](../../../../../Assets/SampleGame/Scripts/Runtime/Common/Domain/SampleGame.Domain.asmdef) | Core | なし | NoEngine | true |
| [DomainService](../../../../../Assets/SampleGame/Scripts/Runtime/Common/DomainService/SampleGame.DomainService.asmdef) | Core、Domain | なし | NoEngine | true |
| [Application](../../../../../Assets/SampleGame/Scripts/Runtime/Common/Application/SampleGame.Application.asmdef) | Core、DomainService | あり | NoEngine、本体 | false |
| [View](../../../../../Assets/SampleGame/Scripts/Runtime/Common/View/SampleGame.View.asmdef) | なし | あり | NoEngine、本体 | false |
| [Presentation](../../../../../Assets/SampleGame/Scripts/Runtime/Common/Presentation/SampleGame.Presentation.asmdef) | Core、Application、View | あり | NoEngine、本体 | false |
| [Infrastructure](../../../../../Assets/SampleGame/Scripts/Runtime/Common/Infrastructure/SampleGame.Infrastructure.asmdef) | Core、Application | あり | NoEngine、本体 | false |
| [Lifecycle](../../../../../Assets/SampleGame/Scripts/Runtime/Common/Lifecycle/SampleGame.Lifecycle.asmdef) | Core、Domain、DomainService、Application、Infrastructure、Presentation、View | あり | NoEngine、本体 | false |
| [SampleGameEngine](../../../../../Assets/SampleGameEngine/Scripts/Runtime/SampleGameEngine.asmdef) | なし | 自身 | NoEngine、本体 | false |

- **Core、Domain、DomainService** は Unity のエンジン参照を持たない。接触の検出は Infrastructure に置き、観測した事実をゲーム側が扱える値にして渡す。
- **Application** は DomainService の操作を呼ぶ。`PlayerModel` を直接参照する経路はない。Unity 型や SampleGameEngine の型を使える箇所でも、表示の操作は Port、アセットの取得は Repository の契約で表す。
- **View は Core を含む他の `SampleGame.*` アセンブリに依存しない。** 表示に必要な型や Bind 用の契約を View 側で定義する。Core の enum やマスターを View の引数、イベント、Prefab の設定に使わず、Presenter や ViewModel で表示用の値と対応付ける。
- **Presentation** は View と Application の両方を参照し、入力と表示をつなぐ。例えば [兵科選択の Presenter](../../../../../Assets/SampleGame/Scripts/Runtime/OutGame/Presentation/Presenter/SortieRoleSelectScreenPresenter.cs) は View の `SortieRoleKey` を Core の `SortieRole` に変換し、[兵科情報の Presenter](../../../../../Assets/SampleGame/Scripts/Runtime/OutGame/Presentation/Presenter/SortieRoleInformationScreenPresenter.cs) は逆方向に変換する。Infrastructure と Presentation の間に直接参照はない。
- **SampleGameEngine** は `SampleGame.*` から独立し、Prefab やアセットに結び付く表示実装を持つ。Battle に View フォルダがないのは、キャラクターやステージの ActorView が [Engine の Actor](../../../../../Assets/SampleGameEngine/Scripts/Runtime/Actor) にあるため。ゲームのルールやセッション進行は SampleGame に置く。
- **Lifecycle** は各層の具象型を知り、生成・登録・解放を組み立てる。例えば [BattleSessionNode.Configure](../../../../../Assets/SampleGame/Scripts/Runtime/Battle/Lifecycle/Node/BattleSessionNode.cs) が `IActorAssetRepository` に `ActorAssetRepository` を登録する。利用する UseCase は Application の契約に依存する。

## Lifecycle への内部公開

[DomainService](../../../../../Assets/SampleGame/Scripts/Runtime/Common/DomainService/AssemblyInfo.cs)、[Application](../../../../../Assets/SampleGame/Scripts/Runtime/Common/Application/AssemblyInfo.cs)、[Infrastructure](../../../../../Assets/SampleGame/Scripts/Runtime/Common/Infrastructure/AssemblyInfo.cs)、[Presentation](../../../../../Assets/SampleGame/Scripts/Runtime/Common/Presentation/AssemblyInfo.cs) は、それぞれの `AssemblyInfo.cs` で `InternalsVisibleTo("SampleGame.Lifecycle")` を指定する。Lifecycle は、これら4つのアセンブリのすべての `internal` 型とメンバーにアクセスできる。Lifecycle はこのアクセスを依存関係の組み立てとライフサイクル管理に使う。

| 型・メンバー | 公開範囲 | 理由 |
| --- | --- | --- |
| [PlayerModel](../../../../../Assets/SampleGame/Scripts/Runtime/Battle/Domain/PlayerModel.cs) | public | 別アセンブリの DomainService が生成・操作する |
| [ModelStore](../../../../../Assets/SampleGame/Scripts/Runtime/Battle/DomainService/ModelStore/ModelStore.cs) | internal。操作は public | ストアの型を参照できる範囲で生成・取得・解放を提供する。Lifecycle は DI に登録する |
| [BattleDomainService](../../../../../Assets/SampleGame/Scripts/Runtime/Battle/DomainService/BattleDomainService.cs) | public。コンストラクタは internal | Application に操作を公開し、コンストラクタで受け取る ModelStore を公開 API に出さない |

OutGame の `SortieDomainService` と `ModelStore` も同じ関係にある。Node から Store を操作すると、モデルの生成順や状態変更のルールが Lifecycle に広がる。Node は UseCase に処理を依頼し、UseCase は DomainService を通す。

## 参照を増やす前に

1. 追加する型を直接使う側を列挙する。`new`、継承、DI 登録、ジェネリック引数、公開シグネチャも含める。
2. フォルダから親へたどって `.asmdef` または `.asmref` の所属を確認し、上表で参照方向を調べる。
3. 参照できない場合は、呼び出し側に必要な契約を置けるか検討する。例えば View が Presenter を呼びたくなったら、View が操作イベントを公開して Presenter が購読できる。
4. アセンブリの参照や `InternalsVisibleTo` を変更する場合は、対象の型以外にも広がるアクセス範囲と循環参照の有無を確認し、上表や内部公開の説明を更新する。
