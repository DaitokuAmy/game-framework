# SampleGame のキャラクター

[アセットリストと ID の管理ルール](art-asset-management-sample-game-asset-list.md)

登録済みの ID、状態、制作原本と Unity の格納先は [アセット台帳](art-asset-management-sample-game-asset-registry.json) で管理する。ポータルの Workspace からアセットリストを開く。

## 素体のボーン名

Blender の `Source` には取り込み時の名前を残し、[Game Asset の作成](../../../../../tools/blender/README.md) 時にボーンと対応する頂点グループを同じ名前に揃える。

- 名前は PascalCase とする。左右は先頭に `Left`・`Right`、連番は末尾に付ける。例は `RightHand`、`LeftHandIndex1`、`Spine2`。
- ツール由来の接頭辞を外し、終端は `End` に揃える。例えば `mixamorig:LeftToe_End` は `LeftToeEnd` になる。
- [武器の装着点](art-asset-management-sample-game-weapons.md#キャラクター側の装着点) は `RightHand` 直下の `WeaponRoot` とする。

改名で Unity の Transform の参照 ID が変わるため、Avatar の対応と装備 Prefab の親を再確認する。キャラクター 0002 はヘッドセットを `Head`、胸装備とバックパックを `Spine2`、スカートを `Hips` に付ける。別ファイルの Humanoid モーションは素材自身の骨名で Avatar を設定し、キャラクターへのリターゲットを確認する。
