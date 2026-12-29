# SampleGame のアセットリスト

制作を始めるときに、種別ごとに未使用の4桁 ID をポータルのアセットリストに登録し、呼び名と制作内容を決める。制作原本と Unity の格納先に同じ ID を使い、成果物を追加したらリンクを更新する。同じモデルを使う外観差分は既存 ID のバリエーションとして記載する。モデル専用のテクスチャなど、一緒に制作・管理する素材は親の ID で追う。ミッション用サムネイルのように単体で参照する画像は、用途ごとの ID で登録する。

ここでの ID はキャラクター、敵機、武器、ミッション用サムネイルなどの種別ごとに管理する。ゲーム上の耐久・得点・武器性能や、そのマスター ID は [バトルの設定仕様](../../../../planning/specification/features/sample-game/planning-specification-sample-game-battle-settings.md) で確認する。

登録情報の正本は [アセット台帳](art-asset-management-sample-game-asset-registry.json)。ポータルの Workspace のアセットリストで閲覧・登録・編集する。成果物は制作原本や Unity 格納先のフォルダ・ファイルを、リポジトリからの相対パスで登録する。1 ID に複数の成果物を登録できる。

成果物は確認・受け渡しする単位で登録する。キャラクター、敵機、武器の3D制作データは ID 配下の `blender/`、Unity組み込み一式は Unity 側の ID フォルダを登録する。多視点画像がある場合は `turnaround/` を追加する。敵機のPrefabバリエーションなど同じ工程の内訳は成果物の補足に記載する。ミッション用サムネイルは、使用する画像ファイルごとにリンクを登録する。

状態は ID 単位で管理する。

| 状態 | 切り替えの目安 |
| --- | --- |
| 未着手 | ID と制作内容を登録した |
| 着手中 | 制作や組み込みを進めている |
| 組み込み完了 | 必要な成果物を Unity に組み込んだ |
| チェック完了 | 組み込んだ成果物の確認が済んだ |

差し戻しがあれば状態を戻す。状態は作業の結果に合わせて手動で更新する。

## 種別ごとの補足

- [キャラクター](art-asset-management-sample-game-characters.md)
- [敵機](art-asset-management-sample-game-enemies.md)
- [武器](art-asset-management-sample-game-weapons.md)
- [ミッション用サムネイル](art-asset-management-sample-game-mission-thumbnails.md)

ParticleSystem は、バトルで使う演出単位で登録する。台帳の4桁 ID は管理用で、既存 Prefab の命名に使う3桁 ID とは独立している。現行 Prefab を Unity の成果物として登録し、今後の作業は改修方針に記載する。
