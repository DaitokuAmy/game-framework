# Blender ツール

## 作業ファイルのコレクション

- `Source` に Tripo の取り込み元、加工前のモデル、ベイク元を置きます。メッシュの密度にかかわらず、参照・加工用のデータをまとめます。
- `Game Asset` に Unity に渡す完成メッシュを置きます。リグ付きの素材では、完成版の骨格もこのコレクションに置きます。

ベイク元となるハイポリは、工程で必要なときに用意します。

### リグ付きの Source を Game Asset に整理する

複製先では `mixamorig:` を外し、末尾の `_End` を `End` に変換します。対応する頂点グループも同じ名前にし、変換で名前が重複する場合は保存前に停止します。[素体のボーン名](../../docs/art/asset-management/features/sample-game/art-asset-management-sample-game-characters.md#素体のボーン名)

`prepare_skinned_game_asset.py` は、`Source` 配下の指定コレクションから、1つのメッシュと1つのアーマチュアを複製します。複製したメッシュのアーマチュアモディファイアを新しい骨格につなぎ、既存のウェイトを保持します。

```text
Game Asset
└── <入力モデル名>
    ├── geo_gp
    │   └── geo_body
    └── bone_gp
        └── rig_body
```

```powershell
$blender = 'C:/Program Files/Blender Foundation/Blender 5.3/blender.exe'
$folder = 'art-source/sample-game/character/0002/blender'
$source = Join-Path $folder 'mdl_act_chr_0002_00.blend'
$output = Join-Path $folder 'mdl_act_chr_0002_00_prepared.blend'

& $blender --background --factory-startup $source --python-exit-code 1 `
    --python 'tools/blender/prepare_skinned_game_asset.py' -- `
    --source-collection 'Tripo - Rigged Import' --replace-game-asset --output $output
```

出力先は新しい `.blend` を指定します。既存の `Game Asset` を置き換える場合は `--replace-game-asset` を指定すると、出力ファイル内で旧版を `Source` 配下に退避します。実行結果の JSON には、出力先、元コレクション、三角形数、骨数、頂点グループ数が含まれます。この処理はリトポ、ベイク、FBX 書き出しの前に、階層とウェイトを確認するために使えます。

## Unity 向け静的メッシュの FBX 書き出し

`export_unity_fbx.py` は、指定したコレクションのメッシュを結合し、Unity 向けに Y 上・−Z 前方で書き出します。軸変換をメッシュに焼き込むため、Unity のモデルには補正回転が入りません。ワールド原点が結合後のピボットになります。元の `.blend` は保存せず、マテリアルスロットとテクスチャ参照を維持します。

```text
<入力モデル名>
└── geo_gp
    └── geo_body
```

結合メッシュは `geo_body` に入ります。将来スキニング用の書き出しを追加する場合、骨格を格納する `bone_gp` は `geo_gp` と同じ階層に置けます。

### 実行例

リポジトリ直下から PowerShell で実行します。`$blender` は環境に合わせて変更してください。

```powershell
$blender = 'C:/Program Files/Blender Foundation/Blender 5.3/blender.exe'
$blend = 'art-source/sample-game/character/0002/blender/mdl_act_chr_0002_chest_01.blend'
$exporter = 'tools/blender/export_unity_fbx.py'

& $blender --background --factory-startup $blend --python-exit-code 1 --python $exporter
```

別のアセットでは `$blend` を変え、必要に応じて末尾の `--` に続けて引数を指定します。

| 引数 | 指定を省略したとき |
| --- | --- |
| `--collection <名前>` | `Game Asset` を使用。既存ファイルでは `Low - Game Mesh` に対応 |
| `--output <パス>` | 入力ファイルと同じ場所に同名の `.fbx` を書き出す |

出力先のフォルダは先に用意してください。同名の FBX は書き出しに成功した時点で置き換わります。

### AI や自動処理から実行する場合

1. 入力の `.blend` と、書き出すメッシュが入ったコレクションを確認します。通常は `Game Asset` を使います。
2. 出力先を事前に確認します。作業フォルダへ書き出す場合は既定の場所を使えます。
3. 終了コードと、標準出力の JSON 行を確認します。JSON には `output`、`collection`、`source_meshes`、`exported_meshes`、`triangles`、`material_slots` が含まれます。Blender のログも同じ標準出力に出ます。

適用範囲はプロップや防具などの静的メッシュです。骨格やアーマチュアモディファイアを含むコレクションの書き出しはエラーになります。リグ付きの素材は次のエクスポーターを使います。

## Unity 向けリグ付きメッシュの FBX 書き出し

`export_unity_skinned_fbx.py` は、準備済みの `Game Asset` からメッシュ、ウェイト、骨格、グループ階層を出力します。書き出しでは Blender の座標軸を保ちます。Unity の Model Import Settings で **Bake Axis Conversion** を有効にすると、ルートに補正回転を残さず取り込めます。

```powershell
$blender = 'C:/Program Files/Blender Foundation/Blender 5.3/blender.exe'
$blend = 'art-source/sample-game/character/0002/blender/mdl_act_chr_0002_00.blend'
$exporter = 'tools/blender/export_unity_skinned_fbx.py'

& $blender --background --factory-startup $blend --python-exit-code 1 --python $exporter
```

`--output` を省略すると同じ場所に同名の `.fbx` を作ります。元の `.blend` は保存しません。テクスチャの変換、Unity マテリアルの設定、アニメーションクリップの書き出しは別工程です。標準出力の JSON で三角形数、骨数、頂点グループ数を確認できます。

静的・リグ付き FBX のどちらもテクスチャを外部参照として書き出します。FBX 内のファイル参照を出力先からの相対パスに揃え、制作元のファイル情報はファイル名だけにします。制作で使う TGA は Blender の素材から外部ファイルとして参照しておきます。

## 左右に近い頂点を揃える

`align_symmetric_vertices.py` は、オブジェクトのローカル X=0 面を基準に、反転位置で互いに最も近い頂点だけをペアにします。面構成と UV を保ったまま、ペアの座標を左右対称に揃えます。結果は新しい `.blend` に保存します。

```powershell
$blender = 'C:/Program Files/Blender Foundation/Blender 5.3/blender.exe'
$folder = 'art-source/sample-game/character/0002/blender'
$source = Join-Path $folder 'mdl_act_chr_0002_00.blend'
$output = Join-Path $folder 'mdl_act_chr_0002_00_symmetry_test.blend'

& $blender --background --factory-startup $source --python-exit-code 1 `
    --python 'tools/blender/align_symmetric_vertices.py' -- `
    --object Body --max-distance 0.012 --max-z 1.24 --output $output
```

`--max-distance` は反転位置同士の許容距離です。`--max-z` は対象範囲の上端で、この例では頭と髪を外します。値はいずれもオブジェクトのローカル座標で指定し、出力先には存在しないファイル名を指定します。

## メッシュの異常を検知して局所修正する

1. `detect_mesh_defects.py` で開いた境界、3 面以上が共有する辺、面の向きの不整合を調べます。境界の位置・頂点番号と、境界から張り出した三角面の候補を JSON で出力します。候補の面は Blender で確認します。
2. 小さな境界穴だけを直す場合は、`patch_mesh_boundary.py` に検知結果の頂点番号を渡します。張り出した三角面を取り除く場合は、その面番号を `--remove-flap-face` で指定します。UV の継ぎ目をまたぐ場合は `--bridge-uv-seam` を指定すると、新しい面に近傍の UV を設定できます。異なるマテリアルをまたぐ場合や、パッチが周囲の面に逆らって折れる場合は処理を止めます。
3. 修正は入力の `.blend` に保存されます。Blender で見た目や関節の変形を確認し、検知スクリプトをもう一度実行して開いた境界がなくなったか確認します。

0002 の前髪を対象にした実行例です。頂点と面の番号は検知したファイルに対応するため、形状を編集した後は再検知してください。

```powershell
$blender = 'C:/Program Files/Blender Foundation/Blender 5.3/blender.exe'
$folder = 'art-source/sample-game/character/0002/blender'
$source = Join-Path $folder 'mdl_act_chr_0002_00.blend'

& $blender --background --factory-startup $source --python-exit-code 1 `
    --python 'tools/blender/detect_mesh_defects.py' -- --object geo_body

& $blender --background --factory-startup $source --python-exit-code 1 `
    --python 'tools/blender/patch_mesh_boundary.py' -- --object geo_body `
    --vertices 1950 1959 2006 2078 --remove-flap-face 4792
```

面の重なりや、ポーズ時だけ起こるウェイト由来の変形は、この境界パッチの対象外です。

### 範囲を指定して穴をまとめて修正する

`repair_mesh_boundaries.py` は指定したワールド座標の範囲で、閉じた境界の検知とパッチを繰り返します。出力には修正前後の境界数と、残った境界の頂点番号と保留理由が含まれます。次の例は 0002 の腰から膝裏までの背面を対象にします。結果を確認してから、同じコマンドに `--apply` を追加すると入力の .blend に保存します。

```powershell
& $blender --background --factory-startup $source --python-exit-code 1 `
    --python 'tools/blender/repair_mesh_boundaries.py' -- --object geo_body `
    --bounds -0.14 0 0.19 0.14 0.105 0.6 --bridge-uv-seam --allow-flaps
```

`--allow-flaps` は、境界に張り出した三角面を外す処理も試します。裂け目の両側にほぼ同じ位置の頂点がある場合は、`stitch_mesh_boundaries.py --object geo_body --distance 0.00085` を同じ Blender 起動形式で使えます。距離はメッシュのローカル座標で指定し、保存する場合は `--apply` を追加します。

### 閉じた表面が必要なメッシュを完全に塞ぐ

`close_mesh_surface.py --object geo_body` は、残ったすべての境界を塞ぎます。境界頂点だけで面を張れない場合は、内側に頂点を加え、周囲からウェイトと UV を補います。`--discard-open-fragments 6` を追加すると、6 面以下の独立した開いた破片を取り除きます。意図して開口を作ったメッシュでは、上の範囲指定による修正を使ってください。保存は `--apply` を追加したときに行います。
