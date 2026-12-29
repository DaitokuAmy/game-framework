# Unity AI Particle System で作る Mesh・Texture・Emit

[リアルタイム VFX の制作と検証](art-direction-real-time-vfx.md) で決めた主役を、まず一層だけで再生する。たとえば斬撃なら弧の一振り、着弾なら接触点の閃光。実戦の大きさで形とタイミングが読めたら、別の動きや消え方が必要な部分を `elements` に分ける。

以下の JSON は Unity AI Particle System 0.1.2 の記法。導入版の命令と制約はパッケージ内の `Skills~/author-unity-ai-particle-effects/references/dsl.md` で確認する。数値は試作例と SampleGame の実例を区別して示す。

| 画面で作りたい変化 | 最初に作るもの | 後から調整するもの |
| --- | --- | --- |
| 地面を走る波紋 | 平面に沿う環状 Mesh と帯の濃淡 | 半径の変化と後続の波の時差 |
| 刃に沿って消える斬撃 | 弧の Mesh と進行方向に通した UV | 先端の明るさ、尾の欠け方、離れる火花 |
| 方向の分かる火花 | 縦長のマスクと速度向きの Billboard | 飛距離、太さ、消える順番 |
| ほどける煙 | 輪郭の違うマスク数枚とアルファ合成 | 発生位置の奥行き、濃くなる速さ、抜ける隙間 |
| 移動する弾の尾 | 小さな発光マスクと距離 Emit | 粒の間隔、尾の長さ、停止時の残り方 |

## Mesh を作る

### 画面に出す形を作る

`render.mode: "Mesh"` では、粒ごとに `render.mesh` の形を描く。カメラを振っても地面や武器に対する面の向きを保ちたいときに使う。常に正面を見せたい閃光や煙は `Billboard` で試す。

| 形 | 頂点とピボットの置き方 | UV と見え方の確認 |
| --- | --- | --- |
| 地面のリング | XZ 平面に内周と外周を作り、対応する頂点を帯で結ぶ。原点は円の中心。片面描画なら上から見える向きに面を張る | U を周方向、V を内側から外側へ通す。周の始終点は同じ位置で U を 0 と 1 に分ける。V に沿った濃淡で縁の硬さを作る |
| 斬撃の弧 | 振りの中心に原点を置き、内外の弧をつなぐ。先端ほど帯を細くする | U を根元から先端、V を幅方向へ。長い区間に広く U を割り当てると模様の移動速度を揃えやすい |
| 光柱・竜巻 | 底面中心を原点に、筒の側面や螺旋状の帯を作る。開口部から内側を見る角度も試す | 筒は周方向と高さ、螺旋は帯の長さと幅で展開する。流したい軸の両端で模様をつなぐ |
| 爆心・ドーム | 爆心に小さな球、地表には底面中心を原点とした半球を置く | 経線に沿って流すときは極の伸びを見る。球の外形が長く残るときは、芯の寿命を縮めて外側の炎へつなぐ |

1. DCC で単位、原点、正面を決める。仮の格子と矢印を貼り、想定カメラで表裏、模様の伸び、スクロール方向を確かめる。輪郭が角張る場所や急に曲がる部分から分割を増やす。
2. Unity で等倍の一粒を出し、基準物と寸法を比べる。描画用 Mesh は読み取り可能、三角形のサブメッシュ一つにする。マスクを貼る UV0 と、色を乗算する頂点カラーも見る。着色を粒子側に任せる部分は頂点を白・不透明にする。
3. 回転・拡大・スクロールを一つずつ試す。リングを全体拡大すると帯幅も広がる。外径だけを伸ばしたい場合は、素材の幅やマテリアルで見せる範囲も調整する。

### 粒子を出す場所を作る

`shape.type: "Mesh"` は `shape.mesh` から粒の開始位置を選ぶ。たとえば、盾の表面を発生源にして、描画には小さな Billboard を使える。発生用には読み取り可能な静的 Mesh を割り当てる。

| `shape.mode` | 選ばれ方 | 制作時の注意 |
| --- | --- | --- |
| `Face` | 三角形の面積に比例 | 表面全体から出す。裏側や底面からも出る場合は、発生用に必要な面だけを残す |
| `Edge` | 三角形の辺の長さに比例 | 内部の対角線も候補になる。円周だけなら `Ring`、任意の縁なら細い帯の `Face` も試す |
| `Vertex` | 各頂点を等確率で抽選 | 頂点の密な部分や UV の継ぎ目で重複した頂点に偏る。規則的に出すなら発生用の頂点間隔を揃える |

`Face` と `Edge` は三角形のサブメッシュを使う。面から垂直に飛ばすときは頂点法線を揃え、`onSpawn` で `setShapeVelocity` の `direction` を `Normal` にする。辺や面の途中では頂点法線を補間するため、先に短い線状の粒を飛ばして方向を確認する。

## Texture を作る

### 一枚のマスクから試す

1. **実際の表示サイズで外形を決める。** 火花は縦に細く、先端に明るさを寄せて下へ抜く。煙は大小の膨らみを重ね、隣り合う塊の間に谷を作る。縮小して谷が消えるなら、細かなノイズを足す前に切れ込みを広げる。
2. **マテリアルが読む成分に描く。** RGB 加算なら黒から白の明暗で発光の分布を作る。着色する煙は中立色の RGB に面の明暗、A に縁の透けを描く。色付き背景に一枚だけ置き、黒い縁や四角い地が出たら参照チャンネルとブレンド設定を照合する。
3. **形を崩す順番を作る。** 炎の切れ目や煙の薄い縁から先に消えるよう、ディゾルブ用マスクに濃淡を付ける。しきい値を両端と中間で止めて、残したい芯が先に抜けていないかを見る。初めから穴が開く場合は、出始めを透明度で立ち上げ、後続の層で輪郭を崩す。
4. **縮小と移動で崩れを探す。** スクロール用のノイズは流す方向で両端をつなぎ、繰り返しサンプリングで一周見る。アトラスはセルごとに余白を取り、縮小時の隣の絵の混入を確認する。マスクを数値として読む場合は色空間の設定も確認する。

### 同じ絵の反復と、形の変化を作り分ける

- **粒ごとに形を変える。** 外形の違う絵を 2×2 に並べる。下の `onUpdate` 命令は発生時に開始セルを抽選し、そのセルを保持する。炎の根元や火花の先端など、固定したい位置は四枚とも揃える。
- **一粒の中で形を変える。** 塊が割れる直前、割れた瞬間、離れた後の絵を同じ枠に描き、左上から行順に並べる。下の例から `randomStart` と `frameOverLifetime` を外すと、寿命に沿って順に進む。固定の速さなら `fps` を使い、最短寿命でも必要なコマまで届くか見る。

```json
{
  "op": "flipbook",
  "columns": 2,
  "rows": 2,
  "randomStart": true,
  "frameOverLifetime": 0
}
```

SampleGame の [炎マスク](../../../../Assets/SampleGameAssets/ParticleSystem/Textures/tex_ps_flamemask001.png) と [煙マスク](../../../../Assets/SampleGameAssets/ParticleSystem/Textures/tex_ps_smokemask001.png) は、アルファチャンネルで四つの輪郭を比較できる。炎は細い枝の間に大きな隙間があり、煙は中心の面が広くつながる。

### マテリアルに届く値を追う

標準 Particle System の Custom Data や Trails を使った例は [Unity VFX 制作ノート](../../../../notes/ai/unity-vfx-shader-and-particle-techniques.md) を参照する。Unity AI Particle System 0.1.2 で同じ見た目を狙うときは、次の入力を確かめる。

- **色と消え方。** `colorOverLifetime` の RGB は粒子の色、A は頂点アルファに使う。`fadeOut` を併用すると A に `1 − 進行度` が掛かり、Mesh の頂点色も乗算される。半透明化と輪郭の消失のどちらに効くかは、マテリアルの入力で決まる。余韻が短い場合はまず A を 1 に固定し、各処理を一つずつ戻す。
- **模様の移動。** `scrollUv` は毎ステップ速度に経過秒を掛けて UV オフセットに加える。`flipbook` 併用時はセルの縮尺と位置を反映した後に加算される。2×2 なら横に 0.5 ずれると隣の列まで進む。静止セルを保ちながら模様を流すには、マテリアル側で独立したノイズの UV を動かすか、流す層を分ける。

## Emit を設計する

### 何をきっかけに出すか

| 欲しい挙動 | 使う設定 | 調整するところ |
| --- | --- | --- |
| 着弾した瞬間に一斉に出す | ルートの `events.onPlay` に `emit` | `target` で要素を選び、`count` で一度に出す数を決める |
| 閃光から炎、煙へ移る | ルートの `emissions` | `at` は再生開始からの秒数。省略は 0 秒。同じ要素を複数回に分けて出せる |
| 持続中に何度も補う | `loop.duration` と `loop.emissions` | 周期内の `at` をずらして脈を作る。周期末と次の先頭の間隔も見る。開始時から満たすなら `prewarm: true` で一周期分を事前に進める |
| 移動する発生元に沿って尾を残す | `distanceEmissions` | ワールド距離 `spacing` ごとに `count` 粒を出す。停止中は追加されず、移動待ちが続くので終了時に `Stop` を呼ぶ |
| 飛んでいる破片ごとに煙を引く | `World` の `particleDistanceEmissions` | `source` の各粒が `spacing` 進むごとに `target` を一粒出す。`maxParticlesPerStep` はそのルールの全発生源で共有する上限 |
| 停止時に一度だけ散らす | ルートの `events.onStop` に `emit` | 中断でも同じ停止処理を使うなら、解放成功だけに見せたい演出は呼び出し側で発動時に再生する |

**時間は三つに分けて調整する。** たとえば煙を `at: 0.2` で出し、`finite` の `duration` を 0.6 秒、`colorOverLifetime` の最大アルファを `time: 0.25` に置く。最も濃いキーは再生開始から 0.35 秒、寿命の終わりは 0.8 秒になる。煙の出始めを保って濃くなる時刻だけを早めたいときは、キーの位置を左に寄せる。

### どこから、どちらへ飛ばすか

- 武器に追従する光は `simulationSpace: "Local"`、置き去りにしたい煙は `"World"` から試す。設定はエフェクト全体に効く。別の空間が必要な層は再生単位を分ける。
- 接触点を固定する閃光は `Point`、足元の面は `Disc`、外周は `Ring`。球殻は `Sphere` の `Surface`、空間に厚みを持たせる煙は `Volume` を試す。位置は `shape.center` と半径・寸法で決める。
- 一点から各方向へ散らすなら `setRadialVelocity`、ローカル +Y の周りに絞るなら `setConeVelocity`、円周や球面の中心から外へ飛ばすなら `setShapeVelocity` の `Outward` を使う。初速を `onSpawn` で決め、`onUpdate` の `integrateVelocity` で移動させる。
- 火花を進行方向に伸ばすなら Billboard の `alignment: "Velocity"` で `width` と `length` を調整する。カメラの正面へ飛ぶと画面上の速度が小さくなるので、正面と斜めの両方で向きを見る。勢いを残して飛距離を抑えるには、初速を保ち `damping` で減衰させる。

### 速度と軌跡の調整

- **減速と速度上限。** `damping` は基礎速度を継続的に減衰させる。`velocityOverLifetime` や `velocityNoise` は毎ステップ加算されるため、減衰を強くしても漂いが残る。合計速度を抑える場合は `limitSpeedOverLifetime` で上限を下げる。上限を戻すと元の速度が再び現れ得る。
- **回転と尾。** `spin` は粒自身の向きを変える。中心を巡る流れは、螺旋の Mesh と UV 移動などで形から作る。粒の尾を距離 Emit で表現する場合は、粒の間隔と輪郭の重なりで連続性が決まる。急旋回で折れたときは、一粒ずつの位置と大きさを見てから間隔を詰める。
- **接触と着弾。** `World` の `collision` は静的 Collider に対する粒子の反発・摩擦を扱う。ゲームの命中で閃光を出すなら、命中を決める側から接触位置で着弾用の演出を再生する。`events.onStop` は中断や射程切れでも呼ばれ得るため、命中と停止を区別する。

### 試作例　球面から中心へ吸い込む

下は `elements` に置く一要素の例。`spark` は頂点色を反映する Material の Binding キー。半径 1 の球面で外向きの軸を取り、初速は 0 にする。0.1.2 の `speedRange` は非負なので、`velocityOverLifetime` の `Radial` に負の値を設定して、発生時の軸を逆向きに進む。

```json
{
  "lifetime": { "mode": "finite", "duration": 0.25 },
  "shape": { "type": "Sphere", "mode": "Surface", "radius": 1 },
  "size": 0.06,
  "render": { "mode": "Billboard", "material": "spark", "alignment": "Velocity", "length": 3 },
  "events": {
    "onSpawn": [
      { "op": "setShapeVelocity", "direction": "Outward", "speedRange": [0, 0] }
    ],
    "onUpdate": [
      {
        "op": "velocityOverLifetime",
        "axis": "Radial",
        "keys": [
          { "time": 0, "value": -4 },
          { "time": 1, "value": -4 }
        ]
      },
      { "op": "integrateVelocity" }
    ]
  }
}
```

等倍で他の速度がなければ中心までの目安は 1 ÷ 4 = 0.25 秒。`Radial` は発生時の方向を保持するので、寿命だけを延ばすと中心を通過して反対側へ広がる。溜めを長く見せるなら、同じ粒を複数回に分けて出す。先の粒が中心に達する頃に、次の粒が外周から入るよう発生間隔を調整する。

### 試作例　円周から外へ散る火花

縦長の発光マスクを貼り、頂点カラーの RGBA を反映する Material を `spark` に割り当てる。XZ 平面の円周に出した粒が外へ離れ、寿命の後半にアルファを下げて消す。まず斜め上から確認する。

```json
{
  "simulationSpace": "World",
  "seed": 17,
  "emissions": [
    { "at": 0, "target": "spark", "count": 12 }
  ],
  "elements": {
    "spark": {
      "lifetime": { "mode": "finite", "durationRange": [0.14, 0.22] },
      "shape": { "type": "Ring", "radius": 0.3 },
      "size": 0.08,
      "render": {
        "mode": "Billboard", "material": "spark",
        "alignment": "Velocity", "width": 0.8, "length": 3
      },
      "events": {
        "onSpawn": [
          { "op": "setShapeVelocity", "direction": "Outward", "speedRange": [3, 5] }
        ],
        "onUpdate": [
          { "op": "damping", "rate": 5 },
          { "op": "integrateVelocity" },
          {
            "op": "colorOverLifetime",
            "keys": [
              { "time": 0, "value": [1, 0.95, 0.65, 1] },
              { "time": 0.5, "value": [1, 0.6, 0.2, 1] },
              { "time": 1, "value": [1, 0.3, 0.1, 0] }
            ]
          }
        ]
      }
    }
  }
}
```

- 最初から中心に穴が開きすぎるなら `radius` を下げる。出始めは良くても広がりすぎるなら `damping.rate` を上げる。
- 一本ずつは読めるのに全体が輪に潰れるなら、`count` を下げて隙間を作る。最後が一斉に切れるなら `durationRange` の幅を広げ、最短寿命の粒も見えるか確認する。

### 密度と余韻を見積もる

- **周期 Emit** の定常時の平均生存数は、上限に当たらなければ「一周期の発生数 × 平均寿命 ÷ 周期」が目安。0.1 秒に 10 粒、平均寿命 0.13 秒なら約 13 粒。明滅を減らすには同じ総数を 0.05 秒ごとに 5 粒ずつに分ける。起動直後と定常時を比べる。
- **距離 Emit** で粒をその場に残す場合、等速なら尾の長さは「速さ × 寿命」が目安。毎秒 6 単位で寿命 0.2 秒なら約 1.2 単位。`spacing` が 0.1 で毎回一粒なら約 12 粒。尾を長くせず隙間を詰めるには `spacing` を下げる。高速時と急旋回でも粒数とつながりを見る。
- **停止** では周期・距離 Emit が止まった後も、発生済みの有限寿命の粒は寿命に従う。持続する芯は `untilStop` の `stopDuration` と `events.onStopping` で引く。止めた瞬間に再生元を非表示にすると余韻も切れるため、実際の終了・回収タイミングで確認する。

## SampleGame の実例を読む

| 定義 | 見比べるところ |
| --- | --- |
| [弾の着弾](../../../../Assets/SampleGameAssets/ParticleSystem/World/bulletimpact/bulletimpact001/Data/dat_ps_wld_bulletimpact001.json) | `onPlay` で閃光 1、火花 20、残り火 8 を同時に出す。閃光は 0.095 秒、火花は 0.085〜0.17 秒。出だしを揃え、消える順に差を付ける |
| [爆発](../../../../Assets/SampleGameAssets/ParticleSystem/World/explosion/explosion001/Data/dat_ps_wld_explosion001.json) | `hotCore` は球の UV を流す 0.26 秒の補助層。`smokeCore` は 0.244 秒から出始める。発生時刻と実際に煙が濃くなる時刻を比較する |
| [地面のパルス](../../../../Assets/SampleGameAssets/ParticleSystem/World/pulse/pulse001/Data/dat_ps_wld_pulse001.json) | 環状 Mesh の先行波 `front` に対して `echo` は 0.07 秒遅れる。先行波の拡大が緩む区間と二本の間隔を見る |
| [レーザー本体](../../../../Assets/SampleGameAssets/ParticleSystem/World/lazer/lazer001/Data/dat_ps_wld_lazer001_body.json)・[銃口](../../../../Assets/SampleGameAssets/ParticleSystem/World/lazer/lazer001/Data/dat_ps_wld_lazer001_muzzle.json) | 本体は 0.1 秒周期で 5 粒ずつ二回補う。銃口の芯は停止後 0.065 秒で引く。持続中の密度と止めた後の残光を個別に調整できる |

### 爆発で、煙の出始めと消え方を変える

`explosion001` では要素名から `render.material` をたどり、Bindings で実際のマテリアルを確認する。次の描画順はこの爆発の設定例。

| 要素 → Material キー | Render Queue | 頂点アルファの用途 |
| --- | --- | --- |
| `smokeCore` → [smokeEntry](../../../../Assets/SampleGameAssets/ParticleSystem/World/explosion/explosion001/Materials/mat_ps_wld_explosion001_smokeentry.mat) | 2968 | 透明度。A を 0 から寿命の 39% で 0.64 まで上げ、煙の形を保って濃くする |
| `smoke` → [smoke](../../../../Assets/SampleGameAssets/ParticleSystem/World/explosion/explosion001/Materials/mat_ps_wld_explosion001_smoke.mat) | 2980 | ディゾルブ。A の増減でマスクの残る範囲が広がり、また狭まる |
| `fireball` → [fireball](../../../../Assets/SampleGameAssets/ParticleSystem/World/explosion/explosion001/Materials/mat_ps_wld_explosion001_fireball.mat) | 3000 | 加算の炎。A を 1 から 0 へ下げて輪郭を崩す |

導入中の NovaShader の `ParticlesUber.hlsl` では、ディゾルブと `_VERTEX_ALPHA_AS_TRANSITION_PROGRESS` が有効なとき、進行度に `1 − 頂点アルファ` を加えて上限を 1 にする。A が 0.5 でも見える面積はマスク次第。煙の出始めから穴が開くなら、最初の層の Material と頂点アルファの用途を確認する。

## 再生して確かめる

Particle Effect アセットの JSON Source と Bindings を設定して Compile し、診断と `ParticleEffectPlayer` の参照を確認する。コンパイル失敗時は前回成功したデータが残る。変更が反映されたら同じカメラ、同じ Seed で修正前後を比べ、最後に Seed と同時再生数を変えて [VFX のチェックリスト](../checklists/art-direction-vfx-review.md) で見直す。
