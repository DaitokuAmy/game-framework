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

編集用の `.blend` と関連する素材は `blender/`、多視点画像は `turnaround/`、個別のモデル書き出しは `models/`、画像素材は `textures/` にまとめる。Unity 側の成果物に対応するモデル書き出しは、Unity のモデルと同じファイル名で追えるようにする。
