# AGENTS.md

文書やスキルなどを追加・移動する際は、[プロジェクトのフォルダ構成・資産管理規約](docs/common/rules/common-project-structure.md) を参照してください。

このリポジトリでコーディングを行う際は、必ず [コーディングガイドライン](docs/develop/coding/rules/dev-coding-guidelines.md) と [コーディング例](docs/develop/coding/rules/dev-coding-examples.md) を参照してください。変更した型全体を見直し、次の点を確認してください。

- 型内の定義順、アクセス範囲ごとのメソッド配置、ブロック間の空行をガイドラインと例に揃える。同じブロック内の宣言は空行を挟まず、プロパティはメソッドより前に置く。
- メソッドの `<summary>` は原則として三行にし、プロパティと enum メンバーは一行にする。引数を追加・変更したら `<param>` の名前と説明を実際のシグネチャに揃える。継承コメントはガイドラインに従って `<inheritdoc/>` を使う。
- 同じ責務を持つコードは、処理の粒度と順序、登録と解除の位置、コメントの形式、メンバーの定義順、プロパティの命名を揃える。片方を読めば、もう片方の処理を追える形にする。同じ概念や役割には同じ用語を使う。
- 型や変数を命名するときは、宣言が直接保持する対象を確認する。単体の Storage や Manager は単数形（例: `_missionModelStorage`）、モデルの一覧そのものは複数形（例: `Missions`）とする。作業完了前に、差分の追加・変更したフィールド、プロパティ、引数、ローカル変数を宣言型と照合し、単数形・複数形のずれを修正する。

## フレームワークの設計方針

実装前とレビュー時は [アーキテクチャ索引](docs/develop/architecture/README.md) から変更対象の文書を参照する。`Assets/SampleGame`、`Assets/SampleGameEngine`、`Assets/SampleGameAssets` に関わる作業では、[SampleGame の責務と実装ルール](docs/develop/architecture/rules/sample-game/README.md) と該当する作業の実例を読み、入力元、判断するモデル、表示への出力先、解放する側を確認する。

SampleGame の実装では [開発用スキルと依頼例](docs/develop/architecture/rules/sample-game/README.md#samplegame-開発用のスキル) から作業に合うスキルを選ぶ。複数の領域にまたがるときは変更対象に該当する手順を組み合わせる。

SampleGame と SampleGameEngine の型を追加・移動したり公開範囲を変更したりするときは、[クラスの配置と公開範囲](docs/develop/architecture/rules/sample-game/dev-architecture-sample-game-class-placement.md) と [アセンブリ設計](docs/develop/architecture/rules/sample-game/dev-architecture-sample-game-assembly-design.md) を参照する。責務から層を選び、DI 登録を含めて型を直接使うアセンブリを確認して `internal` と `public` を決める。

実装前とレビュー時は [実装と API 設計の方針](docs/develop/design/rules/dev-design-guidelines.md) を参照し、生成・ロード・登録と、その解放の責務が対応しているか確認する。

- GameFramework を幅広いゲーム制作に使える汎用フレームワークに育てる。SampleGame の開発を通して API と設計を検証し、共通の問題はフレームワークの改善に生かす。
- SampleGame で得た知見は、AI が別のゲームを実装するときにも使えるように、判断の理由と具体例を併せて残す。既存の実装を参照するときは、フレームワークの契約、SampleGame 固有の選択、未実装の設計例を区別する。
- ゲーム開発用のルールやスキルを書くときは [パッケージからの配布方針](docs/develop/architecture/rules/dev-architecture-ai-development.md) を参照する。導入先で使う手順は、このリポジトリの `Assets/SampleGame` や開発者固有のパスがなくてもたどれる形にする。
- フレームワークの設計範囲は、ゲーム制作で想定される利用場面から決める。SampleGame の現時点の利用箇所だけで機能の要否を判断しない。例えば、同じ型のモデルを ID ごとに複数管理する場合も、生成・取得・解放まで設計の対象に含める。
- 共通の処理順をフレームワークが提供する。利用者が標準の手順に沿って実装できるよう、ゲーム固有の処理を書く場所と、その処理が呼ばれる段階を明確にする。
- API やフックは、利用者が何を渡し、どこに何を書くかを名前と型から判断できる形にする。共通の必須入力は用途が明確な名前と型を持つ引数にし、利用側だけが解釈する追加情報と区別する。

**Rule:** In each command, **define -> use**. Do **not** escape `$`. Use generic `'path/to/file.ext'`.
**Encoding:** Always create and update text files as UTF-8 without BOM. Prefer ASCII in instructions and examples unless non-ASCII is required.

---

## 1) READ (UTF-8 no BOM, line-numbered)

```bash
bash -lc 'powershell -NoLogo -Command "
$OutputEncoding = [Console]::OutputEncoding = [Text.UTF8Encoding]::new($false);
Set-Location -LiteralPath (Convert-Path .);
function Get-Lines { param([string]$Path,[int]$Skip=0,[int]$First=40)
  $enc=[Text.UTF8Encoding]::new($false)
  $text=[IO.File]::ReadAllText($Path,$enc)
  if($text.Length -gt 0 -and $text[0] -eq [char]0xFEFF){ $text=$text.Substring(1) }
  $ls=$text -split "`r?`n"
  for($i=$Skip; $i -lt [Math]::Min($Skip+$First,$ls.Length); $i++){ "{0:D4}: {1}" -f ($i+1), $ls[$i] }
}
Get-Lines -Path "path/to/file.ext" -First 120 -Skip 0
"'
```

---

## 2) WRITE (UTF-8 no BOM, atomic replace, backup)

```bash
bash -lc 'powershell -NoLogo -Command "
$OutputEncoding = [Console]::OutputEncoding = [Text.UTF8Encoding]::new($false);
Set-Location -LiteralPath (Convert-Path .);
function Write-Utf8NoBom { param([string]$Path,[string]$Content)
  $dir = Split-Path -Parent $Path
  if (-not (Test-Path $dir)) {
    New-Item -ItemType Directory -Path $dir -Force | Out-Null
  }
  $tmp = [IO.Path]::GetTempFileName()
  try {
    $enc = [Text.UTF8Encoding]::new($false)
    [IO.File]::WriteAllText($tmp,$Content,$enc)
    Move-Item $tmp $Path -Force
  }
  finally {
    if (Test-Path $tmp) {
      Remove-Item $tmp -Force -ErrorAction SilentlyContinue
    }
  }
}
$file = "path/to/your_file.ext"
$enc  = [Text.UTF8Encoding]::new($false)
$old  = (Test-Path $file) ? ([IO.File]::ReadAllText($file,$enc)) : ''
Write-Utf8NoBom -Path $file -Content ($old+"`nYOUR_TEXT_HERE`n")
"'
```
