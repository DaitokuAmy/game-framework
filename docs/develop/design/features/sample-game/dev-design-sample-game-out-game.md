# OutGame の画面と操作

[SampleGame の実装ルール](../../../architecture/rules/sample-game/README.md) · [UI デザイン](../../../../art/direction/rules/sample-game/art-direction-sample-game-ui-design-guidelines.md) · [UI アセット](../../../../art/direction/features/sample-game/art-direction-sample-game-ui-assets.md)

出撃準備では、ミッション一覧のフォーカス、出撃先の確定、バトルへの遷移で状態の持ち主が変わる。画面を閉じた後も必要な情報を、個々のボタンの状態から復元しなくて済むようにする。

## ミッション選択をたどる

Presenter、UseCase、Repository の対応するコードは [クラス実例](examples/dev-design-sample-game-mission-selection.md) で続けて読める。

1. [OutGameSessionNode](../../../../../Assets/SampleGame/Scripts/Runtime/OutGame/Lifecycle/Node/OutGameSessionNode.cs) がセッションの依存を登録する。[SessionUseCase](../../../../../Assets/SampleGame/Scripts/Runtime/OutGame/Application/SessionUseCase.cs) が `LoadAsync` でマスターを読み、`Initialize` で `SortieDomainService` にミッションの準備を依頼する。
2. [SortieDomainService](../../../../../Assets/SampleGame/Scripts/Runtime/OutGame/DomainService/SortieDomainService.cs) が ID と名前を確認し、重複を除いたミッションをテーブル順に並べる。[ModelStore](../../../../../Assets/SampleGame/Scripts/Runtime/OutGame/DomainService/ModelStore/ModelStore.cs) が `IdModelStorage` で各ミッションを管理し、`SortieModel` が一覧と確定した選択を持つ。
3. SessionUseCase が表示名と初期位置を `ISortieViewModelPort` に設定する。[SortieViewModel](../../../../../Assets/SampleGame/Scripts/Runtime/OutGame/Presentation/ViewModel/SortieViewModel.cs) の同じインスタンスを、画面側は `ISortieMissionSelectViewModel` として読む。これで画面生成より先に一覧を用意できる。
4. [Presenter](../../../../../Assets/SampleGame/Scripts/Runtime/OutGame/Presentation/Presenter/SortieMissionSelectScreenPresenter.cs) が `Activate` で View を Bind し、二つの通知を [SortieUseCase](../../../../../Assets/SampleGame/Scripts/Runtime/OutGame/Application/SortieUseCase.cs) の別々の操作につなぐ。

| きっかけ | UseCase の処理 | 更新先 |
| --- | --- | --- |
| `FocusedIndexEvent` → `SelectMission` | 候補の説明を表示し、サムネイルを要求する | ViewModel のプレビュー。読み込み中に選択が変わったら古い結果を破棄する |
| `SelectedIndexEvent` → `ConfirmMission` | 一覧位置から ID を解決し、出撃先を確定して難易度選択へ進む | ドメインの選択、ViewModel の選択位置、Navigator |
| `ConfirmDeparture` | ミッション ID、選択した兵科の標準装備 ID、難易度を `SortiePlan` に固定して承認を待つ | 承認時に `IAppNavigator.TransitionToBattleAsync(plan)` で [Battle](dev-design-sample-game-battle.md) へ渡す |
| 戻る入力 → `Back` | 確認中なら確認を取り消し、それ以外は遷移中か確認して戻る | 確認処理または Navigator |

戻る入力は [UnityUserInputSource](../../../../../Assets/SampleGame/Scripts/Runtime/OutGame/Infrastructure/UnityUserInputSource.cs) から [UserInputGateway](../../../../../Assets/SampleGame/Scripts/Runtime/OutGame/Infrastructure/UserInputGateway.cs) が受ける。難易度選択の閉じるボタンは [Presenter](../../../../../Assets/SampleGame/Scripts/Runtime/OutGame/Presentation/Presenter/SortieDifficultySelectScreenPresenter.cs) が受ける。どちらも `SortieUseCase.Back` を呼ぶので、確認中の分岐を一か所に置ける。

## 画面を追加する手順

- Unity の参照、行の構築、フォーカスの見た目を UIScreen に実装する。表示値は読み取り用の ViewModel を Bind して反映する。ユーザー操作は意味の分かるイベントとして公開する。[ミッション選択の View](../../../../../Assets/SampleGame/Scripts/Runtime/OutGame/View/UI/SortieMissionSelectUIScreen.cs)
- Presenter で `ScreenAssetId` を指定し、View の入力を UseCase の操作に対応付ける。遷移可否の判断、追加データの取得、遷移先の決定は UseCase に置く。
- [ScreenNode](../../../../../Assets/SampleGame/Scripts/Runtime/Common/Lifecycle/ScreenNode.cs) に View と Presenter の型を指定する。共通処理がセッションの Resolver を渡し、画面のロード、開閉、解放を `UIScreenManager` に依頼する。UI の Tick は [MainSessionNode](../../../../../Assets/SampleGame/Scripts/Runtime/Main/Lifecycle/Node/MainSessionNode.cs) がまとめて登録する。
- 遷移先を増やすときは [ノード ID](../../../../../Assets/SampleGame/Scripts/Runtime/Common/Lifecycle/AppNavigator.NodeIds.cs)、[親子関係とルート](../../../../../Assets/SampleGame/Scripts/Runtime/Common/Lifecycle/SampleGameBootstrap.cs)、[アプリ側の契約](../../../../../Assets/SampleGame/Scripts/Runtime/Common/Application/IAppNavigator.OutGame.cs)、[遷移の実装](../../../../../Assets/SampleGame/Scripts/Runtime/Common/Lifecycle/AppNavigator.OutGame.cs) を合わせて確認する。

## 寿命の違いを確認する

画面を開くたびに Presenter の購読を有効期間のスコープへ登録する。一覧の行は表示中にも作り直せるため、View が行用のスコープを持ち、一覧の差し替え前と破棄時に解除する。サムネイルはセッションの UIAssetRepository が保持する。

確認時は、一覧が空のときの表示、候補を素早く切り替えたときの画像、確認ダイアログ中の戻る操作、画面を開き直した後に一度の決定で一度だけ遷移することを追う。
