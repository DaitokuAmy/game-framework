# Unity ファイル・フォルダ命名ガイドライン

## 適用範囲と基本

- Unity プロジェクトの `Assets/` と、自分たちが管理する Unity パッケージ内のファイル・フォルダを対象とする。
- 新しく作るフォルダ名は原則として PascalCase にする。Prefab、マテリアル、テクスチャなどのファイル名には、以下のアセット命名形式を使う。Unity、パッケージ、外部ツールが名前を指定する場合は、その名前に従う。
- 用途や所属機能が分かる名前にする。`new`、`copy`、`final` のような作業上の名前は、共有前に用途を表す名前に置き換える。
- 既存の機能やパッケージに名付け方がある場合は、近くにある同種のファイルに合わせる。外部から取り込んだアセットや生成ファイルの名前は、提供元や生成元の規則に従う。

## アセットのファイル名

```text
{アセット種別}_{ルートカテゴリキー}_{階層・対象・用途に応じた名前}.{拡張子}
```

- 各要素は小文字の英数字で書き、`_` で区切る。種別キーは拡張子から決めず、Unity 上での用途から決める。同じ `.png` でも、テクスチャなら `tex`、スプライトなら `spt` を使う。
- ルートカテゴリキーは、`ProjectAssets/` などのアセット管理ルート直下にあるカテゴリに対応させる。たとえば `Actor/` は `act` とする。使うキーと対応するフォルダはプロジェクト内で統一する。
- 末尾には、必要に応じて配下の分類、対象名・ID、用途を含める。`Prefabs/` のように種別キーから分かる階層名は省略できる。ID の桁数とゼロ埋めは対応するフォルダ名に揃える。

| Unity 上の種別 | 種別キー | 例 |
| --- | --- | --- |
| マテリアル | `mat` | `mat_ui_hoge.mat` |
| Prefab | `pfb` | `pfb_ui_hoge.prefab` |
| テクスチャ | `tex` | `tex_ps_hoge.tga` |
| AudioClip | `adc` | `adc_aud_se_battle_shot.wav` |
| スプライト | `spt` | `spt_ui_hoge.png` |
| Timeline | `tln` | `tln_cut_oneshot_field_enter_001.playable` |

### キャラクター Prefab の例

```text
ProjectAssets/
└── Actor/
    └── Character/
        └── 0001/
            └── Prefabs/
                └── pfb_act_chr0001_field.prefab
```

`pfb` は Prefab、`act` はルートカテゴリの `Actor/`、`chr0001` は `Character/0001/`、`field` はフィールド用であることを表す。

## ソースファイルと Unity の定義ファイル

| 対象 | 判断基準 | 例 |
| --- | --- | --- |
| C# スクリプト | 主となる型の名前とファイル名を揃える。特に `MonoBehaviour` と `ScriptableObject` は、Unity から参照する型と同じ名前にする。 | `InventoryPanel.cs`、`InventorySettings.cs` |
| テスト | 何を検証するか分かる名前の末尾に `Tests` を付ける。 | `InventorySerializationTests.cs` |
| シェーダー | パスやファイルの役割の付け方は [Unity シェーダーガイドライン](shader-guidelines.md) に従う。 | `Outline.shader`、`OutlineForwardPass.hlsl` |
| アセンブリ定義 | `.asmdef` のファイル名を定義内の `name` と揃える。Editor 用やテスト用の区分は、パッケージ内の既存アセンブリの命名規則に合わせる。 | `Company.Inventory.Editor.asmdef` |

## フォルダ名と配置

- アセット管理ルート、カテゴリ、分類、種別を表すフォルダは PascalCase を基本とする。例として `ProjectAssets/`、`Cutscene/`、`Oneshot/`、`Timelines/` を使う。
- ファイル名に含めるアセット識別子で関連アセットをまとめるフォルダは、識別子をそのままフォルダ名に使ってよい。たとえば `field_enter_001/` は小文字とアンダースコアを保ち、`0001/` のような数値 ID は桁数とゼロ埋めを保つ。
- `Editor`、`Resources`、`StreamingAssets`、`Plugins` などは Unity が特別に扱う。名前と配置で挙動が変わるため、その挙動が必要な場所に使う。`.asmdef` の配下で Editor 専用コードを置く場合は、フォルダ名に加えてアセンブリの対象プラットフォームも確認する。
- Unity パッケージでは、必要なものを `Runtime/`、`Editor/`、`Tests/Editor/`、`Tests/Runtime/`、`Samples~/`、`Documentation~/` に配置する。`package.json` や `~` を含むフォルダ名は Unity の規約どおりに記述する。

### 単数形と複数形

- アセット種別ごとにファイルをまとめるフォルダは、複数形にする。例として `Materials/`、`Prefabs/`、`Textures/`、`Sprites/`、`Timelines/` を使う。`Data/` もデータの集合を表す名前として、この扱いに含める。
- カテゴリや分類を表すフォルダは、単数形にする。例として `Actor/`、`Character/`、`UI/`、`Battle/`、`OutGame/` を使う。

### カットシーンの例

```text
ProjectAssets/
└── Cutscene/
    └── Oneshot/
        └── field_enter_001/
            └── Timelines/
                └── tln_cut_oneshot_field_enter_001.playable
```

`tln` は Timeline、`cut` はルートカテゴリの `Cutscene/`、`oneshot` は分類の `Oneshot/` を表す。`field_enter_001` はフォルダ名とファイル名で共有するアセット識別子とする。

## 改名・移動

- 大文字・小文字だけが異なる名前を同じフォルダで使わない。コードやシェーダーからパスで参照する場合は、実際のファイル名と大文字・小文字まで揃える。大小文字だけを変える改名が Git に反映されない場合は、一度別名を経由し、最終的な差分を確認する。
- Unity 管理下のアセットやフォルダを移動・改名する場合は、対応する `.meta` も一緒に移動・改名し、GUID を保つ。Unity の Project ウィンドウから移動・改名すると、対応する `.meta` も追従する。
- GUID が維持されていても、ファイル名やパスを文字列で参照している箇所は更新する。変更の種類に応じて `Resources.Load`、シェーダーの `#include`、パッケージのサンプルパス、ビルドスクリプトなどを確認する。

## 参考

- [Unity の特殊フォルダ](https://docs.unity3d.com/es/current/Manual/SpecialFolders.html)
- [Unity パッケージレイアウト](https://docs.unity3d.com/ja/current/Manual/cus-layout.html)
- [Unity のアセットインポートと .meta](https://docs.unity3d.com/ru/current/Manual/ImportingAssets.html)
