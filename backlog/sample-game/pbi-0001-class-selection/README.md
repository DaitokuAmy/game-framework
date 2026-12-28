# PBI-0001 兵科を切り替えて出撃する

- 優先順位：1
- 状態：未着手
- ユーザーストーリー：プレイヤーとして、出撃前に兵科を切り替え、兵科ごとの戦い方を選びたい。

## 対象

| 兵科 ID | 構想 | 今回の扱い |
| --- | --- | --- |
| `0001` | 標準的なマシンガンを扱う兵科 | 対応 |
| `0002` | レーザーなどの特殊なエネルギー兵器を扱う兵科 | 対応 |
| `0003` | ドローンや爆弾などを扱う支援・オペレーター兵科 | 将来候補 |
| `0004` | 両手ガトリングガンやパイルバンカーなどを扱う重火器兵科 | 将来候補 |

## 受け入れ条件

- 出撃準備で兵科 `0001` と `0002` を選択・確定でき、確定した兵科を確認できる。
- `0001` を確定して出撃すると標準マシンガンを扱え、`0002` を確定して出撃するとレーザー系の武器を扱える。両方向に切り替えて確認できる。

関連資料は [出撃準備の画面遷移](../../../docs/planning/specification/features/sample-game/planning-specification-sample-game-ui-flow.md) と [戦闘設定](../../../docs/planning/specification/features/sample-game/planning-specification-sample-game-battle-settings.md)。

<!-- workflow-report:start -->
## ワークフロー実行

- 状態: 保留
- 修正上限: 各工程 2 回
- 修正回数（`specification`）: 1 / 2
- 修正回数（`ui_design`）: 1 / 2
- 修正回数（`class_design`）: 2 / 2
- 停止理由: 工程 verify を保留しました。詳細は工程履歴を参照してください。

- `product_intake` → `ready`: 着手可。優先順位は1。キックオフは完了し、依存PBI・未決事項はない。前回の読み取り障害は今回再現せず、受け入れ条件14件とタスク16件を確認した。 届ける価値は、プレイヤーが出撃前に戦い方を選び、その選択を戦闘と次回出撃に反映できること。 今回の対象は兵科0001の標準マシンガンと兵科0002のレーザー。pbi.jsonの受け入れ条件14件すべてを必須とする。選択・確定・プレビュー、武器別の性能表示とHUD、キャラクターと装備の追従、双方向の切り替え、戦闘後・再起動後の復元、武器マスターと初期装備の整合を守る。レーザーは長押し照射、残量消費、自動装填、装填後の押し直し、一定間隔の命中ダメージと調整可能な秒間ダメージを必須とし、両武器とも満タン時の手動装填を禁止する。 兵科0003・0004と追加武器は将来対応。報酬による強化処理はPBI-0003と接続し、強化後の性能を出撃準備と次の戦闘に反映する方針を維持する。 既存BeamProjectileの適合性、装備の追従、保存・復元、武器間のバランスは未検証。Unityでの確認と必須レビュー・QAを後続工程で実施する。今回は着手判断のみで、品質の合格判定は行っていない。
  - [README.md](README.md)
  - [pbi.json](pbi.json)
  - [kickoff.md](kickoff.md)
  - [retrospective.md](retrospective.md)

- `game_design` → `ready`: 兵科選択のゲームデザインを作成し、受け入れ条件14件を反映しました。マシンガンの撃ち分けとレーザーの継続照射を選択する体験、確定・復元、装備とHUDの切り替え、初期所持と装備の整合を定めました。現時点で進行に必要なプロダクトオーナーの追加判断はありません。初回表示と命中判定の詳細は機能仕様で整理し、武器の性能値、装備の追従、保存・復元は後続工程で検証します。実装、アセット、PBI管理ファイルは変更していません。
  - [planning-game-design-sample-game-class-selection.md](../../../docs/planning/game-design/features/sample-game/planning-game-design-sample-game-class-selection.md)

- `specification` → `ready`: PBI-0001の機能仕様書を作成し、受け入れ条件14件とタスク16件を照合しました。兵科選択・確定、装備とHUDの切り替え、レーザーの命中・装填、保存・復元、マスター設定を定義しました。初回の兵科表示と命中計算はレビュー案として明記しています。現時点で進行を妨げるプロダクトオーナーの判断事項はありません。性能値とUnity上の動作は後続工程での検証が必要です。実装、アセット、PBI管理ファイルは変更していません。
  - [planning-specification-sample-game-class-selection.md](../../../docs/planning/specification/features/sample-game/planning-specification-sample-game-class-selection.md)

- `specification_review` → `changes_requested`: 判定は機能仕様への差し戻しです。PBIの受け入れ条件14件とタスク16件を照合し、兵科選択から戦闘・復元までの基本方針はゲームデザインと整合していることを確認しました。以下の3点は修正が必要です。 1. 初回出撃の確定状態（機能仕様12、22、26～27行） 0001を初期表示してそのまま出撃できる案に対し、出撃と復元は確定済みの値を前提としています。初回の確定印、明示的に確定せず出撃した場合の保存状態、帰還・再起動後の表示を定義し、確認手順を追加してください。 2. レーザーの命中計算と設定範囲（51～53、67、88行、条件10） 命中間隔と最大照射時間がともに正の値という条件だけでは、最大照射時間が命中間隔より短く、一度もダメージを与えられない設定が成立します。整数化時には全照射分の累積値が1未満になる場合もあります。有効な設定の条件と、残量切れと命中時刻が一致した場合の処理順を明記してください。命中間隔の変更時にも継続火力を維持できること、標的変更・離脱時の端数処理を検証できる例も必要です。 3. 保存失敗時の確定と復元（25、27、64、69、86行、条件1・8） 保存に失敗した場合の確定印、出撃対象、再試行時の挙動が不明です。保存済み装備が無効な場合も、不正装備を適用しないこと以外の結果が判定できません。確定操作の失敗と無効な保存値を区別し、プレイヤーから確認できる結果と再出撃の可否を定義してください。 未確認事項は初回出撃案と命中計算案の採否です。レビュー側では独断で確定しません。ゲームデザインの変更が必要という根拠は現時点ではありません。性能の採用値、BeamProjectileの適合性、装備追従、永続化の実動作は後続工程の検証対象です。文書・実装・PBI管理ファイルは変更していません。
  - [README.md](README.md)
  - [pbi.json](pbi.json)
  - [kickoff.md](kickoff.md)
  - [planning-game-design-sample-game-class-selection.md](../../../docs/planning/game-design/features/sample-game/planning-game-design-sample-game-class-selection.md)
  - [planning-specification-sample-game-class-selection.md](../../../docs/planning/specification/features/sample-game/planning-specification-sample-game-class-selection.md)
  - [planning-specification-feature-specification.md](../../../docs/planning/specification/templates/planning-specification-feature-specification.md)

- `specification` → `ready`: 仕様レビューの指摘3件を反映し、再レビュー可能な状態にしました。初回の0001確定と復元、レーザーの有効設定・命中順序・端数処理、保存失敗と無効装備の扱いを明記し、確認ケース6件を追加しました。これらはレビュー案として扱い、承認済みの受け入れ条件14件は維持しています。現時点で進行を妨げる追加判断はありません。性能の採用値とUnity上の動作は未検証です。実装、アセット、PBI管理ファイルは変更していません。
  - [planning-specification-sample-game-class-selection.md](../../../docs/planning/specification/features/sample-game/planning-specification-sample-game-class-selection.md)

- `specification_review` → `passed`: 判定は通過です。PBIの受け入れ条件14件とタスク16件を照合し、ゲームデザインとの整合と、各条件の検証方法を確認しました。前回の差し戻し3件は解消されています。 1. 初回出撃（機能仕様22、28、103行） 初期確定、保存失敗時の出撃制限、帰還・再起動後の確認方法が明確になりました。 2. レーザーの命中計算（56～59、73、106～108行） 有効設定の境界、残量切れと命中の処理順、間隔変更時の火力、標的変更時の端数処理を検算できました。 3. 保存失敗と無効装備（29～32、104～105行） 確定印、出撃可否、再試行、復元時の期待結果を判定できます。 修正必須箇所はありません。仕様書のレビュー案はゲームデザインと矛盾せず、現時点で進行を妨げる追加判断はありません。 未確認事項は性能の採用値、既存BeamProjectileの適合性、装備追従、保存・復元の実動作です。セーブ全体が読み取れない場合の復旧方法も未決定ですが、今回の受け入れ条件の検証を妨げません。実装品質は後続工程で確認してください。文書・実装・PBI管理ファイルは変更していません。
  - [README.md](README.md)
  - [pbi.json](pbi.json)
  - [kickoff.md](kickoff.md)
  - [planning-game-design-sample-game-class-selection.md](../../../docs/planning/game-design/features/sample-game/planning-game-design-sample-game-class-selection.md)
  - [planning-specification-sample-game-class-selection.md](../../../docs/planning/specification/features/sample-game/planning-specification-sample-game-class-selection.md)
  - [planning-specification-feature-specification.md](../../../docs/planning/specification/templates/planning-specification-feature-specification.md)

- `product_scope` → `ui_required`: レビュー済み仕様はPBIの目的を満たしており、UI設計へ進める。プレイヤーが出撃前に戦い方を比較・選択し、選択した兵装で戦い、次回も同じ装備から再開できることを重視する。 今回の範囲は兵科0001の標準マシンガンと0002のレーザー。受け入れ条件14件をすべて必須とし、タスク16件を維持する。初回は0001の保存成功をもって確定とする。保存失敗時は直前の有効な確定状態を維持し、無効装備での出撃を禁止する。レーザーは継続命中を重視し、命中間隔未満の即時ダメージを認めない。レビュー済みの命中計算と設定制約を採用する。 UI設計とワイヤーフレームレビューは必須。兵科一覧・詳細・出撃トップで閲覧中と確定済みを区別し、決定・戻る操作、全身プレビュー、装備と性能の切り替え、保存失敗時の再試行、無効装備時の出撃制限を確認する。戦闘HUDでは残弾とエネルギー残量、装填進行、装填完了後の押し直し案内を確認する。 兵科0003・0004、追加武器、戦闘中の兵科変更は将来対応。報酬による強化処理はPBI-0003に委ね、強化結果を帰還時と次戦に反映する要件は残す。セーブ全体が読み取れない場合の復旧方法は保留とし、復旧不能のリスクが残る。 性能の採用値、BeamProjectileの適合性、装備追従、保存・復元の実動作は未確認。後続工程でUnity検証、同一任務での比較試射、必須レビューとQAを実施する。現時点で進行を妨げる追加判断はなく、実装品質の合格判定は行っていない。
  - [README.md](README.md)
  - [pbi.json](pbi.json)
  - [kickoff.md](kickoff.md)
  - [planning-game-design-sample-game-class-selection.md](../../../docs/planning/game-design/features/sample-game/planning-game-design-sample-game-class-selection.md)
  - [planning-specification-sample-game-class-selection.md](../../../docs/planning/specification/features/sample-game/planning-specification-sample-game-class-selection.md)

- `ui_design` → `ready`: 兵科選択の画面設計とワイヤーフレームを作成しました。受け入れ条件14件とタスク16件を確認し、閲覧中と確定済みの区別、全身プレビュー、武器別性能、保存失敗・無効装備、戦闘HUDの状態と操作案内を整理しました。ワイヤーフレームレビューへ進めます。セーブ全体が読み取れない場合の復旧方法は未決定です。性能値と実機での操作・表示は未検証です。Unity実装、製品アセット、PBI管理ファイルは変更していません。
  - [planning-specification-sample-game-class-selection-wireframes.md](../../../docs/planning/specification/features/sample-game/planning-specification-sample-game-class-selection-wireframes.md)

- `wireframe_review` → `changes_requested`: 判定は画面設計への差し戻しです。受け入れ条件14件とタスク16件を照合しました。兵科の比較・確定、武器別の性能表示、無効装備、戦闘HUDは機能仕様と整合しています。以下の2点は実装時に判断が残ります。 1. 出撃トップの初期保存中・失敗時（ワイヤーフレーム18、89～90行、機能仕様22、28行） 出撃不可と再試行は定義されていますが、兵科選択への遷移と確定操作の可否が不明です。初期保存と兵科変更の保存が競合しないよう、初期化中・失敗時に受け付ける操作と成功後のフォーカスを明記してください。 2. 兵科情報の保存中（ワイヤーフレーム17、71、91～92行、機能仕様25、29行） 二重決定と背面操作は禁止されていますが、手前の「戻る」ボタンとBackの扱いが未定義です。保存中の戻る操作の可否を明記してください。許可する場合は、画面を閉じた後に成功・失敗した際の表示、確定印、再試行の導線も定義してください。 いずれも画面設計の修正事項です。現時点で機能仕様の変更やプロダクトオーナーの追加判断は不要です。 未確認事項は実機での入力機器切り替え、フォーカス復元、文字切れ、全身像と装備欄の重なり、装填完了時の操作案内です。セーブ全体が読めない場合の復旧方法は引き続き保留です。文書・実装・PBI管理ファイルは変更していません。
  - [README.md](README.md)
  - [pbi.json](pbi.json)
  - [planning-specification-sample-game-class-selection.md](../../../docs/planning/specification/features/sample-game/planning-specification-sample-game-class-selection.md)
  - [planning-specification-sample-game-class-selection-wireframes.md](../../../docs/planning/specification/features/sample-game/planning-specification-sample-game-class-selection-wireframes.md)
  - [planning-specification-sample-game-ui-flow.md](../../../docs/planning/specification/features/sample-game/planning-specification-sample-game-ui-flow.md)
  - [art-direction-sample-game-art-concept.md](../../../docs/art/direction/features/sample-game/art-direction-sample-game-art-concept.md)
  - [art-direction-sample-game-ui-design-guidelines.md](../../../docs/art/direction/rules/sample-game/art-direction-sample-game-ui-design-guidelines.md)

- `ui_design` → `ready`: 差し戻し2件を修正し、再レビュー可能な状態にしました。初期保存中・失敗時の操作制限、再試行と成功後のフォーカス、兵科変更の保存中に「戻る」とBackを無効にする動作を明記しました。受け入れ条件14件とタスク16件を確認し、機能仕様は変更していません。セーブ全体が読めない場合の復旧方法は未決定です。実機での入力・表示は未検証です。
  - [planning-specification-sample-game-class-selection-wireframes.md](../../../docs/planning/specification/features/sample-game/planning-specification-sample-game-class-selection-wireframes.md)

- `wireframe_review` → `passed`: 判定は通過です。受け入れ条件14件とタスク16件を確認し、前回の差し戻し2件が解消されているため、クラス設計・実装へ進めます。 1. 出撃トップ（ワイヤーフレーム87、100～101行） 初期保存中・失敗時の出撃と兵科変更の禁止、再試行、タイトルへの復帰、保存成功後のフォーカスが明確になりました。 2. 兵科情報（87、102～103行） 保存中は「戻る」とBackを含む入力を停止し、成功時は一覧を更新、失敗時は従来の確定状態を維持して再試行できることを確認しました。 3. 兵科選択・装備欄・戦闘HUD 閲覧中と確定済みの区別、全身プレビュー、武器別の性能と単位、無効装備の出撃制限、装填進行とレーザーの押し直し案内は機能仕様と整合しています。 修正必須箇所はありません。実機での入力機器切り替え、フォーカス復元、文字切れ、全身像と装備欄の重なり、装填完了時の案内は後続工程で確認してください。セーブ全体が読めない場合の復旧方法は引き続き保留ですが、今回の設計通過を妨げません。文書・実装・PBI管理ファイルは変更していません。
  - [README.md](README.md)
  - [pbi.json](pbi.json)
  - [planning-specification-sample-game-class-selection.md](../../../docs/planning/specification/features/sample-game/planning-specification-sample-game-class-selection.md)
  - [planning-specification-sample-game-class-selection-wireframes.md](../../../docs/planning/specification/features/sample-game/planning-specification-sample-game-class-selection-wireframes.md)
  - [planning-specification-sample-game-ui-flow.md](../../../docs/planning/specification/features/sample-game/planning-specification-sample-game-ui-flow.md)
  - [art-direction-sample-game-art-concept.md](../../../docs/art/direction/features/sample-game/art-direction-sample-game-art-concept.md)
  - [art-direction-sample-game-ui-design-guidelines.md](../../../docs/art/direction/rules/sample-game/art-direction-sample-game-ui-design-guidelines.md)

- `class_design` → `ready`: クラス設計書と検証方針を作成しました。レビュー済みの機能仕様・画面設計、受け入れ条件14件、タスク16件を照合し、クラスの責務、所属アセンブリ、主要API、保存・復元、戦闘連携、解放手順を整理しました。既存のアセンブリ参照検査と文書リンクの確認は完了しています。設計レビューへ進めます。旧PlayerPrefsからの移行は新規扱いとする案を明記しました。性能の採用値、BeamProjectileの適合性、装備追従、保存・復元の実動作は未検証です。セーブ全体の破損時の復旧方法は保留です。実装とPBI管理ファイルは変更していません。
  - [dev-design-sample-game-class-selection-class-design.md](../../../docs/develop/design/features/sample-game/dev-design-sample-game-class-selection-class-design.md)

- `class_design_review` → `changes_requested`: 判定はクラス設計への差し戻しです。受け入れ条件14件とタスク16件を照合しました。兵科の確定・復元、レーザーの命中計算、装填、HUDの基本設計はレビュー済み仕様と整合しています。以下の3点は実装担当に主要な判断が残ります。 1. 初期保存と画面表示の順序（設計51、74～75行、画面設計87、100～101行） 現行のOutGameSessionNode.cs 47～61行はSessionUseCase.LoadAsyncの完了後に初期化・有効化します。設計では復元と初期保存をLoadAsyncから開始しながら、保存完了を待たずトップを表示するとしています。保存処理をどの段階で開始し、誰が完了・取消を管理し、表示前に完了した結果をどう反映するかを明記してください。 2. 戦闘ロード失敗時の復帰契約（設計55、87～89、102行） 設計では出撃準備に失敗を返しますが、現行のAppNavigator.Battle.cs 16～25行は例外を記録して正常終了し、条件付きで任務選択を復元します。失敗を受け取る型とAPI、復帰先、入力再開、途中生成物の解放順を定義してください。ロード失敗後に同じ兵装で再出撃できることも検証対象に加えてください。 3. 強化済み性能の取得と保持（設計45、54、68、74行、機能仕様10行） EquipmentCatalogが最新の強化補正を取り込む方針はありますが、取得元と受け渡し契約がなく、LoadoutSaveDataの定義にも強化情報がありません。PBI-0003との境界として、補正値の所有者、帰還時の取得API、兵科変更保存時に強化情報を保持する方法を明記してください。強化付与処理自体は今回の対象外です。 機能仕様・画面設計の変更が必要という根拠はありません。人の判断が必要な事項は、旧PlayerPrefsの兵科を新規扱いとする案の採否です。セーブ全体の破損時の復旧方法は引き続き保留です。性能の採用値、BeamProjectileの適合性、装備追従、永続化の実動作は後続工程での確認事項です。文書・実装・PBI管理ファイルは変更していません。
  - [README.md](README.md)
  - [pbi.json](pbi.json)
  - [dev-design-sample-game-class-selection-class-design.md](../../../docs/develop/design/features/sample-game/dev-design-sample-game-class-selection-class-design.md)
  - [planning-specification-sample-game-class-selection.md](../../../docs/planning/specification/features/sample-game/planning-specification-sample-game-class-selection.md)
  - [planning-specification-sample-game-class-selection-wireframes.md](../../../docs/planning/specification/features/sample-game/planning-specification-sample-game-class-selection-wireframes.md)
  - [dev-design-class-design.md](../../../docs/develop/design/templates/dev-design-class-design.md)
  - [dev-design-guidelines.md](../../../docs/develop/design/rules/dev-design-guidelines.md)
  - [dev-architecture-sample-game-class-interactions.md](../../../docs/develop/architecture/checklists/sample-game/dev-architecture-sample-game-class-interactions.md)
  - [OutGameSessionNode.cs](../../../Assets/SampleGame/Scripts/Runtime/OutGame/Lifecycle/Node/OutGameSessionNode.cs)
  - [AppNavigator.Battle.cs](../../../Assets/SampleGame/Scripts/Runtime/Common/Lifecycle/AppNavigator.Battle.cs)
  - [SortieUseCase.cs](../../../Assets/SampleGame/Scripts/Runtime/OutGame/Application/SortieUseCase.cs)

- `retrospective` → `blocked`: ## 振り返り — PBI-0001 兵科選択 ### 終了判断 修正上限2回に達したため保留。再開候補は class_design。受け入れ条件14件とトップレベルのタスク16件を確認した。機能仕様と画面設計は再レビューを通過したが、クラス設計の指摘3件が残っている。全タスクは todo で、実装品質と受け入れ条件の達成は未確認。 ### 問題と根拠 1. 保存処理の境界条件が工程をまたいで繰り返し不足した。機能仕様では初回確定と保存失敗、画面設計では保存中の操作制限とフォーカス、クラス設計では保存開始と画面表示の順序が指摘された。各工程で確認する観点が異なり、前工程の判断を次工程の責務や処理順まで追跡できていなかった。 2. 数値設定の成立条件が初稿で不足した。レーザーの照射時間と命中間隔の組み合わせによってはダメージが発生しない。境界値、処理順、端数処理を具体例で補い、再レビューで解消した。 3. 現行実装と設計案の接続に未解決事項が残った。OutGameSessionNode の初期化順序、AppNavigator の戦闘ロード失敗時の処理と設計案に差がある。さらに、キックオフで合意した強化結果の反映について、PBI-0003とのデータ所有・取得・保持方法が未定義である。 4. 機能仕様3件、画面設計2件の指摘は各1回の修正で解消したが、累計2回の修正で上限に達し、クラス設計の修正に進めなかった。今回の履歴だけでは上限値自体の妥当性は判断できない。 ### 改善案と次回の確認方法 **優先度1 — クラス設計の未解決事項を解消する** 初期保存の開始・完了・取消の管理者、表示前に完了した場合の反映方法、戦闘ロード失敗の通知API・復帰先・入力再開・解放順、強化補正の所有者と取得・保持方法を設計に明記する。旧PlayerPrefsの兵科を新規扱いとする案は人の判断を得る。次回は設計再レビューで3件の解消を確認し、実装後に保存完了の前後関係、ロード失敗後の同一兵装での再出撃、兵科変更後の強化値保持を検証する。 **優先度2 — 状態遷移を工程間で引き継ぐ** 仕様・画面・クラス設計のテンプレートに共通の状態遷移表を設けることを提案する。初回、処理中、成功、失敗、取消、再試行、無効データについて、確定値、表示、許可入力、処理主体、復帰先を対応付ける。次回は初回レビュー前に未定義欄を確認し、保存関連の差し戻しが今回の3工程から減ったかを比較する。 **優先度3 — 境界値と既存APIの照合を前倒しする** 仕様チェックリストに最小値・同時発生・端数の計算例を、設計チェックリストに現行APIの呼び出し順・失敗通知・解放責務・他PBIとの受け渡しを追加することを提案する。次回は初回レビューで数値条件の不足と既存APIとの不整合の指摘件数を記録する。今回有効だった具体例による再検算は継続する。 **優先度4 — 修正上限の運用を評価する** 工程別の差し戻し回数、解消件数、上限到達時の未解決件数を複数PBIで集計し、工程別に修正回数を管理する案の必要性を検討する。必須レビューと品質基準は維持し、上限変更は運用責任者の判断に委ねる。 ### 未確認事項 セーブ全体の破損時の復旧方法は保留。BeamProjectileの適合性、装備追従、保存・復元、入力と表示、武器性能の比較試射、Unity上の動作およびQAは未検証。前回の読み取り障害は今回再現しておらず、今回の停止原因とは認定しない。 ファイルの編集、改善案の適用、工程の再開は行っていない。
  - [README.md](README.md)
  - [pbi.json](pbi.json)
  - [kickoff.md](kickoff.md)
  - [planning-game-design-sample-game-class-selection.md](../../../docs/planning/game-design/features/sample-game/planning-game-design-sample-game-class-selection.md)
  - [planning-specification-sample-game-class-selection.md](../../../docs/planning/specification/features/sample-game/planning-specification-sample-game-class-selection.md)
  - [planning-specification-sample-game-class-selection-wireframes.md](../../../docs/planning/specification/features/sample-game/planning-specification-sample-game-class-selection-wireframes.md)
  - [dev-design-sample-game-class-selection-class-design.md](../../../docs/develop/design/features/sample-game/dev-design-sample-game-class-selection-class-design.md)
  - [OutGameSessionNode.cs](../../../Assets/SampleGame/Scripts/Runtime/OutGame/Lifecycle/Node/OutGameSessionNode.cs)
  - [AppNavigator.Battle.cs](../../../Assets/SampleGame/Scripts/Runtime/Common/Lifecycle/AppNavigator.Battle.cs)
  - [retrospective.md](retrospective.md)

- `class_design` → `ready`: クラス設計書と検証方針を更新し、差し戻し3件に対応しました。初期保存の開始・完了・取消、戦闘ロード失敗時の復帰と再出撃、PBI-0003との強化値の受け渡しと保持を明記しました。最新の合意に従い、旧兵科キーのみ削除して戦績を維持します。アセンブリ参照検査と文書リンクの確認を完了し、設計再レビューへ進めます。Unity上の動作、装備追従、BeamProjectileの適合性、性能値は未検証です。セーブ全体の破損時の復旧方法は保留です。実装とPBI管理ファイルは変更していません。
  - [dev-design-sample-game-class-selection-class-design.md](../../../docs/develop/design/features/sample-game/dev-design-sample-game-class-selection-class-design.md)

- `class_design_review` → `changes_requested`: 判定はクラス設計への差し戻しです。受け入れ条件14件とタスク16件を照合しました。前回指摘した初期保存の開始順序、戦闘ロード失敗時の復帰、強化値の取得・保持は設計に反映されています。旧兵科キーの扱いも最新の合意と一致しています。 修正必須事項は1件です。 保存の置換完了と取消の判別（設計49～50、77、93、99、142行） 設計は置換前の取消を未確定、置換後の取消を成功として扱います。しかし現行のLocalSave.SaveAsyncは、ファイル置換を実行するRunOnThreadPoolにも取消トークンを渡しています（LocalSave.cs 102～114、399～417行）。導入済みUniTaskは処理実行後にも取消を検査するため（UniTask.Run.cs 82～87行）、置換済みでも取消例外が発生し得ます。現行APIの例外だけでは置換前後を判別できず、保存ファイルと確定状態が食い違う可能性があります。 置換成功を判別できる契約と、その判定を担当する型を明記してください。置換直後から非同期処理の復帰までに取消が発生するケースも検証対象に加え、保存値・確定状態・再入場後の表示が一致することを確認できるようにしてください。 機能仕様・画面設計の変更や、現時点でのプロダクトオーナーの追加判断は不要です。セーブ全体の破損時の復旧方法は引き続き保留です。性能の採用値、BeamProjectileの適合性、装備追従、永続化と戦闘復帰の実動作は未検証です。文書・実装・PBI管理ファイルは変更していません。
  - [README.md](README.md)
  - [pbi.json](pbi.json)
  - [dev-design-sample-game-class-selection-class-design.md](../../../docs/develop/design/features/sample-game/dev-design-sample-game-class-selection-class-design.md)
  - [planning-specification-sample-game-class-selection.md](../../../docs/planning/specification/features/sample-game/planning-specification-sample-game-class-selection.md)
  - [planning-specification-sample-game-class-selection-wireframes.md](../../../docs/planning/specification/features/sample-game/planning-specification-sample-game-class-selection-wireframes.md)
  - [dev-design-class-design.md](../../../docs/develop/design/templates/dev-design-class-design.md)
  - [dev-design-guidelines.md](../../../docs/develop/design/rules/dev-design-guidelines.md)
  - [dev-architecture-sample-game-class-interactions.md](../../../docs/develop/architecture/checklists/sample-game/dev-architecture-sample-game-class-interactions.md)
  - [OutGameSessionNode.cs](../../../Assets/SampleGame/Scripts/Runtime/OutGame/Lifecycle/Node/OutGameSessionNode.cs)
  - [AppNavigator.Battle.cs](../../../Assets/SampleGame/Scripts/Runtime/Common/Lifecycle/AppNavigator.Battle.cs)
  - [LocalSave.cs](../../../Packages/com.daitokuamy.gameframework/Scripts/Runtime/Common/Save/LocalSave.cs)
  - [packages-lock.json](../../../Packages/packages-lock.json)

- `class_design` → `ready`: クラス設計書と検証方針を更新し、保存の置換成功と取消を判別する契約を明記しました。LocalSave が取消受付と置換成功を判定し、Repository が結果を SaveOutcome に変換する設計です。置換直後から非同期処理の復帰までに取消が発生する回帰テストも追加しました。受け入れ条件14件、タスク16件との整合、アセンブリ参照、文書リンクを確認し、設計再レビューへ進めます。基盤の変更とUnity上の動作は未実装・未検証です。セーブ全体の破損時の復旧方法は引き続き保留です。PBI管理ファイルは変更していません。
  - [dev-design-sample-game-class-selection-class-design.md](../../../docs/develop/design/features/sample-game/dev-design-sample-game-class-selection-class-design.md)

- `class_design_review` → `passed`: 判定は通過です。最新の合意事項、受け入れ条件14件、タスク16件を照合し、実装を妨げる設計上の不足はありません。 前回の指摘は解消されています。設計49～51、82～86行で、LocalSaveが取消受付の最終地点と置換成功を判定し、RepositoryがSaveOutcomeへ変換する契約が明確になりました。現行LocalSave.csの110～114行にある置換後の取消リスクに対して、基盤側の変更方針も明記されています。設計155～156行では、置換直後から非同期処理の復帰までに取消が発生する場合も、保存値・確定状態・再入場後の表示の一致を検証できます。 初期保存の開始順序、戦闘ロード失敗時の復帰と解放、強化値の保持、旧兵科キーのみの削除も仕様と整合しています。機能仕様・画面設計への差し戻しや、現時点での追加の人判断は不要です。 未確認事項は基盤変更後の回帰テスト、Unity上の保存・復元と戦闘復帰、BeamProjectileの適合性、装備追従、性能値の調整です。セーブ全体の破損時の復旧方法は引き続き保留です。今回は設計の通過判定であり、実装品質は未検証です。文書・実装・PBI管理ファイルは変更していません。
  - [README.md](README.md)
  - [pbi.json](pbi.json)
  - [dev-design-sample-game-class-selection-class-design.md](../../../docs/develop/design/features/sample-game/dev-design-sample-game-class-selection-class-design.md)
  - [planning-specification-sample-game-class-selection.md](../../../docs/planning/specification/features/sample-game/planning-specification-sample-game-class-selection.md)
  - [planning-specification-sample-game-class-selection-wireframes.md](../../../docs/planning/specification/features/sample-game/planning-specification-sample-game-class-selection-wireframes.md)
  - [dev-design-class-design.md](../../../docs/develop/design/templates/dev-design-class-design.md)
  - [dev-design-guidelines.md](../../../docs/develop/design/rules/dev-design-guidelines.md)
  - [README.md](../../../docs/develop/architecture/README.md)
  - [README.md](../../../docs/develop/architecture/rules/sample-game/README.md)
  - [dev-architecture-sample-game-class-interactions.md](../../../docs/develop/architecture/checklists/sample-game/dev-architecture-sample-game-class-interactions.md)
  - [OutGameSessionNode.cs](../../../Assets/SampleGame/Scripts/Runtime/OutGame/Lifecycle/Node/OutGameSessionNode.cs)
  - [LocalSave.cs](../../../Packages/com.daitokuamy.gameframework/Scripts/Runtime/Common/Save/LocalSave.cs)

- `implement` → `ready`: 兵科0001・0002の選択、保存・復元、装備切り替え、レーザー照射、HUD、戦闘用Prefabとプレビューを実装しました。Unityでコンパイル成功、SampleGame 25件、LocalSave 10件のテストが通過しました。同一任務で両兵科の出撃と撤退後の復元、旧兵科キーのみの削除も確認しました。 性能値と強化補正は仮設定です。ビルド後の再起動、保存・戦闘ロード失敗時の画面復帰、全モーションでの装備干渉、武器バランスは未検証です。PlayMode停止時にAudioConductorの参照エラーが一度発生しました。 最初の試射で通常戦績に加算された2撃破分は差し引きましたが、開始前の値との照合はできていません。以後の検証は保存先を分離し、終了後に通常設定へ戻しました。PBI管理ファイルは変更していません。
  - [dev-testing-sample-game-class-selection.md](../../../docs/develop/testing/features/sample-game/dev-testing-sample-game-class-selection.md)
  - [LoadoutModel.cs](../../../Assets/SampleGame/Scripts/Runtime/Common/Domain/LoadoutModel.cs)
  - [LoadoutSaveRepository.cs](../../../Assets/SampleGame/Scripts/Runtime/Common/Infrastructure/LoadoutSaveRepository.cs)
  - [EquipmentCatalog.cs](../../../Assets/SampleGame/Scripts/Runtime/Common/Core/EquipmentCatalog.cs)
  - [SortieUseCase.cs](../../../Assets/SampleGame/Scripts/Runtime/OutGame/Application/SortieUseCase.cs)
  - [LaserModel.cs](../../../Assets/SampleGame/Scripts/Runtime/Battle/Domain/LaserModel.cs)
  - [WeaponModel.cs](../../../Assets/SampleGame/Scripts/Runtime/Battle/Domain/WeaponModel.cs)
  - [dat_gameplay_battle_weapon_table.gftable](../../../Assets/SampleGame/Gameplay/Table/dat_gameplay_battle_weapon_table.gftable)
  - [dat_gameplay_battle_laser_table.gftable](../../../Assets/SampleGame/Gameplay/Table/dat_gameplay_battle_laser_table.gftable)
  - [dat_gameplay_battle_machine_gun_table.gftable](../../../Assets/SampleGame/Gameplay/Table/dat_gameplay_battle_machine_gun_table.gftable)
  - [pfb_act_chr_0002_00.prefab](../../../Assets/SampleGameAssets/Actor/Character/0002/Prefabs/pfb_act_chr_0002_00.prefab)
  - [pfb_act_wpn_0002_00.prefab](../../../Assets/SampleGameAssets/Actor/Weapon/0002/Prefabs/pfb_act_wpn_0002_00.prefab)
  - [LoadoutModelTests.cs](../../../Assets/SampleGame/Scripts/Tests/Editor/LoadoutModelTests.cs)
  - [WeaponModelTests.cs](../../../Assets/SampleGame/Scripts/Tests/Editor/WeaponModelTests.cs)
  - [BeamProjectileTests.cs](../../../Assets/SampleGame/Scripts/Tests/Editor/BeamProjectileTests.cs)
  - [LocalSave.cs](../../../Packages/com.daitokuamy.gameframework/Scripts/Runtime/Common/Save/LocalSave.cs)
  - [LocalSavePathValidationTests.cs](../../../Packages/com.daitokuamy.gameframework/Scripts/Tests/Runtime/LocalSavePathValidationTests.cs)

- `verify` → `blocked`: PBI-0001 の最新合意、受け入れ条件14件、タスク16件を確認しました。Unity 6000.7.0f1 で `unity command script recompile` は up_to_date を返し、コンパイルエラーは0件でした。`unity command test run` で SampleGame.Tests.Editor の Edit Mode 25件と埋め込み GameFramework の LocalSavePathValidationTests の Play Mode 10件がすべて通過し、失敗・スキップは0件でした。ビームの照準追従と停止、レーザーの命中と装填、保存ファイル置換前後の取消を確認しました。Unity の AssetDatabase で武器・レーザー・マシンガンのテーブルが読み込まれており、武器マスターの装備対象・初期所持設定は初期装備定数と一致しました。 通常の兵装保存と戦績に影響しない試射環境を今回の検証では確立できなかったため、受け入れ判定は保留です。両兵科での出撃・撤退後の復元と旧兵科キーのみの削除は実装工程の記録で確認しました。ビルドしたアプリの再起動、勝敗後の復元、保存失敗時の画面操作、戦闘ロード失敗後の再出撃、全モーションでの装備追従、HUD・入力機器別の表示、同一任務での武器バランスは未確認です。戦闘中の Play Mode 停止時に発生した AudioConductor の MissingReferenceException は過去のログにあり、今回のテスト中に新規エラーはありませんでした。戦闘終了時の再現有無は未確認です。
  - [pbi.json](pbi.json)
  - [dev-testing-sample-game-class-selection.md](../../../docs/develop/testing/features/sample-game/dev-testing-sample-game-class-selection.md)
  - [BeamProjectileTests.cs](../../../Assets/SampleGame/Scripts/Tests/Editor/BeamProjectileTests.cs)
  - [WeaponModelTests.cs](../../../Assets/SampleGame/Scripts/Tests/Editor/WeaponModelTests.cs)
  - [LoadoutModelTests.cs](../../../Assets/SampleGame/Scripts/Tests/Editor/LoadoutModelTests.cs)
  - [LocalSavePathValidationTests.cs](../../../Packages/com.daitokuamy.gameframework/Scripts/Tests/Runtime/LocalSavePathValidationTests.cs)

- `retrospective` → `blocked`: ## PBI-0001 兵科選択の振り返り ### 終了判断 受け入れ判定は保留。再開候補は `verify`。クラス設計は再レビューを通過し、実装工程まで進んだ。今回は、検証工程で通常の兵装保存・旧兵科キー・戦績に影響しない試射環境を確立できず、実機での受け入れ確認が残った。`pbi.json` の最新合意では、新規セーブを兵科0001で初期化し、旧キー `SignalBreak.Role` だけを削除して戦績を維持する。受け入れ条件は14件、トップレベルのタスクは16件で、管理上はすべて `todo`。 ### 問題と根拠 1. **試射環境の分離を検証工程で再現できなかった。** 実装工程の初回試射で通常戦績に2撃破が加算された。差し引きは行われたが、事前値との照合はできていない。その後、兵装保存・旧兵科キー・戦績を分離した再試射で、両兵科の出撃と撤退後の復元、旧キーの削除、テスト用戦績の維持が記録された。`verify` では分離環境を確立できず、これらは実装工程の記録を参照した。分離環境を再現できなかった具体的な理由は未確認。 2. **保存の境界条件が工程をまたいで差し戻された。** 機能仕様では初回確定・保存失敗・無効装備、画面設計では保存中の入力とフォーカス、クラス設計では初期保存の開始順とファイル置換直後の取消が指摘された。特に置換直後は、旧APIの取消例外だけでは保存済みかを判別できなかった。クラス設計の戦闘ロード失敗時の復帰・解放、PBI-0003との強化値の受け渡しも再レビューまでに設計へ反映された。今回の修正回数は仕様1回、画面設計1回、クラス設計2回で、いずれも通過済み。 3. **自動テストで確認できた範囲と実機確認の間に未検証項目が残った。** `verify` ではコンパイルエラー0件、Edit Mode 25件とPlay Mode 10件が全件通過した。ビームの照準追従と停止、レーザーの命中・装填、保存ファイル置換前後の取消、武器マスターと初期装備の整合は確認済み。実装工程の試射は撤退後の復元を確認しており、ビルド後の再起動や勝敗後の復元は未確認。性能値と強化補正は仮設定。 ### 改善案と次回の確認方法 1. **優先度1 — 分離した試射環境を引き継げる手順にする。** 起動方法、兵装ファイルの場所、旧兵科キーと戦績の分離方法、初期データ、終了時の設定復元を検証手順に記載する。次回の `verify` では、別の担当者が手順から環境を用意し、通常の兵装ファイル・旧兵科キー・勝利数・撃破数・最高点の前後値が一致することを記録する。その環境で両兵科の切り替え、旧キーのみの削除、勝敗後とビルド再起動後の復元、保存失敗・取消時の画面操作、戦闘ロード失敗後の同一兵装での再出撃を確認する。 2. **優先度2 — 保存と復帰の状態遷移を設計間で対応付ける。** 初回・保存中・成功・失敗・取消・再試行・無効データごとに、確定値、表示、許可入力、処理主体、復帰先を仕様・画面・クラス設計で追えるようにする。設計の初回レビュー前に既存APIと依存ライブラリの完了・取消順、失敗時の途中生成物の解放、PBI間のデータ所有と受け渡しを照合する。次回は、置換直後の取消で保存値・確定状態・再入場時の表示が一致することを確認し、同じ論点が後工程で再度指摘された件数を記録する。 3. **優先度3 — 受け入れ条件ごとに証跡と残作業を引き継ぐ。** 条件番号とタスクIDに、ビルド、環境、操作、期待結果、実測結果を結び付け、実装時の試射と `verify` での再確認を区別して記録する。次回は14条件すべてについて証跡または未確認理由を確認し、全モーションでの装備追従、画面比率・入力機器ごとのHUDと案内、強化性能の帰還・次戦反映、同一任務での撃破時間と装填頻度の比較を補う。レーザーの境界値・同時発生・端数の計算例は、仕様の初回レビューから使う。 ### 未確認事項 戦闘中のPlay Mode停止時に記録された `AudioConductor` の `MissingReferenceException` は、今回の自動テストでは新規発生しておらず、通常の戦闘終了時に再現するかは未確認。セーブ全体が読めない場合の復旧方針は保留。残る実機確認、必須レビュー、QA、プロダクトオーナーの受け入れを経て完了を判定する。
  - [README.md](README.md)
  - [pbi.json](pbi.json)
  - [dev-testing-sample-game-class-selection.md](../../../docs/develop/testing/features/sample-game/dev-testing-sample-game-class-selection.md)
  - [README.md](../../../workflows/develop/README.md)
  - [retrospective.md](retrospective.md)
<!-- workflow-report:end -->
