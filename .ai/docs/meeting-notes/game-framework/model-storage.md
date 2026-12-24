# モデルの管理

## GameFramework と Life の比較

- 変更前の GameFramework では、指定 ID と自動採番それぞれで別のモデル基底クラスを継承し、モデル側が Storage と削除時のスコープを持っていた。自動採番の一覧は取得ごとに配列を作っていた。
- Life の `IdModelStorage<TBaseModel>` は、実行時 ID の採番、生成、一覧、検索を提供する。有効なモデルだけを一覧と辞書に保持し、具体型ごとのプールを所有する。これは Life の共通 DomainService にある実装で、プールに LPFramework を使っている。

## 決定事項

- モデルは `IIdModel<TKey>` の `Id` と `SetId` を実装する。指定 ID では `IdModelStorage<TKey, TModel>`、自動採番では `AutoIdModelStorage<TModel>` が、生成・登録・削除と有効なモデル一覧を担当する。
- 通常は Storage がモデルを生成し、解放時に `IDisposable` を実装しているモデルを破棄する。プールを使うときは生成時に渡し、Storage は削除時に同じプールへ返す。プールの寿命と再利用時の初期化はプールの所有者が管理する。
- 単体モデルはセクションの ModelStore が直接持つ。旧モデル基底クラスと単体モデル用 Storage は削除した。旧モデルでスコープを持っていた利用側は、自分のモデルの `Dispose` やプールの返却コールバックで解放する。
