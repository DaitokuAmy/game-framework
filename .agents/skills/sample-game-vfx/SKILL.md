---
name: sample-game-vfx
description: SampleGame のバトルエフェクトを新規作成・調整し、実戦カメラで見え方を検証する。爆発、着弾、銃口炎、パルスなどのシルエットや余韻の改善、ParticleSystem・Unity AI Particle System の Mesh、Texture、Emit、NovaShader の調整に使う。
---

# SampleGame の VFX 制作と調整

## 作業を始めるとき

1. 新規制作と既存の調整のどちらでも、[リアルタイム VFX の制作と検証](../../../docs/art/direction/rules/art-direction-real-time-vfx.md) と [VFX のチェックリスト](../../../docs/art/direction/checklists/art-direction-vfx-review.md) を読む。実戦カメラで何をいつ伝えるか、主役のシルエット、ピーク、最後に残す層を決める。
2. [アセット台帳](../../../docs/art/asset-management/features/sample-game/art-asset-management-sample-game-asset-registry.json) から関連する Prefab と実際の再生元をたどり、単発・ループ・停止の条件を確認する。差し替えでは利用側が持つ Prefab 参照を確認する。
3. 既存の調整では、変更前の再生やユーザーの映像をチェックリストの「画面で確認する」と「見え方から修正箇所を探す」に照らす。問題が見える時刻と層を特定し、最初に試す修正と、改善を判断する条件を決める。

## 素材と発生方法を決めるとき

- [Unity AI Particle System で作る Mesh・Texture・Emit](../../../docs/art/direction/rules/art-direction-unity-ai-particle-system.md) の該当箇所を変更前に読む。各層の役割に合わせて描画形状と発生位置、マスクと連番、発生のきっかけ・密度・寿命を選ぶ。
- UnityAIParticleSystem では導入済みパッケージの `Skills~/author-unity-ai-particle-effects` で DSL と制作・検証手順を確認する。NovaShader では頂点アルファを透明度に使う層と、`TransitionProgress` でディゾルブに使う層の動きを確認する。黒煙と加算の炎を重ねる例は [爆発の制作ノート](../../../notes/ai/sample-game-explosion-vfx.md) と実アセットを参照する。
- 参照画像から形や時間変化を学び、参考専用の素材はプロジェクトに取り込まない。複雑な絵が必要なら ImageGen を、合成用の単純なマスクには手続き生成も検討する。

## 調整と完了確認

1. 実戦カメラで通常速度と主要なコマを確認する。チェックリストの症状に沿って一度に一つの要因を変え、カメラと再生時刻を揃えて前後を比較する。乱数を固定できる場合は同じ Seed を使う。撮影結果がユーザーの映像と違うときは、参照、再生経路、カメラの描画設定、深度、シェーダー、ライブラリの差を調べる。
2. 完了前にチェックリストの該当項目をすべて確認する。画面での読みやすさと余韻に加え、Unity でのコンパイル・発生・停止・消滅を検証する。UnityAIParticleSystem では JSON、コンパイル済みデータ、Prefab、Bindings を照合する。
3. アセット変更時はチェックリストの「ファイル名と配置を確認する」に従い、[Unity の命名規約](../../../docs/develop/unity/rules/dev-unity-naming-guidelines.md) と [素材と Actor のアセット](../../../docs/develop/design/features/sample-game/dev-design-sample-game-assets.md) に照らして成果物と台帳を揃える。旧素材の削除前に利用中の参照を確認する。
4. 比較に必要な映像だけを作り、変更点、確認した再生条件と結果、残った問題や未確認項目を報告する。
