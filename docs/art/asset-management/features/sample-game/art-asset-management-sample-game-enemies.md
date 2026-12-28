# SampleGame の敵機

[アセットリストと ID の管理ルール](art-asset-management-sample-game-asset-list.md)

| ID | 呼び名 | 制作内容 | 制作原本 | Unity の格納先 |
| --- | --- | --- | --- | --- |
| `0001` | 防衛戦の飛行機体 | 機体モデルとテクスチャを共用。突撃機・狙撃機・指揮機は、装甲の色やサイズで見分ける Prefab バリエーション | [機体 FBX](../../../../../art-source/sample-game/enemy/0001/models/mdl_act_enm_0001_00.fbx) | [Enemy/0001](../../../../../Assets/SampleGameAssets/Actor/Enemy/0001) |

| バリエーション | 呼び名 | 見分け方 | Unity の Prefab |
| --- | --- | --- | --- |
| `00` | 突撃機 | 橙の装甲 | [突撃機](../../../../../Assets/SampleGameAssets/Actor/Enemy/0001/Prefabs/pfb_act_enm_0001_00.prefab) |
| `01` | 狙撃機 | 紫の装甲 | [狙撃機](../../../../../Assets/SampleGameAssets/Actor/Enemy/0001/Prefabs/pfb_act_enm_0001_01.prefab) |
| `02` | 指揮機 | 赤の大型機 | [指揮機](../../../../../Assets/SampleGameAssets/Actor/Enemy/0001/Prefabs/pfb_act_enm_0001_02.prefab) |
