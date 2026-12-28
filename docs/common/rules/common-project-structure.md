# ゲーム開発プロジェクトのフォルダ構成・資産管理規約

## 1. 目的

Unity のゲーム開発とアート制作を、AI と人間が同じ規約に従って進められるようにする。Codex に本資料を渡し、既存資産の探索、新規ファイルの配置、ワークフローの設計に利用する。

- ルート階層を増やしすぎない。
- 分類軸は planning / develop / art を基本とする。
- 同種の資産は同じ構造・命名規則で管理する。
- 知識、手順、役割、実行処理、工程、成果物を分離する。
- 共通リポジトリとの連携は本規約の対象外とする。

## 2. 全体構成

```text
GameProject/
├── README.md
├── AGENTS.md
├── .gitignore
├── .editorconfig
├── .codex/
│   ├── config.toml
│   └── agents/
├── .agents/
│   └── skills/
├── docs/
│   ├── planning/
│   ├── develop/
│   ├── art/
│   └── common/
│       └── rules/
├── backlog/
│   ├── sample-game/
│   └── game-framework/
├── notes/
│   ├── ai/
│   └── {member-name}/
├── tools/
│   ├── planning/
│   ├── develop/
│   ├── art/
│   └── common/
├── workflows/
│   ├── planning/
│   ├── develop/
│   └── art/
├── art-source/
├── Assets/
├── Packages/
└── ProjectSettings/
```

これは目標構成であり、空フォルダをすべて先行作成する必要はない。既存プロジェクトの移動・改名は影響を確認してから行う。common は領域横断資産が必要な場合に利用する。

| 配置先 | 責務 |
|---|---|
| README.md | プロジェクト概要、導入、利用方法 |
| AGENTS.md | AI が守る入口の規約、参照先、禁止事項 |
| .codex | Codex 固有の設定と Agent 定義 |
| .agents/skills | AI が実行する作業手順 |
| docs | 正式な知識、規約、仕様、設計、品質条件 |
| backlog | 対象別の PBI、個別タスク、進捗、振り返り。PBI から docs の正式な仕様や設計を参照する |
| notes | 作成者別の未整理情報、調査、メモ |
| tools | 実行可能な処理 |
| workflows | 工程、遷移、実行条件 |
| art-source | アート制作の実データ・編集用原本 |
| Assets / Packages / ProjectSettings | ルート直下の Unity プロジェクト構成 |

### 基本フォルダの README

基本フォルダを作成するときは、直下に `README.md` を置く。対象は `docs/`、`backlog/`、`notes/`、`tools/`、`workflows/`、`art-source/` などの管理用フォルダと、各領域・カテゴリ・文書種別の固定フォルダ。Unity の `Assets/`、`Packages/`、`ProjectSettings/` は既存の Unity プロジェクト規約に従う。

- フォルダの用途と、置くファイルの種類を示す。
- 新規ファイルを追加する際の配置ルールと、必要な確認事項を示す。
- ファイル名・サブフォルダ名の命名規則を、必要に応じて例とともに示す。
- 上位の共通ルールや関連する規約は参照先を示し、その場所固有のルールを記載する。

固定階層より下のフォルダには、個別の配置ルールや命名規則を案内する必要がある場合に `README.md` を置く。

## 3. 分類体系

| 分類 | 対象 |
|---|---|
| planning | 企画、ゲームルール、機能仕様 |
| develop | アーキテクチャ、データ・クラス設計、実装、テスト |
| art | アートディレクション、イラスト、3D、テクスチャ、アニメーション |
| common | 複数領域に共通する規約・ツール・Agent・Skill。必要時のみ |

Docs の基本領域は最初の3つとし、領域横断の規約は `docs/common/rules/` に置く。Tools・Workflows はフォルダで分類する。Agents と本ガイドラインに沿って管理する Skills は、フラットな配置と名前のプレフィックスで分類する。新しい領域は既存分類で表現できない場合に限り検討する。

## 4. Docs

### 4.1 サブカテゴリ

```text
docs/
├── planning/
│   ├── concept/
│   ├── game-design/
│   └── specification/
├── develop/
│   ├── architecture/
│   ├── design/
│   ├── coding/
│   ├── unity/
│   └── testing/
└── art/
    ├── direction/
    ├── asset-management/
    ├── illustration/
    ├── modeling/
    ├── texturing/
    └── animation/
```

サブカテゴリ名は初期案。必要に応じて追加する。各カテゴリの直下は次節の共通構成に揃える。

### 4.2 共通の内部構造

```text
docs/{domain}/{category}/
├── rules/
├── checklists/
├── templates/
├── profiles/
└── features/
```

カテゴリ直下の分類は共通とし、必要なフォルダだけ作成する。各フォルダ内の分け方は、対象や文書の量に応じて決めてよい。

| 種別 | 内容 |
|---|---|
| rules | 規約、ガイドライン、判断基準、理由、OK/NG 例 |
| checklists | 規約に基づく実装・レビュー時の確認項目 |
| templates | 成果物の雛形、必須項目、記述形式、記入例 |
| profiles | 対象別の設定値、品質条件、制約。機械可読な YAML 等も可 |
| features | プロジェクトで使う機能仕様書・設計書。複数機能に共通する内容は common/ にまとめてもよい |

```text
docs/develop/design/
├── rules/
│   └── dev-design-class-design.md
├── checklists/
│   └── dev-design-class-review.md
├── templates/
│   └── dev-design-class-description.md
└── features/
    ├── common/
    │   └── dev-design-common-error-recovery.md
    └── mission-selection/
        └── dev-design-mission-selection-class-design.md
```

チェックリストは、実装やレビューで一緒に確認する作業の単位で分け、対象作業が分かる名前を付ける。一つのチェックリストから複数の規約を参照してよい。規約変更時は、関連するチェックリスト・テンプレート・Skill の整合性を確認する。例えば、アセンブリを分割する基準は rules/ に置き、ミッション選択機能のクラス設計書は features/ に置く。

チェックリストは単体で読める Markdown ファイルにする。各ファイルに適用条件、参照する規約、確認項目を記載する。`checklists/README.md` には対象、使う場面、ファイルへのリンクを載せる。AI はレビュー対象の領域・カテゴリの一覧から該当するチェックリストを探し、適用条件を確認してから使う。


### 4.3 文書ファイルの命名

- `docs/` に追加する Markdown 文書は、主題が分かる小文字の kebab-case とし、拡張子は `.md` にする。フォルダの案内・索引ファイルは `README.md` とする。
- ファイル名は `{領域}-{カテゴリ}-{対象}-{主題}.md` の順とする。領域名は `planning`、`dev`（`develop/`）、`art`、`common` を使う。カテゴリや対象がない場合は該当部分を省く。例えば `common-project-structure.md` や `dev-architecture-sample-game-class-interactions.md` とする。
- `rules/` や `checklists/` など文書種別を表すフォルダ名は、ファイル名に含めない。チェックリストの主題には確認する作業を使う。例えば C# の項目は `dev-coding-csharp.md` とする。
- 既存文書を改名する場合は、索引、関連文書、Agent や Skill などからの参照も更新する。

### 4.4 Profiles

```text
docs/art/modeling/profiles/
├── prop.yaml
├── humanoid.yaml
└── environment.yaml
```

Profile は制作対象の条件を定義する。例えばポリゴン数、テクスチャ解像度、マテリアル数、リギング、LOD、ピボット等。Workflow から参照することで、同一工程を異なる品質条件で実行できる。

```yaml
# 例示値。正式な品質基準ではない。
maxTriangles: 3000
maxMaterials: 1
textureSize: 1024
rigging: false
pivot: BottomCenter
```

Profile に最大試行回数、タイムアウト、モデル選択等の実行制御設定を入れない。ルートに profiles/ を作らない。

## 5. Notes

```text
notes/
├── ai/
└── {member-name}/
```

作成者単位で管理する。AI の調査・検討メモは notes/ai/、人間のメモは本人のフォルダへ置く。内部構造や書式は原則自由。正式に採用した知識・仕様は docs に反映する。Notes を正式な規約の代わりにしない。旧 .ai/docs のような AI 専用の知識階層は新設しない。

## 6. Tools

```text
tools/
├── planning/
├── develop/
│   ├── unity/
│   └── code/
├── art/
│   ├── image/
│   ├── mesh/
│   ├── tripo/
│   └── blender/
└── common/
```

下位分類は例。Tool は画像比較、メッシュ検証、Unity コンパイル、テスト実行などの具体的な処理を担当する。Python を主な候補とするが、言語は限定しない。Unity 内部で動作する Editor 拡張は Assets/Editor/Automation/ 等に置き、必要に応じて外部 Tool から呼び出す。

- Tool は可能な限り単独で実行可能にする。
- 入出力と失敗条件を明確にし、機械判定できる結果（終了コード、JSON 等）を返す。
- Workflow の進行状態や次工程の判断を Tool に持たせない。
- 既存 CLI や MCP で十分な場合は不要なラッパーを作らない。
- Skill は Tool の利用方法を説明し、実行処理を重複実装しない。

## 7. Agents と Skills

### 7.1 配置と命名

```text
.codex/agents/
├── planning-planner.toml
├── develop-designer.toml
├── develop-programmer.toml
├── develop-tester.toml
├── develop-reviewer.toml
├── art-modeler.toml
└── common-researcher.toml

.agents/skills/
├── planning-specification/SKILL.md
├── develop-data-design/SKILL.md
├── develop-class-design/SKILL.md
├── develop-class-design-review/SKILL.md
├── develop-implementation/SKILL.md
├── develop-code-review/SKILL.md
├── art-modeling/SKILL.md
└── art-modeling-review/SKILL.md
```

Agent の命名形式は `{domain}-{role}` とする。本ガイドラインに沿って管理する Skill の命名形式は `{domain}-{task}` とする。どちらも小文字の kebab-case を使い、それぞれの名前空間内で一意にする。領域別の中間フォルダは設けない。

外部から取り込む Skill は、配布元の名前をそのまま使う。領域プレフィックスを適用する対象は、本ガイドラインに沿った手順として作成・管理する Skill とする。領域名で作業の範囲を示し、複数のプロジェクトで同じ名前を使えるようにする。

Skill 内部の補助資料やスクリプトは必要に応じて配置できるが、共用 Tool や正式な規約の複製は避ける。

### 7.2 責務

| 資産 | 責務 |
|---|---|
| Agent | 誰が作業するか。役割、権限、モデル、推論強度 |
| Skill | どう作業するか。手順、参照資料、Tool の利用、成果物形式 |
| Docs | 何を判断基準とするか |
| Tool | 具体的な処理を実行する |
| Workflow | 誰に何をどの順序で実行させるか |

同じ Reviewer Agent が複数のレビュー Skill を利用してよい。Agent を作業単位で無制限に増やさない。Agent 定義に規約や Skill の全文を複製しない。

### 7.3 呼び出しとモデル設定

必須工程は Workflow が実行を保証する。補助調査、既存コード分析、並列作業などは親 Agent がサブエージェントに委譲してよい。必須レビューの実施を親 Agent の任意判断に委ねない。

モデルと推論強度の設定方針は、Workflow の工程別上書き > Agent の標準設定 > Codex の全体設定。Skill・Docs にはモデルを固定しない。レビュー担当には必要に応じて読み取り専用権限を設定する。モデル名や設定キーの有効性、権限の上書き可否は利用中の Codex で確認する。Workflow が独立した Codex セッションを起動する場合は、Codex 内部のサブエージェントとは区別する。

## 8. Workflows

```text
workflows/
├── planning/
├── develop/
│   └── feature-development.yaml
└── art/
    └── modeling.yaml
```

Workflow は工程、Agent、Skill、Tool、入力・出力、検証、分岐、再試行、完了条件を定義する。実行エンジンは結果を読み取り、次工程を機械的に決定する。品質条件は Docs の Profile から参照する。

工程定義の YAML は領域別に置き、定義を読み込んで進行・分岐・再試行を管理する共通の実行処理は `workflows/` 直下に置く。各工程で呼び出す、単体実行可能な処理は `tools/` に置く。

```yaml
# 独自スキーマの構想例。Codex 標準の設定ではない。
steps:
  - id: specification
    agent: planning-planner
    skill: planning-specification
  - id: class-design
    agent: develop-designer
    skill: develop-class-design
    reasoning_effort: high
  - id: design-review
    agent: develop-reviewer
    skill: develop-class-design-review
  - id: implementation
    agent: develop-programmer
    skill: develop-implementation
  - id: implementation-review
    agent: develop-reviewer
    skill: develop-code-review
```

実際の Workflow では各工程の検証・失敗時の遷移・上限を明示する。最大試行回数等は実行制御側の設定とし、無制限に再試行しない。モデルや推論強度の段階的な引き上げも検討可能だが必須仕様ではない。

### 開発工程の基本案

仕様策定 → データ設計 → クラス設計 → 設計レビュー → テスト設計 → 実装 → コンパイル・テスト・実装レビュー → Unity 統合・動作確認 → 完了。

実装で解決できない設計上の問題は設計工程へ戻す。仕様変更が必要な場合は人間へ相談する。制作工程は例としてコンセプト → 多視点画像 → Tripo → Blender → 検証 → Unity 統合。Profile に応じて工程を分岐できるようにする。

## 9. 設計・レビュー資産の運用

クラス設計は実装担当が重要な設計判断を追加せず実装できる粒度を目指す。クラス名、サフィックス、責務・非責務、依存、所有状態、ライフサイクル、公開 API、処理フロー、失敗条件を明確にする。必要に応じて更新順・スレッド・性能条件を記述する。

サフィックスは単なる命名ではなくアーキテクチャ上の契約として扱う。例えば UseCase は他の UseCase を呼ばず、DomainModel や ViewModel が所有すべき状態を保持しない。詳細な許可依存や状態所有規則は rules/ に定義し、対応する確認項目は checklists/ に置く。

レビュー Skill は対象クラスを列挙し、該当する確認項目のすべてを確認する。結果は Pass / Fail / NotApplicable / Uncertain / NotChecked 等で記録し、根拠を付ける。NotApplicable は理由を必須とし、Uncertain・NotChecked を未解決のまま完了扱いにしない。機械的に判定可能なルールは Analyzer 等への移行を検討する。実装とレビューは可能な限り別セッションにする。

## 10. アート制作原本と Unity 資産

```text
art-source/                # 編集用原本・制作データ
Assets/              # ゲームで利用する資産
```

art-source/ はコンセプト画像、多視点画像、PSD、Blend ファイル、テクスチャ原本、アニメーション原本等を管理する。docs/art/ は制作ルール・品質条件・正式資料を管理する。Unity で使用する FBX、Prefab、Material 等は Unity プロジェクト内に配置する。art-source/ の詳細な下位構造、巨大ファイルの保存方式、Git LFS 等の採否は未決定。

## 11. 新規ファイルの配置判断表

| 追加するもの | 配置先の例 |
|---|---|
| ゲームの正式な機能仕様 | docs/planning/specification/features/ |
| 仕様書の書き方 | docs/planning/specification/rules/ |
| クラス設計書 | docs/develop/design/features/ |
| クラス設計の記述規約 | docs/develop/design/rules/ |
| クラス設計の雛形 | docs/develop/design/templates/ |
| UseCase の責務・依存規約 | docs/develop/architecture/rules/ |
| UseCase のレビュー観点 | docs/develop/architecture/checklists/ |
| Unity 固有のファイル・フォルダ命名規約 | docs/develop/unity/rules/ |
| 3D モデルの対象別品質条件 | docs/art/modeling/profiles/ |
| AI の調査メモ | notes/ai/ |
| メンバーの検討メモ | notes/{member-name}/ |
| コードレビュー担当の定義 | .codex/agents/develop-reviewer.toml |
| コードレビューの手順 | .agents/skills/develop-code-review/SKILL.md |
| Unity テスト実行スクリプト | tools/develop/unity/ |
| Blender の外部処理スクリプト | tools/art/blender/ |
| 機能開発の工程定義 | workflows/develop/ |
| 3D 制作の工程定義 | workflows/art/ |
| 編集用の .blend ファイル | art-source/ |
| ゲーム用 Prefab | Assets/ 配下の既存規約に従う |

追加前に既存の同種資産と命名を確認する。複数の役割を持つ内容は責務ごとに分離し、参照で接続する。既存分類で表現できるなら新規カテゴリを作らない。正式な配置先が未決定の場合は独断でルートフォルダを追加せず、提案する。

## 12. 未決定事項と Codex への引き継ぎ

- Workflow 実行エンジン本体の配置、実行設定の配置、CLI と YAML の正式スキーマ。
- 実行履歴、状態、ログ、中間成果物、ジョブ作業領域の配置と保持期間。
- tools/・workflows/・art-source/ の詳細な内部構造。
- Codex のバージョンに応じた Agent 設定、独立セッションの起動、モデル上書きの実装方法。
- 大容量アート原本のストレージと Git 管理方針。
- 各規約・確認項目・テンプレートの具体的な内容と Profile の実際の品質値。

本資料はフォルダ構成と責務分離の合意を整理したもので、エンジンや Codex 連携の実装済み仕様ではない。例示したファイル名・サブカテゴリ・YAML・品質値は必要に応じて調整する。Codex はまず既存リポジトリを確認し、合意済みの構成を尊重すること。未決定事項を確定済みと扱わず、実装や移行に必要な判断はユーザーに提示すること。
