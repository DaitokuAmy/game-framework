# SampleGame の UI アセット構成

SampleGame の UI 素材の置き場所と Prefab からの参照をまとめる。配色とフォーカス表示は [UI デザインガイドライン](../../rules/sample-game/art-direction-sample-game-ui-design-guidelines.md) に従う。画面遷移とレイアウトは [画面構造・遷移仕様](../../../../planning/specification/features/sample-game/planning-specification-sample-game-ui-flow.md) と [出撃準備ワイヤーフレーム](../../../../planning/specification/features/sample-game/planning-specification-sample-game-sortie-wireframes.md) を参照。

## 出撃 UI の画像素材

出撃 UI のヘッダー、共通プレビュー、兵科選択の装備室イラストは [Assets/SampleGame/UI/OutGame/Textures](../../../../../Assets/SampleGame/UI/OutGame/Textures) にある。ミッション固有の画像は `SampleGameAssets` のミッション別フォルダに置く。

| ファイル | 用途 | 参照先 |
| --- | --- | --- |
| [tex_ui_sortie_command_header.png](../../../../../Assets/SampleGame/UI/OutGame/Textures/tex_ui_sortie_command_header.png) | 青灰色の金属と等高線のヘッダー | 出撃ベース、難易度選択 |
| [tex_ui_sortie_expedition_hangar.png](../../../../../Assets/SampleGame/UI/OutGame/Textures/tex_ui_sortie_expedition_hangar.png) | 山岳拠点の格納庫 | 出撃トップ |
| [tex_ui_sortie_equipment_bay.png](../../../../../Assets/SampleGame/UI/OutGame/Textures/tex_ui_sortie_equipment_bay.png) | 青灰色の装備室と琥珀色の照明 | 兵科選択 |
| [tex_ui_sortie_ranger_preview.png](../../../../../Assets/SampleGame/UI/OutGame/Textures/tex_ui_sortie_ranger_preview.png) | レンジャーの全身プレビュー用透過画像 | 出撃ベースの `CharacterPreview`。出撃トップ、兵科選択、ミッション選択で共有 |
| [tex_ui_mis_0001_thumb.png](../../../../../Assets/SampleGameAssets/UI/Mission/0001/Textures/tex_ui_mis_0001_thumb.png) | 山岳中継局のイラスト | `BattleMission` の `ThumbnailAssetKey` が `0001` のサムネイル |
| [tex_ui_mis_0002_thumb.png](../../../../../Assets/SampleGameAssets/UI/Mission/0002/Textures/tex_ui_mis_0002_thumb.png) | 渓谷の補給路のイラスト | `BattleMission` の `ThumbnailAssetKey` が `0002` のサムネイル |
| [tex_ui_mis_0003_thumb.png](../../../../../Assets/SampleGameAssets/UI/Mission/0003/Textures/tex_ui_mis_0003_thumb.png) | 霧の観測所のイラスト | `BattleMission` の `ThumbnailAssetKey` が `0003` のサムネイル |
| [tex_ui_mis_0004_thumb.png](../../../../../Assets/SampleGameAssets/UI/Mission/0004/Textures/tex_ui_mis_0004_thumb.png) | 北稜調査のイラスト | `BattleMission` の `ThumbnailAssetKey` が `0004` のサムネイル |

ヘッダー、共通プレビュー、装備室イラストは `Texture2D` として取り込み、[画面 Prefab](../../../../../Assets/SampleGame/UI/OutGame/Prefabs/Screen) の `RawImage` から直接参照する。ミッション固有の画像は `ThumbnailAssetKey` を使って `MissionThumbnailAssetRequest` からロードし、同じ `RawImage` に表示する。切り抜き範囲は各 `RawImage` の UV Rect で設定する。ヘッダー素材は、出撃ベースと難易度選択で同じ PNG を使い、表示領域に合わせて別々に切り抜いている。

ミッション説明には [NotoSansJP-Briefing Dynamic SDF](../../../../../Assets/SampleGameAssets/Fonts/SDF/NotoSansJP-Briefing%20Dynamic%20SDF.asset) を使う。説明文に含まれる文字を実行時に登録できるようにしている。

出撃用の画面 Prefab は [Addressables の Default Local Group](../../../../../Assets/AddressableAssetsData/AssetGroups/Default%20Local%20Group.asset) に登録されている。ミッションテーブルと、単体でロードするミッションサムネイルも同グループに登録している。

## 現在のフォルダ構成

| パス | 主な内容 |
| --- | --- |
| `Assets/SampleGame/UI/OutGame/` | 出撃準備の画面 Prefab と画像素材。共通のタイトルバーと装備欄も出撃ベースの一部 |
| `Assets/SampleGame/UI/OutGame/Sprites/` | 兵科選択と兵科情報で共用する4兵科のアイコン |
| `Assets/SampleGame/UI/Introduction/` | タイトル周辺で使う画面 Prefab、スプライト、Timeline |
| `Assets/SampleGame/UI/Battle/` | 戦闘 UI 用の Timeline |
| `Assets/SampleGame/UI/Resident/` | ローディング、通知、Backdrop、フェーダー、共通ダイアログ |
| `Assets/SampleGame/UI/_Common/` | Canvas、共通スプライト、共通 Timeline など |
| `Assets/SampleGameAssets/` | Actor、Environment、Fonts、Motion、Vfx など。UI から参照するフォントもここにある |

出撃確認は [Resident の共通メッセージダイアログ](../../../../../Assets/SampleGame/UI/Resident/Prefabs/Screen/pfb_ui_resident_message_screen.prefab) を使う。背景色やボタンのスタイルを変更すると、この Prefab を使う他の画面にも反映される。

## 今後の配置案

- 素材は、まず使う画面群の配下に置く。出撃トップと難易度選択のように OutGame 内で共用する素材は、引き続き `UI/OutGame/` に置く。Introduction や Battle など、複数の画面群で実際に共有する素材は `UI/_Common/` を候補にする。
- イラストや背景を `RawImage` で使う場合は `Textures/` と `tex_ui_*`、アイコンやスライス画像を `Image` の `Sprite` として使う場合は `Sprites/` と `spt_ui_*` に揃える。命名とフォルダの基準は [Unity ファイル・フォルダ命名ガイドライン](../../../../develop/unity/rules/dev-unity-naming-guidelines.md) に従う。
- プロジェクトに入れるのは採用した画像と `.meta`。生成元の候補画像や比較用キャプチャは、用途に応じて制作資料として扱う。Unity 上で素材を移動・改名する場合は GUID を維持し、パスを文字列で参照する箇所も確認する。
- ミッション名・説明・サムネイルキーは [BattleMission テーブル](../../../../develop/design/features/sample-game/master-data/dev-design-sample-game-master-data-battle-mission.md) で管理する。キーが空欄の場合は共通プレビューを表示する。

## 防衛戦の HUD

[コンセプトアート](../../../../../art-source/sample-game/concept-art/battle.png) の配色と出撃画面の見出しをもとに、[HUD の Prefab](../../../../../Assets/SampleGame/UI/Battle/Prefabs/Screen/pfb_ui_battle_hud_screen.prefab) で表示位置とサイズを設定する。[Battle の Sprites](../../../../../Assets/SampleGame/UI/Battle/Sprites) に、装甲・中継局・武器・パルスのアイコン、計器枠、ゲージの背景と残量、レーダー盤と敵マーカー、照準と命中マーカー、戦果の装飾を `spt_ui_battle_*` として個別に置く。Prefab の `Image` で参照し、計器枠とゲージは `Sliced` を指定する。各ゲージは左端をピボットにして幅を変える。命中、撃破、被弾、装填完了に合わせて照準や数値を短く拡縮する。

`BattleSessionNode` が画面をロードし、スコープ終了時にアンロードする。`BattleFlowUseCase` は戦闘中の表示を、`ResultUseCase` は決着後の戦果・演出進行率を `IHudViewModelPort` に渡す。`HudScreenPresenter` は同じインスタンスの読み取り口 `IHudViewModel` を画面に渡す。画面は任務、耐久、武器、レーダー、戦果の 5 つの `UIView` をバインドし、戦闘と戦果の表示を切り替える。各部品が自身のアニメーションを進め、レーダーはマーカーを再利用する。

戦果表示は同じ Screen 内の全画面レイヤーで、`UICornersGradient` で左側に暗いグラデーションを重ねる。カメラ演出に合わせて上下の黒帯を開き、勝敗、得点、ウェーブと撃破数と耐久、帰還操作の順にフェードインする。スコアは表示用の値だけを補間する。進行率の管理は [防衛戦の決着演出](../../../../develop/design/features/sample-game/dev-design-sample-game-signal-break.md#決着演出) を参照する。
