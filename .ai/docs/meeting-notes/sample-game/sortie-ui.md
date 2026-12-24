# SampleGame の出撃 UI 議事録

## 出撃準備のモデル

- Life の機能別 ModelStore に合わせ、OutGame の ModelStore は出撃準備のモデルを型付きプロパティで持つ。SortieModel が選択済みの MissionModel を参照し、ドメインサービスが決定と解除を行う。
- カーソル位置や詳細プレビューは表示状態として扱う。ViewModel と更新用 Port の導入時は、画面を戻った場合の復元と、OutGame から Battle に渡す出撃情報の境界を決める。

### ミッション選択の設計案

- Repository を呼び出すのはユースケース。マスターやサムネイルの取得を待ち、取得したデータを次の処理へ渡す。
- ModelStore はミッション ID を受け取り、モデルの生成・取得・解放を担当する。ドメインサービスがマスターとモデルをつなぎ、生成後に `MissionModel.Setup(master)` を呼ぶ。決定時は MissionModel を SortieModel に設定する。ドメインサービスの操作は同期処理を基本とする。
- Application アセンブリは Domain を参照しない。ユースケースはミッション ID で選択を依頼し、公開されたマスター契約にあるキーでサムネイルを取得する。ドメインモデルの取得と更新はドメインサービスが担当する。
- 出撃準備の状態はドメインモデル、画面の表示状態は ViewModel が所有する。ユースケースとドメインサービスは依存先の参照を保持し、それぞれの状態の取得・更新を調整する。
- ユースケースは ViewModel Port に表示状態を渡す。Presenter がバインドし、View は読み取り専用の ViewModel を購読して表示へ反映する。

| 型 | 責務 |
| --- | --- |
| `OutGameSessionNode` | 出撃準備で使う Store、サービス、ユースケース、ViewModel を OutGame のスコープに登録する。 |
| `OutGame.Application.InitializeUseCase` | `LoadRoutine` でマスターを読み込み、`InitializeRoutine` でドメインサービスにミッションモデルの同期初期化を依頼する。 |
| `SortieUseCase` | 出撃準備の操作を進める。Repository からサムネイルを取得し、ドメイン操作を依頼して結果を ViewModel Port に渡す。 |
| `IMasterRepository` / `IUIAssetRepository` | ミッションマスターとサムネイルの取得を提供する。 |
| `SortieDomainService`（案） | 受け取ったマスターで MissionModel を用意し、決定時に SortieModel を同期的に更新する。 |
| `ModelStore` | 出撃準備の SortieModel と、ミッション ID ごとの MissionModel を OutGame の寿命で管理する。 |
| `MissionModel`（案） | `IBattleMissionMaster` を保持し、`Master` として公開する。 |
| `SortieModel` | 選択可能なミッション一覧を持ち、その一覧から ID で `SelectedMission` を切り替える。 |
| `ISortieViewModelPort`（案） | 出撃準備のユースケースから表示状態を更新する窓口。ミッション一覧、詳細、サムネイルの更新もここに含める。 |
| `SortieViewModel`（案） | Presentation で出撃準備の表示状態を保持する。`ISortieViewModelPort` を実装し、各画面に購読用の読み取り専用インターフェースを公開する。 |
| `ISortieMissionSelectViewModel`（案） | ミッション選択画面が購読する表示状態を読み取り専用で公開する。 |
| `SortieMissionSelectScreenPresenter` | ViewModel を View にバインドし、フォーカスや決定の操作をユースケースへ渡す。 |
| `SortieMissionSelectUIScreen` | バインドされた状態を描画し、ユーザー操作を通知する。 |

### ViewModel の公開面

- `ISortieViewModelPort` は Application に置き、ユースケースが表示状態を更新するために使う。
- `ISortieMissionSelectViewModel` は `OutGame/View/Interface/ISortieMissionSelectViewModel.cs` に置き、ミッション選択画面が必要とする一覧・詳細・サムネイルを読み取り専用で公開する。Life のタイトル画面にある `IAssetDeliverySettingsViewModel` と同じ役割を持つ。
- Presentation の `SortieViewModel` が両方を実装する。OutGame の DI で同じインスタンスを共有し、Presenter が `ISortieMissionSelectViewModel` を画面へ渡す。画面の購読はバインド時のスコープで解除する。
