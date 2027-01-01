# GameFramework と SampleGame の Roslyn アナライザー

| 診断 | 検査 |
| --- | --- |
| GFSG001 | 同じ層の別の手続き型へのメソッド呼び出し、メソッド参照、プロパティ参照 |
| GFSG002 | 手続き型と契約の接尾辞・所属アセンブリ |
| GFSG003 | DTO の型名・型種別・ファイル名 |
| GFC001 | 既存の `summary` の行配置。メソッド・コンストラクタはタグを独立した行に置き、プロパティ・enum メンバーは一行 |
| GFC002 | 宣言した引数と `param` の対応。引数名の不一致、重複、およびローカルに説明を書く宣言での不足 |

`GFSG` は SampleGame の Runtime アセンブリ、`GFC` はこのリポジトリの GameFramework・SampleGame・SampleGameEngine のアセンブリで警告として有効になる。
Unity の通常コンパイルは `Assets/SampleGame/Analyzers` にある DLL を読み込む。

## コーディング規約の分担

前提は Unity Development Toolkit の `distribution/docs/overview/coding-guidelines.md` と `coding-examples.md`。
リポジトリの `.editorconfig` を優先する。

| 規約 | 確認と修正 |
| --- | --- |
| インデント、括弧、空白、属性の改行 | `.editorconfig` と共有 DotSettings に従い、指定ファイルを `jb cleanupcode` の整形プロファイルで処理する |
| 命名と接頭辞 | 既存の `.editorconfig` の命名設定を使う。シリアライズ対象の例外も既存設定に従い、改名は参照と既存アセットへの影響を確認する |
| XML の書式と引数 | 上記 GFC 診断の対象。`inheritdoc` または `include` に委ねる説明の追加は不要。実際に書かれた `param` の名前と重複は検査する |
| コメントの要否・内容・文体、略語、同じブロックの空行、定義順 | レビューで規約と例に照らす。Unity のライフサイクルメソッドや明示的実装など、規約の例外も確認する |
| フィールドの公開範囲、null 確認、例外、リソース解放 | レビューで利用側の契約、Unity のシリアライズ、寿命と照らす |

### 指定ファイルを検査する

リポジトリルートから、検査したい C# ファイルを指定する。

```sh
dotnet run --project tools/develop/roslyn/GameFramework.CodingCheck -c Release -- Assets/path/to/Example.cs
```

チェックは Unity のコンパイルキャッシュに依存せず、指定ファイルの XML コメントを読み取る。
Unity 固有のプリプロセッサーシンボルが必要な分岐は、Unity コンパイル側で警告を確認する。
`--fix` をファイル名の前に付けると、単純な `///` コメントの GFC001 を自動修正できる。
メソッドやコンストラクタのタグを独立行に移し、説明が実質一行のプロパティや enum メンバーは一行にまとめる。
子 XML 要素を含むものや、内容の判断を要する GFC002 は診断に残す。
ランナーはこのオプションを使い、再検査後に診断が残った場合だけ修正担当を呼ぶ。

## テストと Unity 向け DLL

リポジトリルートからテストを実行する。

```sh
dotnet test tools/develop/roslyn/GameFramework.Analyzers.Tests
```

実装を変更したら Unity 向け DLL を更新し、DLL とソースを一緒に管理する。

```sh
dotnet build tools/develop/roslyn/GameFramework.Analyzers -c Release -p:InstallUnityAnalyzer=true
```
