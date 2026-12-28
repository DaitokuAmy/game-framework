---
name: sample-game-assets
description: SampleGame の素材の追加・移動、Field と Stage の構成、Prefab・シーン・ActorData・画像のキー解決、Request、Repository、Storage によるロードと解放を扱うときに使う。
---

# SampleGame のアセット管理

[素材と Actor のアセット](../../../docs/develop/design/features/sample-game/dev-design-sample-game-assets.md) から対象の種類を選ぶ。既存の同種アセットを一つ、利用側のキーから Request、ロード先、解放箇所までたどってから変更する。

## 配置と参照を決める

- 再利用する地形や固有エフェクトは Environment の Field、ライト・ベイク・Locator を含むプレイ用の空間は Actor の Stage に置く。シーンに `ActorBodyRoot` を持つルートを一つ用意し、Field の Prefab を子に置く。Stage のキーと Field のキーを個別に確認する。
- キャラクターやカメラは表示実体と ActorData を区別する。素材と共有する型や Request は SampleGameEngine に置く。ゲーム側の編成や出現条件は [マスター](../../../docs/develop/design/rules/sample-game/dev-design-sample-game-master-data.md) などで管理する。
- 画像は [UI アセット](../../../docs/art/direction/features/sample-game/art-direction-sample-game-ui-assets.md) と [命名規則](../../../docs/develop/unity/rules/dev-unity-naming-guidelines.md) を確認する。Type、Sprite のスライス、マテリアルなどは用途の近い既存素材と比較する。
- 移動や改名では `.meta` と GUID を維持し、Prefab・シーンの参照と文字列で解決するパスを別々に調べる。Unity 上では実際に参照するコンポーネントや Request の結果を確認する。

## ロードの寿命を追う

1. 読み込みを待つ操作、Storage に残す素材、生成した実体の所有者を分ける。[AssetSystem](../../../docs/develop/design/features/game-framework/dev-design-game-framework-asset-system.md) で再利用期間に合う Storage を選ぶ。
2. Request にキーからのアドレス解決、Repository にロードと保持、Coordinator など生成側に実体の破棄を置く。表示切り替え時の古い結果の無効化と、共有している素材の解放を分ける。
3. 変更したキーを実際の読み込み経路で解決し、再利用と解放を確認する。加算シーンならロード中の退出、元のアクティブシーンの復元、再入場時のルート重複を調べる。画像なら [プレビューの実例](../../../docs/develop/design/features/sample-game/examples/dev-design-sample-game-mission-selection.md) に沿って候補の連続変更を試す。
