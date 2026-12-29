---
name: sample-game-vfx
description: SampleGame のバトル VFX を設計・制作・調整し、Unity で再生と見た目を検証する。爆発、着弾、銃口炎、パルス、ParticleSystem、UnityAIParticleSystem のレイヤー、共用マスク、フリップブック、NovaShader のディゾルブを扱う。
---

# SampleGame の VFX 制作

1. [リアルタイム VFX の制作と検証](../../../docs/art/direction/rules/art-direction-real-time-vfx.md) を読み、[アセット台帳](../../../docs/art/asset-management/features/sample-game/art-asset-management-sample-game-asset-registry.json) から対象の Prefab を確認する。何を伝える演出か、実際の再生元、単発・ループ・停止の境界、確認するカメラを特定する。既存素材の差し替えでは、利用側が持つ Prefab 参照を確認する。
2. 各レイヤーの役割と時間順を決める。色を変えながら粒を散らすなら共用マスク、輪郭そのものを変形させるなら連番、姿勢や奥行きを出す必要があればメッシュを検討する。参照画像から形や時間変化を学び、参考専用の素材はプロジェクトに取り込まない。複雑な絵が必要なら ImageGen を、合成用の単純なマスクには手続き生成も検討する。
3. UnityAIParticleSystem を使う場合は、導入済みパッケージの `Skills~/author-unity-ai-particle-effects` から DSL と制作・検証手順を確認する。既存の効果を置き換える場合は、JSON、コンパイル済みデータ、Prefab、Binding を照合する。NovaShader では頂点アルファを透明度に使う層と、`TransitionProgress` でディゾルブに使う層の動きを確認する。Alpha 合成の黒煙を背面、Additive の火を前面にする例は、[爆発の制作ノート](../../../notes/ai/sample-game-explosion-vfx.md) と実アセットを参照する。
4. コンパイル・発生・消滅と見た目を検証する。実戦カメラで、弾道や接触点が読めるか、板の端、継ぎ目、位置のずれ、余計な光が目に入らないかを見る。撮影用カメラの結果とユーザーの映像が違うときは、参照、再生経路、カメラの描画設定、深度、シェーダー、ライブラリの差を再現する。原因が分かったら、見え方を損ねている箇所だけを調整する。比較に必要な映像だけ作り、確認できた経路を報告する。
5. [素材と Actor のアセット](../../../docs/develop/design/features/sample-game/dev-design-sample-game-assets.md) に従って成果物と台帳を揃える。共用テクスチャには使うエフェクトの名前や ID を入れない。旧素材を整理するときは、現役の参照が消えていないことを確認する。
