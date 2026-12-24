# BootSystem

## 議論メモ

- Unity でシーンを分けて開発する際、通常起動とシーンからの直接再生の両方で共通の初期化を使う。
- SampleGame では Entry シーンからタイトル画面、OutGame シーンから出撃画面に進む。各 Starter が指定するのは開始画面で、起動処理は共通。
- 開発時は大まかな起動ルートを選べれば十分。ステージ選択済みなど、画面内の状態を指定する要件は現時点ではない。
- 基底クラスを `BootstrapBase`、SampleGame 側の実装を `SampleGameBootstrap` に改名。起動とリブートに向けた初期化の役割が伝わる名前にする。
- 共通 UI の所有先として MainSessionNode を検討する。既存の Installer Prefab の仕組みで UIScreenRoot を生成し、Main セッションのコンテナに UI サービスを登録する案。Main セッションは既に常駐 UI のロードと解放を管理している。
- 起動中の表示は利用側が Boot シーンで選ぶ。SampleGame では、既存の EmptyCamera の黒クリアを下地にする案。通常のローディング UI は Main セッション側で扱う。
- 見直しは、SampleGameBootstrap から Main セッションの寿命に合う処理を移すところから検討する。BootstrapBase はリブート処理をゲーム側で書ける拡張点として残し、移設後に抽象化の必要性を見直す。
- 利用者が Bootstrap に何を書くか迷わないよう、SampleGame の整理後に共通の起動手順を標準化できるか検討する。標準手順の候補は更新スケジューラーとナビゲーションの起動、開始ノードへの初回遷移。ゲーム側の差し込み口はナビゲーション構成、開始ノード、追加初期化、リブート時の固有処理。
- グローバルスコープと UpdateScheduler を Bootstrap の基底側で所有する案。初回起動で生成し、Unity の各更新からスケジューラーを駆動し、破棄時に解放する。現行 SampleGame と同様にリブートでは保持し、セッション固有の状態はセッション側で管理する。
- 起動順は基底側で提供し、ゲーム側には用途を明示したフックを用意する方針。VContainer を使う標準フローでは、ルート Builder の作成、グローバル登録用フックの呼び出し、Build、Resolver の寿命管理を共通化する。Build 後の初期化とゲーム固有のリブート処理は用途を分けて差し込めるようにする。
- リブートの寿命境界は Main セッションとする。グローバル Resolver はアプリ終了まで保持し、リブート時には Main セッション以下のスコープ、サービス、常駐 UI を解放して作り直す。現行のルートからの refresh 遷移を活用する。
- NavigationEngine の構成・生成・更新への接続は Bootstrap 側へ寄せる案。ゲーム固有の階層とルーターは Builder に設定し、AppNavigator は構築済みエンジンを使ってゲーム固有の遷移を提供する。

## 現時点の評価

- 現行の仕組みで起動ルートを切り替えられており、この観点では改修の必要性は低い。

## 実装済み

- BootstrapBase にナビゲーションを統合し、DI の構築と登録フックだけを VContainer と標準 DI で切り替える。グローバル Resolver と NavigationEngine の生成・解放、更新への接続、初回・リブート遷移を共通化した。
- SampleGame は ConfigureGlobalServices と ConfigureNavigation で構成し、PrepareForStartRoutine で Addressables の初期化を待つ。リブートの標準演出はなし。追加する場合は Main の再生成をまたいで生存するオブジェクトを使う。

- 起動入口を BootstrapStarter に改名し、SampleGame の各 Starter と呼び出し元も命名を揃えた。

- 初回起動とリブートでは、ノード ID、任意のセットアップ処理、ゲーム固有の引数を個別に指定する。BootstrapStarter と BootManager から BootstrapBase に三つを個別の引数で渡し、基底は固有の引数を準備フックへ渡す。

- SampleGame では共通 Canvas を `Assets/SampleGame/Gameplay/Installer/Main/pfb_main_installer.prefab` へ移した。Main セッションが Prefab を生成し、画面・ダイアログ管理と常駐 UI を所有する。初回起動とリブートは Boot シーンの黒い下地を使い、通常遷移のローディング表示は現在の Main セッションから取得する。

## TODO

- [ ] AssetSystem・UISystem の議論で、画面とダイアログに使う SampleGame の `UIPrefabLoader` の責務と実装を見直す。Main の Installer Prefab は `RegisterInstallerPrefabsRoutine` で Addressables から直接読み込む。

- [x] Installer Prefab とシーン配置のオブジェクトは、アセットの有効状態のまま配置する。セッションの Activate・Deactivate で Installer の親を切り替える処理を削除した。

- [x] SampleGame の起動コードで、開始画面の指定と共通の初期化の役割分担を確認する。
- [x] Unity でタイトルへの初回遷移、リブートでの Canvas 再生成、出撃画面への通常遷移で同じ Canvas を共有することを確認した。
