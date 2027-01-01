# SampleGame マスターデータ定義ルール

SampleGame のマスターデータを新しく定義するときの共通ルール。個別テーブルの項目や条件は、テーブルごとのスキーマに記載する。[SampleGame の責務分担](../../../architecture/rules/sample-game/README.md) と [素材と Actor のアセット](../../features/sample-game/dev-design-sample-game-assets.md) も参照する。

## テーブルとレコード

- 固定の定義データをマスターとして扱う。プレイヤーの進行、解放状況、選択中の項目など、実行中に変化する値はゲーム状態側で扱う。
- 一意な ID で1件を取得するテーブルは [`ScriptableTableData<TKey, TRecord>`](../../../../../Packages/com.daitokuamy.gameframework/Scripts/Runtime/Common/Table/ScriptableTableData.cs) を使い、レコードは [`ITableRecord<TKey>`](../../../../../Packages/com.daitokuamy.gameframework/Scripts/Runtime/Common/Table/ITableRecord.cs) を実装する。同じグループ ID から複数行を取得する場合は [`ScriptableGroupedTableData<TKey, TRecord>`](../../../../../Packages/com.daitokuamy.gameframework/Scripts/Runtime/Common/Table/ScriptableGroupedTableData.cs) を使う。
- Unity 上の型名は `<テーブル名>TableData` を基本とし、テーブル固有の行は `Record` とする。JSON から取り込むレコードでは、JSON キーと C# のシリアライズ対象フィールド名を揃える。ゲーム側は読み取り用プロパティ、`Records`、検索 API を使う。

## 所属と責務

| 所属 | 責務 |
| --- | --- |
| `SampleGameEngine` | ビューアとゲーム本体が共有する素材データ型、`SampleGameAssets` 配下のアドレスを解決する Request |
| `SampleGameAssets` | ゲーム本体から独立して扱うステージデータやフィールド、マスターが参照する画像などの素材 |
| `SampleGame` | ゲーム本体のマスターテーブル型・アセット、利用側のリポジトリ、画面表示とゲーム進行への適用 |

ゲーム本体のマスターテーブルは [`Assets/SampleGame/Gameplay/Table/`](../../../../../Assets/SampleGame/Gameplay/Table) に置く。ファイル名は `dat_gameplay_<テーブル名の snake_case>_table.gftable` とする。`SampleGameEngine` と `SampleGameAssets` だけのビューアでは、個別のステージデータ、フィールド、画像を扱えることを前提とする。ゲーム本体のマスターテーブルも編集する場合は `SampleGame/Gameplay/Table` の対象アセットを読み込む。

## マスターへのアクセス

- ゲーム本体の TableData 型は `SampleGame.Infrastructure` に置く。Core には Application やドメインが使う読み取り専用のマスターインターフェースを置く。View は Core を参照せず、画面には表示に必要な値を ViewModel などを通して渡す。
- リレーションの解決が不要なら、TableData の `Record` がマスターインターフェースを直接実装できる。別テーブルの参照を解決する必要がある場合は、リポジトリで解決した結果をマスターインターフェースとして公開する。
- [OutGame の MasterRepository](../../../../../Assets/SampleGame/Scripts/Runtime/OutGame/Infrastructure/Repository/MasterRepository.cs) は `BattleMissions` と、兵科別の標準装備・武器の取得口を公開する。SessionUseCase がロード後に DomainService へ渡し、表示に必要な値を ViewModelPort へ渡す。サムネイルは `IUIAssetRepository` が必要な時点で取得する。
- [Battle の MasterRepository](../../../../../Assets/SampleGame/Scripts/Runtime/Battle/Infrastructure/Repository/MasterRepository.cs) は Mission、Stage、Player、Loadout、Weapon、Enemy をまとめてロードする。SessionUseCase が各マスターを ID で取得し、生成に必要なキーを Coordinator へ、モデル初期化に必要なマスターを DomainService へ渡す。
- 各セッションの Application に `IMasterRepository` を定義する。Repository は自分の Storage を所有し、セッション終了時に解放する。セッションをまたぐ選択結果は ID で渡し、遷移先で必要な定義を取得する。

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

1. 見出しはテーブル名と用途を示し、その直後にテーブルアセットと読み取り契約へのリンクを置く。
2. 実データの項目を「項目・型・内容」の3列で示す。必須・任意、ID の形式、値の範囲、参照先、並び順などの条件は、項目の説明か表の直後にまとめる。
3. 内容の理解に役立つ場合は、初期レコードの主要な値を表で示す。参照先の欠落時の扱いや、テーブル固有の注意点は必要に応じて補足する。
4. 取得手順や画面・バトルの処理、素材の配置に詳細資料がある場合はリンクする。

編集元は JSON 形式の `.gftable` とする。ルートの `schema` にテーブル型の `[TableSchema]` で定義した名前を、`records` に行の配列を指定する。共通 Importer が型付きの TableData アセットを生成する。フィールド名を変更するときは、同じ変更で JSON のキーも更新する。テーブルのフィールド名の移行には `FormerlySerializedAs` を使用しない。

## 個別のマスター定義

テーブルごとに `docs/develop/design/features/sample-game/master-data/` に Markdown ファイルを1つ置く。ファイル名は `dev-design-sample-game-master-data-{テーブル名の kebab-case}.md` とする。

- [BattleMission](../../features/sample-game/master-data/dev-design-sample-game-master-data-battle-mission.md) — 出撃準備で選ぶミッションと出撃先の Stage
- [BattleStage](../../features/sample-game/master-data/dev-design-sample-game-master-data-battle-stage.md) — Stage シーンの選択
- [BattlePlayer](../../features/sample-game/master-data/dev-design-sample-game-master-data-battle-player.md) — Player に使う Character Prefab と ActorData の組み合わせ
- [BattleLoadout](../../features/sample-game/master-data/dev-design-sample-game-master-data-battle-loadout.md) — 兵科別の装甲と主武器
- [BattleWeapon](../../features/sample-game/master-data/dev-design-sample-game-master-data-battle-weapon.md) — 主武器の性能と Prefab
- [BattleEnemy](../../features/sample-game/master-data/dev-design-sample-game-master-data-battle-enemy.md) — 敵機の耐久・撃破点・判定と Prefab

関連資料 [SampleGame の UI アセット構成](../../../../art/direction/features/sample-game/art-direction-sample-game-ui-assets.md)
