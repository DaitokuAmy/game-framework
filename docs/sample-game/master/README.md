# SampleGame マスターデータ定義ルール

SampleGame のマスターデータを新しく定義するときの共通ルール。個別テーブルの項目や条件は、テーブルごとのスキーマに記載する。編集元や具体的なアセット配置など、未合意の項目は案として示す。

## テーブルとレコード

- 固定の定義データをマスターとして扱う。プレイヤーの進行、解放状況、選択中の項目など、実行中に変化する値はゲーム状態側で扱う。
- 一意な ID で1件を取得するテーブルは [`ScriptableTableData<TKey, TRecord>`](../../../Packages/com.daitokuamy.gameframework/Scripts/Runtime/Common/Table/ScriptableTableData.cs) を使い、レコードは [`ITableRecord<TKey>`](../../../Packages/com.daitokuamy.gameframework/Scripts/Runtime/Common/Table/ITableRecord.cs) を実装する。同じグループ ID から複数行を取得する場合は [`ScriptableGroupedTableData<TKey, TRecord>`](../../../Packages/com.daitokuamy.gameframework/Scripts/Runtime/Common/Table/ScriptableGroupedTableData.cs) を使う。
- Unity 上の型名は `<テーブル名>TableData` を基本とし、テーブル固有の行は `Record` とする。レコードの保存対象は private のシリアライズフィールドとし、利用側には読み取り用プロパティを公開する。テーブル全体の更新には `SetRecords(...)`、読み取りには `Records` と検索 API を使う。

## 所属と責務

| 所属 | 責務 |
| --- | --- |
| `SampleGameEngine` | ビューアとゲーム本体が共有する素材データ型、`SampleGameAssets` 配下のアドレスを解決する Request |
| `SampleGameAssets` | ゲーム本体から独立して扱うステージデータやフィールド、マスターが参照する画像などの素材 |
| `SampleGame` | ゲーム本体のマスターテーブル型・アセット、利用側のリポジトリ、画面表示とゲーム進行への適用 |

ゲーム本体のマスターテーブルは [`Assets/SampleGame/Gameplay/Table/`](../../../Assets/SampleGame/Gameplay/Table) に置く。ファイル名は `dat_gameplay_<テーブル名の snake_case>_table.asset` とする。`SampleGameEngine` と `SampleGameAssets` だけのビューアでは、個別のステージデータ、フィールド、画像を扱えることを前提とする。ゲーム本体のマスターテーブルも編集する場合は `SampleGame/Gameplay/Table` の対象アセットを読み込む。

## マスターへのアクセス

- ゲーム本体の TableData 型は `SampleGame.Infrastructure` に置く。Core にはアプリケーションや画面が使う読み取り専用のマスターインターフェースを置く。
- リレーションの解決が不要なら、TableData の `Record` がマスターインターフェースを直接実装できる。別テーブルの参照を解決する必要がある場合は、リポジトリで解決した結果をマスターインターフェースとして公開する。
- OutGame のマスター取得は `SampleGame.OutGame.Application.IMasterRepository` にまとめる。セッション初期化時に `LoadAsync()` で必要なテーブルを読み込み、画面からはロード済みのマスターを同期的に参照する。サムネイルなどの UI アセットは `IUIAssetRepository` が必要になった時点で取得する。それぞれが自分の Storage を所有し、OutGame セッション終了時にリポジトリとともに解放する。

## 命名と ID

| 対象 | ルール | 例 |
| --- | --- | --- |
| テーブル名 | 機能を示す名前空間を、テーブル名の接頭辞に含める | 戦闘関連なら `BattleMission` |
| プライマリーキー | 自テーブル名を付けず `Id` とする | `BattleMission` の行を識別する `Id` |
| 他テーブルへの参照 | 参照先のテーブル名に `Id` を付ける | `BattleMission.Id` を参照する `BattleMissionId` |
| グループキー | 同じグループに属する行をまとめるキーは `GroupId` とする | 同じ `GroupId` を持つ複数行 |
| アセット参照キー | 対象が明らかな場合は `AssetKey`、用途を区別する場合は `<用途>AssetKey` とする | `AssetKey`、`ThumbnailAssetKey` |
| ID の型 | `Id`、他テーブルへの参照 ID、`GroupId` は原則 `string` とする | `"0001"` |

テーブル名に含める名前空間は、`Battle` など機能を表す接頭辞を指す。例の `BattleMission` に対応する Unity 上の型名は `BattleMissionTableData`。

プライマリーキーはテーブル内で一意とし、並び替えや表示名の変更で振り直さない。`GroupId` はグループ内の複数行で共有できる。他テーブルへの参照は、参照先のテーブル、必須・任意、参照先が存在しない場合の扱いを明記する。

## 並び順と素材参照

- 一覧の表示順が必要な場合、格納順を使うか並び順の項目を持つかをテーブルごとに明記する。
- 素材を参照する項目にはアセット ID をキーとして格納し、Engine 側の Request でアドレスを解決する。キーの値の形式は素材側の規約に従う。例として、ミッションサムネイルのアセットキーは ASCII 数字4桁。

## 各スキーマの記載形式

1. テーブルの用途、利用する機能、1レコードが表すもの。
2. テーブルの型、アセットの置き場所、読み込みに使う Request。
3. 項目名、型、必須・任意、空欄時の扱い、制約、参照先と値の例。
4. ID やグループキーの形式、重複の扱い、一覧の表示順。
5. 検証する項目。必須値の欠落、一意キーの重複、参照 ID の形式と参照先の存在を確認する。参照先が欠けた場合の表示や処理も、必要に応じて定める。

Unity がロードする形式は TableData の `.asset` とする。テーブルの制作時の編集元を Inspector、CSV、専用ツールのどれにするかはテーブルごとに決める。

## 個別のマスター定義

テーブルごとに `definitions/` に Markdown ファイルを1つ置く。ファイル名はテーブル名に合わせる（例: `BattleMission` は `battle-mission.md`）。

- [BattleMission マスター設計案](definitions/battle-mission.md)
- [BattleStage マスター設計案](definitions/battle-stage.md)

関連資料 [SampleGame の UI アセット構成](../ui-assets.md)
