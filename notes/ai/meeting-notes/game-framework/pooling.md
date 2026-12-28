# Pooling

## LPFramework との比較

- 両方の `ObjectPool` に、生成・取得・返却・破棄のコールバック、事前生成、保持上限、プールの無効化がある。
- LPFramework の `ObjectPool` は貸し出し中の要素を追跡する。貸し出し数の取得、貸し出した要素かどうかの判定、貸し出し中も含むクリアができる。GameFramework の `ObjectPool` は返却済みの要素を管理する。
- LPFramework の `KeyedObjectPool` は要素から所属プールを検索して返却できる。検索は各プールを走査する。GameFramework では返却時にキーを渡す。
- LPFramework の `TemplateObjectPool` は Unity のテンプレートから生成し、表示・非表示と返却を扱う。GameFramework では、UI 用に `UIViewPool` がある。用途が重なる部分は、導入する場合に寿命と返却の契約を比較する。

## モデル Storage との関係

- モデル Storage は、プールを指定したモデルの返却先を登録時に保持する。そのため、要素からプールを検索する機能は必要ない。プール側で貸し出し中のリソースも破棄する機能を採る場合は、Storage が先にモデルを解放する順序を確認する。

## 統合結果

- `ObjectPool` は貸し出し中の要素を参照で追跡する。`Clear()` は返却済みの要素だけを破棄し、`Clear(clearActive: true)` と `Dispose()` は貸し出し中の要素も破棄する。
- `KeyedObjectPool` は、キーを指定する返却と、要素から所属プールを特定する返却の両方を提供する。所有している子プールは `Dispose()` でまとめて解放する。
- Unity テンプレートを使う `TemplateObjectPool` を追加した。テンプレートは呼び出し側が所有し、プールが破棄するのは生成したインスタンスのみ。
