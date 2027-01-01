# GameFramework / SampleGame

GameFramework は Unity 6 向けのゲーム開発フレームワークです。このリポジトリには、UPM パッケージ本体、実装例のゲーム「SIGNAL BREAK」、ローカル開発ポータルが含まれています。

- [GameFramework を導入する](#gameframework-を導入する)
- [SampleGame を起動する](#samplegame-を起動する)
- [開発ポータルを起動する](#開発ポータルを起動する)

## GameFramework を導入する

[パッケージ本体](Packages/com.daitokuamy.gameframework) のバージョンは `2.0.0`、対応する最低 Unity バージョンは `6000.0` です。[パッケージマニフェスト](Packages/com.daitokuamy.gameframework/package.json)

Unity の **Window > Package Manager** を開き、**Add package from git URL...** で次を指定します。

```text
https://github.com/DaitokuAmy/game-framework.git?path=/Packages/com.daitokuamy.gameframework#version2.0.0
```

この URL は `version2.0.0` ブランチを参照します。取得する内容を固定するには、URL の末尾を利用したいコミットのハッシュに置き換えます。

必須依存は UniTask（`com.cysharp.unitask`、`2.5.11`）と Newtonsoft Json（`com.unity.nuget.newtonsoft-json`、`3.2.2`）です。UniTask は対応する Scoped Registry を設定するか、導入先の `Packages/manifest.json` の `dependencies` に Git URL を追加してください。同じファイルから GameFramework も導入できます。

```json
{
  "dependencies": {
    "com.cysharp.unitask": "https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask#2.5.11",
    "com.daitokuamy.gameframework": "https://github.com/DaitokuAmy/game-framework.git?path=/Packages/com.daitokuamy.gameframework#version2.0.0"
  }
}
```

SampleGame が使用する Cinemachine、Addressables、VContainer などは、リポジトリの [Packages/manifest.json](Packages/manifest.json) を参照してください。

### 主な機能

- BootSystem によるアプリ起動と再起動、更新順・時間制御、状態遷移
- [画面遷移](docs/develop/design/features/game-framework/dev-design-game-framework-navigation-system.md)、[UI とダイアログ](docs/develop/design/features/game-framework/dev-design-game-framework-ui-system.md)、[アセットとシーンのロード](docs/develop/design/features/game-framework/dev-design-game-framework-asset-system.md)
- Tween、[Playable](docs/develop/design/features/game-framework/dev-design-game-framework-playable-system.md)、[カットシーン](docs/develop/design/features/game-framework/dev-design-game-framework-cutscene-system.md)、飛翔体と VFX
- Actor、カメラ、衝突判定、ローカル保存、プール、テーブル

## SampleGame を起動する

1. リポジトリをクローンし、Unity Hub でルートフォルダを開きます。使用する Editor は `6000.7.0f1` です。[ProjectVersion.txt](ProjectSettings/ProjectVersion.txt)
2. [entry.unity](Assets/SampleGame/Scenes/entry.unity) を開いて Play Mode に入ります。
3. 「スタート → 出撃 → 初動迎撃 → NORMAL → 出撃」でバトルを開始できます。[動作確認の手順](docs/develop/testing/features/sample-game/dev-testing-sample-game-signal-break.md)

起動時の組み立ては [SampleGameBootstrap.cs](Assets/SampleGame/Scripts/Runtime/Common/Lifecycle/SampleGameBootstrap.cs)、画面遷移の定義は [AppNavigator.cs](Assets/SampleGame/Scripts/Runtime/Common/Lifecycle/AppNavigator.cs) から確認できます。

## 開発ポータルを起動する

Unity のインストールや起動は不要です。Node.js 22.18 以上と npm を用意し、リポジトリのルートで実行します。

```sh
cd tools/common/sample-game-portal
npm ci
npm run build
npm start
```

ブラウザで [http://127.0.0.1:4173/](http://127.0.0.1:4173/) を開きます。Windows では [start.cmd](tools/common/sample-game-portal/start.cmd) でも起動できます。TGA の表示とサムネイル生成には Python 3 と Pillow を使います。[ポータルの詳しい使い方](tools/common/sample-game-portal/README.md)

- ドキュメントとノートの検索、プレビュー、編集
- 画像と FBX のプレビュー、アセット台帳の成果物と状態の編集
- `.gftable` の閲覧・編集、ミッションなどの専用フォームによるレコード管理
- PBI の状態とタスク進捗の確認

保存した編集は、ローカルの作業ツリーに反映されます。Unity は `.gftable` の変更を次のインポート時に読み込みます。

## リポジトリの構成

| 場所 | 内容 |
| --- | --- |
| [Packages/com.daitokuamy.gameframework](Packages/com.daitokuamy.gameframework) | 配布用の Unity パッケージ |
| [Assets/SampleGame](Assets/SampleGame)、[Assets/SampleGameEngine](Assets/SampleGameEngine)、[Assets/SampleGameAssets](Assets/SampleGameAssets) | SampleGame のゲーム実装、共通基盤、Unity 取り込み済みアセット |
| [Assets/SampleGame/Gameplay/Table](Assets/SampleGame/Gameplay/Table) | SampleGame のマスターデータ |
| [art-source](art-source) | アート制作原本 |
| [docs](docs/README.md)、[notes](notes) | 企画・開発・アートの文書と作業ノート |
| [backlog](backlog/README.md)、[workflows](workflows) | PBI とタスク、開発ワークフロー |
| [tools](tools) | 開発ポータルや Blender の書き出しツール |

設計と実装は [アーキテクチャ索引](docs/develop/architecture/README.md) と [SampleGame の実装ルール](docs/develop/architecture/rules/sample-game/README.md) を参照してください。文書やアセットの配置は [フォルダ構成・資産管理規約](docs/common/rules/common-project-structure.md) にまとめています。

ライセンスは [LICENSE.md](LICENSE.md) を参照してください。
