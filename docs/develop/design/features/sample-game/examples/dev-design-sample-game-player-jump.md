# クラス実例　ジャンプの成立から表示まで

SampleGame の Battle から、現在の状態と一度限りの再生を同時に扱う箇所を抜粋した。GameFramework が提供するのは `ActorViewModel`、`IActorPresenter`、`ActorView`、[アクションの再生](../../game-framework/dev-design-game-framework-actor-actions.md) などの基盤。以下の Player 用の Port とゲームルールは利用側で定義する。

## どの操作を誰に依頼するか

`UserInputGateway` がジャンプ入力を受けて、Application の `PlayerUseCase.Jump` を呼ぶ。操作対象は DomainService から、対象ごとの Port は Coordinator から取得する。

```csharp
public void Jump() {
    var playerId = _battleDomainService.PlayerId;
    if (playerId == null || !_playerActorCoordinator.TryGetPlayerViewPort(playerId, out var playerViewPort) ||
        !_playerActorCoordinator.TryGetPlayerViewModelPort(playerId, out var playerViewModelPort) ||
        !_battleDomainService.TryStartPlayerJump(out var speed)) {
        return;
    }

    playerViewModelPort.SetAirborne(true);
    playerViewPort.Jump(speed);
}
```

このゲームでは表示可能なプレイヤーを操作するため、両方の Port を取得してからゲーム状態を変更する。画面外でもシミュレーションを進めるゲームでは、View がなくても成立する処理を先に決める。後から参加する View に空中姿勢を反映するには、最新の状態があればよい。

## 成立を決めるクラス

`BattleDomainService.TryStartPlayerJump` は保持している PlayerModel に判定を依頼し、成立時の初速を返す。`PlayerModel` は成立した時点で接地を解除する。次のセンサー更新より先に入力を受けても同じ接地状態を二度使わない。

```csharp
public bool TryStartJump() {
    if (!IsGrounded) {
        return false;
    }

    IsGrounded = false;
    return true;
}
```

## 表示を復元する経路

`PlayerActorViewModel` が Application の書き込み口と、View が読むインターフェースを同じ値につなぐ。以下はクラス全体。

```csharp
public sealed class PlayerActorViewModel : ActorViewModel, BattleCharacterActorView.IViewModel, IPlayerActorViewModelPort {
    private readonly ObservableProperty<bool> _isAirborne = new(false);
    private readonly ObservableProperty<bool> _isBodyActive = new(false);

    /// <inheritdoc/>
    public IReadOnlyObservableProperty<bool> IsAirborne => _isAirborne;
    /// <inheritdoc/>
    public IReadOnlyObservableProperty<bool> IsBodyActive => _isBodyActive;

    /// <inheritdoc/>
    void IPlayerActorViewModelPort.SetBodyActive(bool active) => _isBodyActive.Value = active;

    /// <inheritdoc/>
    void IPlayerActorViewModelPort.SetAirborne(bool isAirborne) => _isAirborne.Value = isAirborne;
}
```

`BattleCharacterActorView.Bind` は前の購読を解放し、受け取ったスコープの配下に購読をまとめる。`SetAirborne` は通知された値を保持し、移動用 Controller が動作中ならその場で反映する。

```csharp
public void Bind(IViewModel viewModel, IScope scope) {
    ClearBinding();
    var bindingScope = new DisposableScope().RegisterTo(scope);
    _bindingScope = bindingScope;
    viewModel.IsAirborne.Subscribe(SetAirborne).RegisterTo(bindingScope);
    viewModel.IsBodyActive.Subscribe(SetBodyActive).RegisterTo(bindingScope);
}
```

## 一度だけ実行する経路

`PlayerActorPresenter` は `IPlayerActorViewPort` の実装として初速と再生を View に依頼する。View の再 Bind でこの操作は呼ばれない。

```csharp
public void Jump(float speed) {
    _view.SetVerticalVelocity(speed);
    _view.PlayJumpAsync();
}
```

`PlayJumpAsync` は `ActionHandle` を返す。ここでは再生の開始で指示が完了する。着地の判断には接触センサーと上昇状態を使うため、Clip が終了するまで UseCase を待たせる必要がない。

## 他のゲームへ適用するとき

例えば被弾なら、現在 HP はドメインが保持し、HP ゲージは ViewModel から復元する。被弾モーションは生成済みの View に一度だけ指示する。被弾直後に View を作り直したとき、HP が復元されてダメージや初速が二重に適用されないことを確認する。
