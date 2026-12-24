# AGENTS.md

このリポジトリでコーディングを行う際は、必ず [コーディングガイドライン](docs/overview/coding-guidelines.md) と [コーディング例](docs/overview/coding-examples.md) を参照してください。変更した型全体を見直し、次の点を確認してください。

- 型内の定義順、アクセス範囲ごとのメソッド配置、ブロック間の空行をガイドラインと例に揃える。同じブロック内の宣言は空行を挟まず、プロパティはメソッドより前に置く。
- メソッドの `<summary>` は原則として三行にし、プロパティと enum メンバーは一行にする。引数を追加・変更したら `<param>` の名前と説明を実際のシグネチャに揃える。継承コメントはガイドラインに従って `<inheritdoc/>` を使う。
- 同じ責務を持つコードは、処理の粒度と順序、登録と解除の位置、コメントの形式、メンバーの定義順、プロパティの命名を揃える。片方を読めば、もう片方の処理を追える形にする。同じ概念や役割には同じ用語を使う。
- 型や変数を命名するときは、宣言が直接保持する対象を確認する。単体の Storage や Manager は単数形（例: `_missionModelStorage`）、モデルの一覧そのものは複数形（例: `Missions`）とする。作業完了前に、差分の追加・変更したフィールド、プロパティ、引数、ローカル変数を宣言型と照合し、単数形・複数形のずれを修正する。

## フレームワークの設計方針

実装前とレビュー時は [実装と API 設計の方針](docs/overview/design-guidelines.md) を参照し、生成・ロード・登録と、その解放の責務が対応しているか確認する。

- このリポジトリの目的は、実際のゲーム制作に使える GameFramework を作ること。SampleGame は、フレームワークの API を検証し、利用方法を示すための実例として扱う。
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
