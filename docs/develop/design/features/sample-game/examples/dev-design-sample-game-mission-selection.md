# クラス実例　一覧のプレビューと画面遷移

SampleGame の OutGame から、一覧のフォーカス、画像のロード、決定を別々に扱う実装を抜粋した。例えば装備選択で、カーソルを動かすだけで装備が確定したり、前の装備の画像が表示されたりする問題を防ぐときにも同じ考え方を使える。

## Presenter は操作を区別する

`SortieMissionSelectScreenPresenter` は GameFramework の `UIScreenPresenter<TScreen>` を継承する。画面の有効期間に合わせて、プレビューと決定をそれぞれの UseCase メソッドへつなぐ。

```csharp
protected override void Activate(IScope scope) {
    View.Bind(_viewModel, scope);
    View.FocusedIndexEvent
        .Subscribe(_sortieUseCase.SelectMission)
        .RegisterTo(scope);
    View.SelectedIndexEvent
        .Subscribe(_sortieUseCase.ConfirmMission)
        .RegisterTo(scope);
}
```

## UseCase は表示候補と確定結果を区別する

`SortieUseCase.SelectMission` は候補が変わると番号を進め、名前と説明を先に表示する。`_viewModelPort` は表示用の値を受け取る契約で、画面は Bind した ViewModel からその値を読む。

```csharp
public void SelectMission(int index) {
    var master = _domainService.GetMissionMasterAt(index);
    if (_previewMissionMaster == master) {
        return;
    }

    _previewMissionMaster = master;
    var version = ++_previewVersion;
    _viewModelPort.SetMissionPreview(master.Name, master.Description, null, isLoading: true);
    LoadMissionThumbnailAsync(master, version).Forget();
}
```

`SortieUseCase.LoadMissionThumbnailAsync` は開始時の番号と最新の番号が一致するときに画像を反映する。A → B → A と選び直しても、最初の A と最後の A を区別できる。

```csharp
private async UniTaskVoid LoadMissionThumbnailAsync(IBattleMissionMaster master, int version) {
    var request = new MissionThumbnailAssetRequest(master.ThumbnailAssetKey);
    var (isCanceled, thumbnail) = await _uiAssetRepository.LoadThumbnailAsync(request, default).SuppressCancellationThrow();
    if (!isCanceled && version == _previewVersion) {
        _viewModelPort.SetMissionPreview(master.Name, master.Description, thumbnail);
    }
}
```

`SortieUseCase.ConfirmMission` は決定操作で初めて一覧位置をミッション ID に変換して選択を確定する。画面のイベントを受けた後の処理順と遷移先をここから追える。

```csharp
public void ConfirmMission(int index) {
    if (_appNavigator.IsTransitioning) {
        return;
    }

    _domainService.SelectMission(_domainService.GetMissionMasterAt(index).Id);
    SelectMission(index);
    _viewModelPort.SetSelectedMissionIndex(index);
    _appNavigator.TransitionToSortieDifficultySelectAsync().Forget();
}
```

## Repository は素材の寿命を管理する

以下は `UIAssetRepository` のクラス全体。Request が画像のアドレスを解決し、セッションが所有する Repository が `LruAssetStorage` を使い回す。画面の有効期間が終わってもセッション内で同じ画像を再利用できる。

```csharp
public sealed class UIAssetRepository : IUIAssetRepository, IDisposable {
    /// <summary>保持するミッションサムネイルの最大数</summary>
    private const int ThumbnailCacheCapacity = 8;

    private readonly LruAssetStorage _storage = new(ThumbnailCacheCapacity, AssetUtility.CreateAssetLoaders());

    /// <inheritdoc/>
    void IDisposable.Dispose() {
        _storage.Dispose();
    }

    /// <inheritdoc/>
    UniTask<Texture2D> IUIAssetRepository.LoadThumbnailAsync(MissionThumbnailAssetRequest request, CancellationToken cancellationToken) {
        if (cancellationToken.IsCancellationRequested) {
            return UniTask.FromCanceled<Texture2D>(cancellationToken);
        }

        if (!request.IsValid) {
            return UniTask.FromResult<Texture2D>(null);
        }

        return _storage.LoadAsync<Texture2D>(request.Address, cancellationToken);
    }
}
```

キャッシュの 8 件は SampleGame の選択。導入先では同時表示数、画像の大きさ、再訪頻度を基に決める。画面を開き直したときの二重購読、遅れて届く画像、ロード途中でセッションを終了したときの解放を確認する。
