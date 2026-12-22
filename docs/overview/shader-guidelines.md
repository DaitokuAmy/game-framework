# Unity シェーダーガイドライン

## 適用範囲

- Unity のコードベースのシェーダー（`.shader`、`.hlsl`）を対象とする。
- 改行コードとインデントはリポジトリの `.editorconfig` に従う。書式指定がなければ、インデントはスペース4つとする。
- 既存コードの編集は周辺の書式を保ち、今回の変更と無関係な整形差分を避ける。

## ShaderLab と HLSL の構成

- `.shader` に `Properties`、`SubShader`、`Pass`、タグ、描画ステートを記述する。頂点・フラグメント処理は HLSL で実装し、新規のパスは原則として `HLSLPROGRAM` / `ENDHLSL` を使う。
- 各パスの `#pragma` は、そのパスで使うエントリーポイントと機能が追えるようにまとめる。
- 対象プロジェクトの Unity とレンダーパイプラインのバージョンを確認し、そのバージョンに付属する標準シェーダーのうち、用途が近いものを参考にする。既存のパス構成とライブラリ関数を活用し、必要な処理を追加する。座標変換やテクスチャの宣言・サンプリングには、対象パイプラインが提供するヘルパーやマクロを優先する。

### ファイルを分ける基準

どのパスから使うか、どの変更で一緒に編集するかを基準に分ける。

| 配置先 | 判断基準 |
| --- | --- |
| `.shader` 内 | 単一パスで処理が短く、描画設定から頂点・フラグメント処理まで続けて読める場合は、パス内に置く。 |
| `～Input.hlsl` | 複数のパスが同じマテリアル定数、テクスチャ、サンプラーを参照する場合に分ける。SRP Batcher 互換のために `UnityPerMaterial` を宣言する場合は、ここで共通化する。 |
| `～Pass.hlsl` | パス固有のエントリーポイントと補助関数をまとめて読めるようにする場合に分ける。`.shader` にはそのパスのタグ、描画ステート、`#pragma` を置く。例として `OutlineForwardPass.hlsl` を使う。 |
| `Includes/` の共通 `.hlsl` | 複数のパスやシェーダーで結果を揃える必要がある処理をまとめる。たとえば頂点変形は `OutlineDeformation.hlsl` のように、ファイル名で役割を示す。 |

たとえば、短い Unlit の1パスは `.shader` にまとめる。影パスを追加して両方で同じアルファクリップを使う場合は、マテリアル宣言を `～Input.hlsl` に置き、クリップ判定を共通化する。パス固有の実装を独立して読むほうが分かりやすくなった時点で、`～Pass.hlsl` に分ける。

## 命名

| 対象 | ルール | 例 |
| --- | --- | --- |
| ファイル名 | PascalCase で役割を表す | `Outline.shader`、`OutlineInput.hlsl`、`OutlineForwardPass.hlsl` |
| 構造体 | PascalCase。頂点入力と頂点からフラグメントへの受け渡しには、それぞれ `Attributes` と `Varyings` を使う | `Attributes`、`Varyings` |
| HLSL 関数 | PascalCase。パスの入口はパス名とステージが分かる名前にする | `InitializeInputData`、`OutlinePassVertex`、`OutlinePassFragment` |
| ローカル変数・引数・構造体メンバー | lowerCamelCase | `input`、`output`、`baseColor`、`alpha`、`uv` |
| マテリアルプロパティ | 先頭に `_` を付けた PascalCase。ShaderLab と HLSL で名前を揃える | `_BaseMap`、`_BaseColor`、`_Cutoff` |
| 自作マクロ・キーワード | 大文字のスネークケース。共有範囲の広い名前にはパッケージ固有の接頭辞を付ける | `MY_PACKAGE_OUTLINE_INCLUDED`、`_MY_PACKAGE_OUTLINE_ON` |

- 座標空間を持つ位置・法線・方向には接尾辞を付ける。オブジェクト空間は `OS`、ワールド空間は `WS`、ビュー空間は `VS`、クリップ空間は `CS`、タンジェント空間は `TS` とする。例として `positionOS`、`positionCS`、`normalWS`、`viewDirWS`、`normalTS` を使う。
- UV は単一なら `uv`、異なる用途の UV を同時に扱うなら `baseUV` や `lightmapUV` のように用途を表す。
- シェーダー名、プロパティの識別子と型、キーワード、パス名の変更前には、既存マテリアル、C#、他のシェーダーからの参照を確認する。既存アセットに影響する場合は移行方法を明記する。

## インクルードガード

- `#include` される自作の `.hlsl` は、原則としてファイル全体を `#ifndef` / `#define` / `#endif` で囲む。
- ガード名は `<パッケージ接頭辞>_<ファイル名>_INCLUDED` とする。同名ファイルがある場合は用途やディレクトリ名を含めて一意にする。末尾の `#endif` には対応するガード名をコメントで記載する。
- 依存する `#include` はガードの内側の先頭に置く。依存先を明示し、パスには `/` を使ってファイル名の大文字・小文字も実際のパスに揃える。

```hlsl
#ifndef MY_PACKAGE_OUTLINE_INPUT_INCLUDED
#define MY_PACKAGE_OUTLINE_INPUT_INCLUDED

//--------------------------------
// 頂点入力
//--------------------------------
struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
    float2 uv : TEXCOORD0;
};

#endif // MY_PACKAGE_OUTLINE_INPUT_INCLUDED
```

## コメント・改行・空行

- 頂点処理やマテリアル入力など、コードのまとまりに見出しを付ける場合は上の例の3行形式を使う。見出しの前に別のコードがある場合は空行を1行入れ、見出しと対象コードの間には空行を入れない。
- 短い補足は `// 説明` の形式で、対象の直前に書く。座標変換の前提や、標準実装から変えた理由など、コードだけでは追いにくい情報を残す。
- ShaderLab のブロック、HLSL の関数・構造体・制御ブロックでは、開き波括弧と閉じ波括弧をそれぞれ独立した行に置き、内側を1段インデントする。
- 宣言と文は原則1行に1つ書く。引数が長い場合はカンマの後で改行し、継続行を1段下げる。二項演算子の前後と、カンマやセマンティクスの `:` の直後にスペースを入れる。セマンティクスの `:` の直前にもスペースを入れる。
- トップレベルの関数・構造体・パスの間、およびインクルード群・宣言群・処理群の境目には空行を1行入れる。同じ宣言群のメンバー間や波括弧のすぐ内側には空行を入れない。連続する空行は1行にする。

## 数値型の精度

| 型 | 使い分け |
| --- | --- |
| `float` | 頂点・ワールド・クリップ座標、座標変換、UV とその計算、深度など、精度の影響が出やすい値に使う。UV を頂点からフラグメントへ渡す場合も `float2` を基本とする。 |
| `half` | 色、マスク、正規化済みの方向など、値域が限られ、低い精度で十分と確認できる処理に使う。HDR や積算などで値域や精度が不足する場合は `float` を使う。 |
| `fixed` | 既存の Built-in Render Pipeline 向けコードを保守する場合に限り、周辺の型に合わせて使う。新規の HLSL では `float` と `half` を使う。 |

- `half` の実際の精度はプラットフォームや Unity の精度設定で変わる。既存の `float` を `half` に変える場合は、対象機でちらつき、バンディング、UV のずれなどが出ないか確認する。

## 変数宣言とデータの受け渡し

- 自作 HLSL のグローバル変数や定数バッファーのメンバーには、原則として `uniform` を明記しない。宣言位置とバッファー名でデータの所属を示す。既存コードで使用している場合は、今回の変更に必要な範囲で扱う。
- マテリアルごとの値は `～Input.hlsl` があればそこにまとめる。SRP Batcher 互換を維持する場合は、マテリアルの定数を `UnityPerMaterial` に置き、パスやキーワードの切り替えでレイアウトを変えない。テクスチャとサンプラーはバッファーの外で宣言する。
- C# からグローバルに設定する値は、設定元と更新タイミングを追えるようにし、同名のマテリアルプロパティを重ねない。Unity やレンダーパイプラインが宣言する変数は標準のインクルードから参照する。
- シェーダー内部で固定の値には必要に応じて `const` を使う。関数引数は入力を既定とし、呼び出し元に値を書き戻すときに `out`、受け取った値を更新するときに `inout` を明記する。

## シェーダーバリアント

- キーワードを追加する前に、値の差し替えや実行時の分岐で表現できるかを検討する。バリアントを増やす場合は、必要なパスとステージだけに宣言を置く。排他的なモードは1つのキーワード集合で表現し、不要な組み合わせを作らない。
- ビルドに含まれるマテリアルの設定から必要な組み合わせが分かる機能には、原則として `shader_feature_local` を使う。実行時に切り替え、ビルド時のマテリアルだけでは必要な組み合わせを拾えない場合は、`multi_compile_local` またはプロジェクトで採用済みのバリアント保持方法を使う。
- 自作キーワードはローカルを基本とし、複数のシェーダーをまとめて切り替える仕様がある場合にグローバルキーワードを使う。Unity 標準パス由来のキーワードは、対象パイプラインでの用途を確認してから変更する。
- 実行時に切り替えるキーワードを追加・変更した場合は、Player ビルドでも必要な組み合わせがストリッピングで失われず、意図した見た目になることを確認する。

## 描画と互換性の確認

- 頂点変形やアルファクリップを変更した場合は、対象シェーダーの影・深度などの関連パスにも反映が必要か確認する。`Blend`、`ZWrite`、`Cull`、描画順を変更した場合は意図を記録する。
- 対象レンダーパイプラインでコンパイルし、既存マテリアルで見た目を確認する。D3D や Metal など複数のグラフィックス API をサポートする場合は、検証した API と未検証の API を記録する。

## 参考

- [Unity URP の Unlit.shader](https://github.com/Unity-Technologies/Graphics/blob/master/Packages/com.unity.render-pipelines.universal/Shaders/Unlit.shader)
- [Unity URP の UnlitForwardPass.hlsl](https://github.com/Unity-Technologies/Graphics/blob/master/Packages/com.unity.render-pipelines.universal/Shaders/UnlitForwardPass.hlsl)
- [Unity URP の LitInput.hlsl](https://github.com/Unity-Technologies/Graphics/blob/master/Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl)
- [Unity のシェーダーキーワード宣言](https://docs.unity3d.com/6000.0/Documentation/Manual/SL-MultipleProgramVariants-declare.html)
- [Unity のシェーダーバリアントストリッピング](https://docs.unity3d.com/cn/2022.3/Manual/shader-variant-stripping.html)
- [Unity のシェーダー精度モデル](https://docs.unity3d.com/cn/6000.0/ScriptReference/ShaderPrecisionModel.html)
- [HLSL の変数宣言](https://learn.microsoft.com/windows/win32/direct3dhlsl/dx-graphics-hlsl-variable-syntax)
