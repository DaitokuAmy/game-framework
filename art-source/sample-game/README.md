# SampleGame の制作原本

[アセットリスト](../../docs/art/asset-management/features/sample-game/art-asset-management-sample-game-asset-list.md) で制作 ID と対象を確認し、種別と ID に対応するフォルダに追加する。

| 配置 | 内容 |
| --- | --- |
| `concept-art/` | 世界観や見せ方を伝える参照画像 |
| `character/{id}/` | キャラクターの編集用 Blender ファイルと多視点画像 |
| `enemy/{id}/` と `weapon/{id}/` | 敵機と武器の制作原本 |
| `prop/{id}/` | 個別のプロップの制作原本 |
| `environment/prop/{id}/` | Unity 側で同じ ID にまとまる環境小物の制作原本 |
| `ui/{purpose}/` | 用途別の UI 素材の原本 |

キャラクター、敵機、武器、プロップ、環境小物の3D制作データは、ID 配下の `blender/` にまとめる。編集用の `.blend`、書き出した FBX、モデルが参照する外部 TGA を同じ制作フォルダに置く。FBX のみがある場合も同じ配置を使う。Unity 側に対応する FBX は同じファイル名で追えるようにする。

素材固有の多視点画像は ID 配下の `turnaround/` に置く。用途別の UI 画像は `ui/{purpose}/textures/` にまとめる。各フォルダは対応する成果物がある場合に作る。

四面図は正面・右側面・背面・左側面の順に、1 視点につき 1 枚の PNG で保存する。名前は素材名に `-01-front`、`-02-right`、`-03-back`、`-04-left` を付ける。本体の例は `base-body-01-front.png`。同じ素材の 4 枚はキャンバスの寸法と被写体の縮尺を揃える。
