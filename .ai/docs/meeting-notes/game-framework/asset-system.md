# AssetSystem

## LPFramework の AssetManagement との比較

- 両方とも Loader と Storage を分け、Asset と Scene にそれぞれ Simple／LRU Storage を持つ。Scene の Addressables ロードは両方とも Additive。
- 比較時点では LPFramework が Loader に文字列キーを渡し、GameFramework は型付き Request を Loader まで渡していた。GameFramework には Resources と Editor の AssetDatabase 用 Loader がある。
- Asset のキャッシュは両方とも型とキーで区別する。LPFramework の `Unload(key)` は同じキーの全型を対象にし、GameFramework の `Unload<TAsset>` は型まで一致する項目を解放する。
- LPFramework の AssetStorage は `Get`／`CanLoad`／`UnloadAll` を公開する。GameFramework は `GetAsset`／`TryGet`／`Clear` を公開し、Asset のロード待機に呼び出し元のキャンセルを渡せる。
- LPFramework の SceneStorage は `LoadAsync` で `UniTask<Scene>` を返し、`ActivateAsync(key)` を Storage が提供する。GameFramework は `ISceneProcess` を返し、そのプロセスでロード完了の待機とアクティブ化を行う。解放は Storage が担当する。

## 決定事項

- Asset の Storage と Loader の入力をアドレスとアセット型に揃える。ミッションのサムネイルは `MissionThumbnailAssetRequest` がアドレスを組み立て、`UIAssetRepository` がそのアドレスを Storage に渡す。
- 用途別の Request は `IAssetRequest<TAsset>` を直接実装する。アドレスを包む汎用の `AssetRequest<TAsset>` 構造体は削除した。
- キャラクター Prefab とフィールドシーンの Request は、SampleGameEngine に置く。`SampleGameAssets` の実ファイルと Addressables の登録アドレスに揃える。
- ミッションのサムネイルは LRU で直近の参照を最大 8 件保持する。別のミッションにフォーカスすると、次のサムネイル取得を始める前に共通画像へ切り替える。
- サムネイルの取得要求は出撃ユースケースが組み立てて Repository に渡す。Presenter はフォーカスに対応する取得結果を画面に反映する。
