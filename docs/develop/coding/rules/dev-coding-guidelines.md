# Coding Guidelines

## Source of Truth
- コードスタイルはリポジトリ直下の `.editorconfig` を最優先とする。
- 本ファイルと `.editorconfig` が矛盾する場合は `.editorconfig` を優先する。

## 目的
- 本ファイルは実装判断のガイドラインを定義する。
- 責務、寿命、API の契約を決める際は [実装と API 設計の方針](../../design/rules/dev-design-guidelines.md) を参照する。
- 具体例は [Coding Examples](dev-coding-examples.md) を参照する。

## 適用範囲
- インデント、改行、空白、`using` 順、括弧配置などの機械的スタイルは `.editorconfig` に従う。
- 既存ファイルの局所スタイルに合わせ、不要な整形差分を作らない。

## 命名
### 基本
- 型名、メソッド名、プロパティ名、イベント名は PascalCase を使用する。
- ローカル変数、引数、private インスタンスフィールドは camelCase を使用する。
- private インスタンスフィールドは `_fieldName` 形式を使用する。
- 単体のオブジェクトは単数形、配列やリストなど複数の値を表すコレクションは複数形で命名する。Storage や Manager のインスタンスを一つ持つフィールドは単数形にする（例: `_missionModelStorage`）。
- interface は `I` 接頭辞付きの PascalCase を使用する。

### フィールド
- `const` は PascalCase を使用する。
- `static readonly` は PascalCase を使用する。
- `private static` フィールドは `s_fieldName` 形式を使用する。

## コメント
- コメント方針（`summary` / `param` / `inheritdoc`）は [Coding Examples](dev-coding-examples.md) に準拠する。
- XML コメントは言い切りで記述し、`です` / `ます` を使用しない。
- XML コメントの末尾に `。` を付けない。
- `summary` は、`class` / `struct` / `interface` / `enum` / `delegate` などの型定義、コンストラクタ、プロパティ、`event`、メソッド、定数、公開フィールドに原則として付与する。
- interface 実装などで重複説明になる場合は `inheritdoc` を優先する。
- メンバーフィールドに行コメントを書く場合は、フィールドの直前に `// コメント` の形式で記述する。
- `private` メンバーフィールドは、基本的にコメントを付けない。

### 省略語
- 2文字の略語は全大文字を使用する（例: `BG`, `SE`, `IP`）。
- 3文字以上の略語は通常の PascalCase / camelCase として扱う（例: `Bgm`, `Html`）。
- `Id` / `Ok` のように単語の一部を切り出した語は、略語ルールの対象外とする。

## フィールド公開範囲
- `public` / `internal` / `protected` フィールドは原則禁止とする。
- 外部から参照・更新が必要な場合は、フィールドを直接公開せずプロパティ経由で公開する。
- Unity のシリアライズ対象は `public` フィールドではなく `[SerializeField] private` を基本とする。

## クラス構成
- クラス内の定義順、アクセス修飾子の順序は [Coding Examples](dev-coding-examples.md) に準拠する。
- private インスタンスフィールドは連続で記述し、フィールド同士の間に空行を入れない。
- 同じブロックに属する宣言同士の間には空行を入れない。
- ここでいうブロックとは、同じ配置ルールが適用される宣言群を指す。
- 例: `const` と `static readonly`、`public` フィールドと `protected` フィールド、プロパティと `event`、`private readonly` フィールドと `private` フィールド、`[SerializeField] private` フィールドと通常の `private` フィールドは別ブロックとして扱う。

### 定義順の補足（簡易ルール）
- 迷った場合は次の順で配置する: `const` / `static readonly` / ネスト型 / フィールド / プロパティ・event / コンストラクタ / メソッド。
- メソッドは公開範囲の広いものを先に置く（`public` → `protected` → `internal` → `private`）。
- `static` メソッドは用途でまとまりを優先してよい。クラス方針として static セクションを先に置く場合、`private static` が `public` より前でもよい。
- `private static` メソッドは不要に増やさない。基本的に、`private` メソッドは static 経由でアクセスする必要がある場合を除き、インスタンスメソッドとして定義する。
- Unity のライフサイクルメソッド（例: `Awake`, `OnEnable`, `OnGUI`, `OnDisable`, `OnDestroy`）は、同一クラス内で順序を固定して運用する。
- `MenuItem` 付きメソッドは、アクセス修飾子に応じたメソッド群に配置する（属性の有無で別セクション化しない）。
- Unity クラスで迷った場合は次の順を基準とする: `const` / `static readonly` / ネスト型 / `private static` / `[SerializeField] private` / その他 private フィールド / プロパティ・event / コンストラクタ / Unity ライフサイクル / public メソッド / protected メソッド / internal メソッド / private メソッド。
- インターフェース経由でのみ利用するメンバーは明示的に実装する。具象型の公開 API としても使うメンバーは、具象型を直接使う呼び出し元を確認する。
- interface の明示的実装は、関連する public / protected メソッド群の近く、または private メソッドの直前にまとめる。

## Attribute 記法
- `[SerializeField, Tooltip("...")]` の横並び記法を使用する。
- attribute は短く収まる場合は横並びで記述する。
- attribute 引数が長い場合や可読性が落ちる場合は、無理に横並びにせず改行してよい。

## null チェック
- `null` チェックは、仕様や API の契約から実行時に `null` が発生する具体的な経路を説明できる場合にのみ追加する。たとえば、対象が見つからないときに `null` を返す検索処理の結果は、参照を使用する前に確認する。
- 必須参照の設定漏れなどのデータ不備は、可能な限りバリデーションやテストで検出する。初期化やバリデーションで保証した必須参照を利用箇所で再チェックしない。設定漏れを早期リターンや `?.` による処理のスキップで隠さない。

## 例外処理と失敗時の扱い
- `try` / `catch` / `finally` は原則として使用しない。
- 想定内の失敗は、`bool` や失敗理由を表す結果型を使って呼び出し元に返す。再試行や代替処理など、失敗時の対応は呼び出し元で判断する。
- アプリケーション側で失敗の診断が必要な場合は、[ログ出力規約](dev-coding-logging.md) に従って状況を記録する。処理を中断し、呼び出し元へ例外で伝える必要がある場合は、記録後に `throw` してよい。
- ファイル I/O や外部 SDK など、例外で失敗を通知する API を扱う必要がある場合は、その API との境界に `try` / `catch` を限定する。呼び出し元が対応できる例外だけを捕捉し、失敗結果に変換する。
- メソッド内で取得し、その場で寿命が終わる `IDisposable` には `using` を使用する。型が所有するリソースは、型の `Dispose` で依存順に直接解放する。`finally` は、例外時も後処理を続ける明確な契約があり、`using` で扱えない場合に限って使用する。

## 差分方針
- 既存ファイルを修正する場合は、周辺スタイルとの整合を優先する。
- 新規ファイルを作成する場合は、本ガイドラインと `.editorconfig` を基準にする。
- 本質と無関係な全面整形は避け、変更理由がある箇所に差分を寄せる。
