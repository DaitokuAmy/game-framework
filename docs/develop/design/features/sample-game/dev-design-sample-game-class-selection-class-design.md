# SampleGame 兵科選択のクラス設計書

[機能仕様](../../../../planning/specification/features/sample-game/planning-specification-sample-game-class-selection.md) と [画面設計](../../../../planning/specification/features/sample-game/planning-specification-sample-game-class-selection-wireframes.md) のレビュー通過版を対象とする。[PBI-0001](../../../../../backlog/sample-game/pbi-0001-class-selection/pbi.json) の条件 01～14 を、0001 の標準マシンガンと 0002 のレーザーについて扱う。強化の付与は PBI-0003、ここではその結果を読み直す。戦闘中の変更、追加兵科・武器は含めない。

## 1. クラスと責務の一覧

現行の SortieUseCase.ConfirmRole は詳細を開く前に DefenseRecordRepository.Role を PlayerPrefs に書く。Battle の SessionUseCase は player_001 と Loadout.BattleWeaponId を使う。以下は変更案。閲覧は画面内、保存済み兵装は Game、消費と命中は Battle に寿命を分ける。既存型は変更または再利用、新規型は「新」で示す。

| クラス・契約 | 所属アセンブリ | 責務 | 所有する状態 | 直接の依存先 |
| --- | --- | --- | --- | --- |
| GameSessionNode、OutGameSessionNode、BattleSessionNode | SampleGame.Lifecycle | 親で共有兵装、子で各セッションの依存を登録。Battle の途中終了でも撤収する | DI スコープ、取得済み資産 | 下記 Store、Service、Repository、UseCase、表示実装 |
| IAppNavigator / AppNavigator | SampleGame.Application / SampleGame.Lifecycle | 戦闘遷移と失敗時の復帰を完了まで監督 | 実装が遷移ハンドルと復帰中の入力制限を管理 | SortiePlan、BattleEntryResult、実装は各 Node |
| BattleEntryResult、SaveLoadResultDto | SampleGame.Application | 遷移結果とセーブの読込結果を表す | Application の公開境界 | SaveLoadResultDto は兵装データを返す |
| LocalSave（変更） | GameFramework | 読込結果の判別、保存の取消受付と置換成功の判定 | ファイル操作の排他 | シリアライザー、UniTask、File |
| IBattleLoadoutMaster、IBattlePlayerMaster、IBattleWeaponMaster、IBattleMachineGunMaster、IBattleLaserMaster | SampleGame.Core | 兵科と外観、武器の装備条件を定義 | 定義値 | SortieRole |
| MachineGunSpec、LaserSpec、EquipmentCatalog、EquipmentSnapshot（新） | SampleGame.Core | 武器種別の性能、検索用定義集合、解決済み一兵科分を表す | 不変の値と ID | 上記定義 |
| LoadoutSaveData、LoadResult、SelectionState（新） | SampleGame.Core | 永続値、読込結果、表示用の候補・確定・保存状態を分離 | コピーした値 | EquipmentSnapshot |
| BattleLoadoutTableData、BattlePlayerTableData、BattleMachineGunTableData、BattleLaserTableData | SampleGame.Infrastructure | 武器種別ごとのマスターを読み取る | レコード、設定 | Core 定義 |
| OutGame と Battle の IMasterRepository / MasterRepository | SampleGame.Application / SampleGame.Infrastructure | 各セッションで定義をロードし ID で取得 | 実装がロード資産を保持 | 上記テーブル、Constant |
| ISignalBreakSaveRepository / SignalBreakSaveRepository（新） | SampleGame.Application / SampleGame.Infrastructure | SaveData の読込と一括保存 | 実装が保存先と LocalSave を管理 | LoadoutSaveData、LoadResult |
| IBattleRecordRepository / SignalBreakSaveRepository | SampleGame.Application / SampleGame.Infrastructure | Role の読み書きを廃止し戦績を維持 | 勝利数など | 兵装と同じセーブファイル |
| LoadoutModel（新） | SampleGame.Domain | 初期化、所持・適合・性能判定、保存成功時の確定 | 保存済み値、保存待ちの案、処理状態 | EquipmentCatalog、LoadoutSaveData |
| LoadoutModelStore / LoadoutDomainService（新） | SampleGame.DomainService | 前者が生成・破棄、後者が判定操作を公開 | Game 内の単一モデル | LoadoutModel |
| SortieModel / SortieDomainService | SampleGame.Domain / SampleGame.DomainService | 閲覧対象、詳細の開閉と任務選択 | OutGame の ModelStore が保持するモデル | SortieRole、後者は ModelStore |
| OutGame.SessionUseCase、SortieUseCase、LoadoutProcessor（新） | SampleGame.Application | 入場、画面操作、共通の保存・再表示手順 | 依存先のみ | 両 DomainService、各 Repository、ISortieViewModelPort、遷移は IAppNavigator |
| ISortieViewModelPort / SortieViewModel | SampleGame.Application / SampleGame.Presentation | 一覧・詳細・右欄を同一の結果から更新 | 実装が表示値、画像要求の世代とハンドルを保持 | SelectionState、ISortieRoleViewModel |
| SortieTopScreenPresenter、SortieRoleSelectScreenPresenter、SortieRoleInformationScreenPresenter、SortieBaseScreenPresenter | SampleGame.Presentation | 操作を変換し画面を Bind、直接の GetEquipment 呼び出しを廃止 | 有効期間の購読 | SortieUseCase、各画面、View 契約 |
| ISortieRoleViewModel（新）、SortieTopUIScreen、SortieRoleSelectUIScreen、SortieRoleInformationUIScreen、SortieBaseUIScreen | SampleGame.View | 行、詳細、共通装備欄、入力制限、フォーカス | 行の購読、表示部品 | SortieRoleKey、View 内の表示値 |
| SortiePlan、BattleRoster、IBattleState、WeaponInput、WeaponStatus（新） | SampleGame.Core | 出撃値、戦闘定義、戦闘状態の読取、入力、武器表示値 | 不変の伝達値 | EquipmentSnapshot、WeaponKind |
| Battle.SessionUseCase、BattleFlowUseCase、WeaponUseCase、WeaponActorProcessor | SampleGame.Application | 生成・撤収、戦闘更新、入力、武器の装着・演出 | 依存先のみ | IMasterRepository、BattleProgressDomainService、ActorCoordinator 契約、Sensor と表示 Port |
| UserInputGateway、WeaponSensorGateway | SampleGame.Infrastructure | 発射保持と押下の取得、銃口からの接触観測 | 入力購読、敵実体の登録 | WeaponUseCase、IWeaponSensorGateway、Unity Physics |
| IWeaponSensorGateway、IProjectileViewPort、IHudViewModelPort、IPlayerActorCoordinator、IWeaponActorCoordinator | SampleGame.Application | 観測、照射、計器更新、Actor 操作の境界 | なし | Core 値、Unity 型 |
| PlayerActorCoordinator、WeaponActorCoordinator | SampleGame.Lifecycle | Actor を生成し実体 ID で返却 | 各 ActorManager | Actor の Presenter、生成資産 |
| Battle の ModelStore、BattleProgressDomainService | SampleGame.DomainService | 戦闘モデルの生成・解放と Tick 順の制御 | Store がプレイヤー、武器、防衛戦を所有 | PlayerModel、WeaponModel、BattleProgressModel |
| WeaponModel、LaserModel（新）、BattleProgressModel | SampleGame.Domain | 共通装填・実弾、照射計算、敵への適用 | 残弾、装填、武器内の LaserModel が残量・押し直し・連続接触を保持、BattleProgressModel が戦況を管理 | WeaponInput、各 Spec、敵モデル |
| ProjectilePresenter、WeaponActorPresenter、HudViewModel、HudScreenPresenter | SampleGame.Presentation | ビームと接触演出、武器動作、HUD 変換と Bind | 照射ハンドル、表示値、購読 | 各表示 Port、IBeamProjectile、IHudViewModel、HudUIScreen |
| IHudViewModel、HudUIScreen、WeaponStatusUIView | SampleGame.View | 残量、装填、機器別案内を描画 | 表示部品と購読 | View 内の値 |
| IBeamProjectile / BeamProjectile | GameFramework | 既存の照射表示候補 | 再生状態 | IBeamProjectileController |

GameSessionNode.Configure で共有 Store、Service、保存実装を一度登録する。子で再登録しない。Store は internal、Service は public で Store を取るコンストラクタは internal。各子の Configure は既存の登録に契約を追加し、SortieViewModel を更新用と読取用で共有する。シーン参照は ServiceInstaller に置く。Processor は internal で各利用元が new して保持する。View は Core を参照しない。以下の型の接頭辞 OutGame、Battle は同名型の識別用。

## 2. 主要クラスの API

表の呼び出し側の層名は SampleGame. 以下を示す。契約と層を越える値型は public、実装の Port 操作は明示的実装とする。

| 所有する型 | メソッド・プロパティのシグネチャ | 公開範囲 | 呼び出し側 | 契約 |
| --- | --- | --- | --- | --- |
| OutGame.IMasterRepository | EquipmentCatalog GetEquipmentCatalog() | public | OutGame.SessionUseCase（Application） | LoadAsync 後に定義を値へコピー。欠落を未解決として残す |
| LocalSave | `UniTask SaveAsync<T>(T data, string fileName, CancellationToken ct = default)` | public | SignalBreakSaveRepository（Infrastructure） | 置換成功で正常完了。最終検査までに受理した取消は OperationCanceledException。書込・置換失敗は例外 |
| ISignalBreakSaveRepository | `UniTask<SaveLoadResultDto> LoadAsync(CancellationToken token)`、`UniTask<SaveOutcome> SaveAsync(LoadoutSaveData data, CancellationToken token)` | public | LoadoutProcessor（Application） | Missing、Loaded、Unreadable を区別。保存は LocalSave の正常完了、受理した取消、保存エラーを順に Succeeded、Canceled、Failed に変換 |
| LoadoutDomainService | void Restore(EquipmentCatalog catalog, LoadResult result)、bool TryBeginSave(string roleId, out LoadoutSaveData data)、void CompleteSave(SaveOutcome outcome) | public | LoadoutProcessor（Application） | 新規のみ初期案を生成。保存中・無効・読込不能なら開始不可。Succeeded のときだけ案を確定し、全結果で保存中を解除 |
| LoadoutModel | bool TryResolve(string roleId, out EquipmentSnapshot equipment) | public | LoadoutDomainService（DomainService） | 所持・兵科・参照・性能を照合。不適合なら false |
| LoadoutDomainService | SelectionState GetState(SortieRole? candidate)、bool TryGetConfirmed(out EquipmentSnapshot equipment) | public | SortieUseCase、LoadoutProcessor（Application） | 出撃時は保存中、確定なし、再検証失敗なら false |
| SortieDomainService | void SelectRole(SortieRole role)、SortieRole? Candidate { get; }、void ClearRole() | public | SortieUseCase（Application） | 閲覧位置だけを変更 |
| LoadoutProcessor | UniTask RestoreAsync(EquipmentCatalog catalog, CancellationToken token)、UniTask SaveAsync(string roleId, CancellationToken token) | internal | OutGame.SessionUseCase、SortieUseCase（Application） | RestoreAsync は読込と復元のみ。SaveAsync は初回・変更・再試行で共用 |
| SortieUseCase | UniTask OnTopOpenedAsync(CancellationToken token) | public | SortieTopScreenPresenter（Presentation） | 初期案が保存開始待ちのときだけ自動保存。失敗済みなら明示再試行を待つ |
| EquipmentCatalog | bool TryApplyProgress(string weaponId, WeaponProgress progress, out EquipmentSnapshot equipment) | public | LoadoutModel（Domain） | 武器に対応する兵科と定義を結合し項目別補正後の性能を検査。不正な Lv や未定義の補正は false |
| IAppNavigator | UniTask<BattleEntryResult> TransitionToBattleAsync(SortiePlan plan) | public | SortieUseCase（Application） | Started、ReturnedToTop、Canceled、RecoveryFailed。復帰先の通知は Navigator が担当 |
| OutGame.SessionUseCase | void NotifyBattleLoadFailure() | public | AppNavigator（Lifecycle） | 現在の OutGame で選択状態を再通知し、下記 Port に失敗を渡す |
| ISortieViewModelPort | void ShowBattleLoadFailure() | public | OutGame.SessionUseCase（Application） | トップに読込失敗と再出撃の案内を表示。次の出撃操作で消去 |
| SortieUseCase | void SelectRole(SortieRole role)、void OpenRoleInformation(SortieRole role)、UniTask ConfirmRoleAsync(CancellationToken token)、UniTask RetryInitialSaveAsync(CancellationToken token)、void Back() | public | 各画面 Presenter（Presentation） | 遷移中・保存中は拒否。変更再試行は同じ候補で ConfirmRoleAsync |
| ISortieViewModelPort | void SetSelection(SelectionState state) | public | LoadoutProcessor、SortieUseCase（Application） | 候補、確定、行の有効性、保存結果を一括通知 |
| SortiePlan | SortiePlan(string missionId, EquipmentSnapshot equipment, int difficulty) | public | SortieUseCase（Application） | 確定した兵科・Loadout・Player・武器 ID と強化反映済み性能を固定。BattleLoadoutId は equipment から取得 |
| Battle.SessionUseCase | UniTask LoadAsync(SortiePlan plan, CancellationToken cancellationToken) | public | BattleSessionNode（Lifecycle） | ID と資産を検査。不一致時は開始せず途中生成物を解放 |
| WeaponUseCase | void SetFireInput(bool held, bool pressed, bool pulse, bool reload) | public | UserInputGateway（Infrastructure） | 保持と押下を混ぜず WeaponInput に変換 |
| IWeaponSensorGateway | (int? TargetId, float Distance) FindBeamTarget(Ray path, float range) | public | BattleFlowUseCase（Application） | 遮蔽を考慮し最初の有効な敵実体 ID、外れは null。距離は接触点または遮蔽・射程の終点まで |
| BattleProgressDomainService | void Tick(float seconds, System.Numerics.Vector3 playerPosition, int? targetId) | public | BattleFlowUseCase（Application） | 戦闘時間と接触を渡す。終了後は加算なし |
| LaserModel | void Advance(double seconds, int? targetId, Action<int, int> applyDamage)、void Stop() | public（型は internal） | WeaponModel（Domain） | 完了間隔ごとに実体 ID と整数威力を通知。停止で連続記録を破棄 |
| BattleProgressModel | void RecordBeamHit(int enemyId, int damage) | public | BattleProgressDomainService（DomainService）が登録するコールバック | 生存中の同一実体だけに適用。実弾の Power を重ねない |
| IProjectileViewPort | void ShowBeam(string ownerId, Ray path, float distance, int? targetId)、void HideBeam(string ownerId) | public | WeaponActorProcessor（Application） | 所有者単位で開始・追従・停止。停止は繰り返し可 |
| IHudViewModelPort | void SetBattle(IBattleState state, UnityEngine.Vector3 player, UnityEngine.Vector3 direction) | public | BattleFlowUseCase（Application） | state.WeaponStatus から全項目を差し替える |

### データの契約

- 兵科 ID は文字列 0001、0002。既存 SortieRole と View の SortieRoleKey は明示対応表で変換し、列挙順を保存しない。BattleLoadout に兵科 ID、名称、特徴、アイコン、全身像、装甲、BattlePlayer 参照を置く。BattlePlayer は同じ兵科番号のキャラクターの Prefab と ActorData のキーを持つ。
- 武器 ID、対象兵科、初期所持、名称、アセット、射程、装填時間は武器種別テーブルに共通する列とする。BattleMachineGun は装弾数・一発の威力・連射間隔、BattleLaser は容量・毎秒消費・秒間ダメージ・命中間隔を同じ行に持つ。ID はテーブルをまたいで一意とし、レーザーでは最大照射時間内に1回以上の整数ダメージが成立することを検査する。
- Game の LoadoutModel が確定済み LoadoutSaveData を所有する。確定兵科 ID、所持武器 ID 集合、兵科別の装備武器 ID に加え、武器 ID ごとの WeaponProgress を保持する。兵科変更の TryBeginSave は最新の確定データ全体を複製し確定 ID だけを替える。未装備分の Lv も維持する。画像、消費量、閲覧位置は保存しない。
- Game 内の SignalBreakSaveRepository が LocalSave を所有し、兵装と戦績を SignalBreakSaveData の配下にまとめて保存する。新形式がないときは旧兵装ファイルと PlayerPrefs の戦績を引き継ぐ。書き込み成功後に確定値を更新し、読込不能な新形式への上書きは行わない。

### 保存結果と取消の境界

現行の [LocalSave.SaveAsync](../../../../../Packages/com.daitokuamy.gameframework/Scripts/Runtime/Common/Save/LocalSave.cs) は RunOnThreadPool にも ct を渡す。導入済みの UniTask.Run.cs は action 実行後にも取消を検査するため、置換済みでも取消例外になり得る。以下は基盤側の変更を含む設計で、現行の例外だけから保存結果を推測しない。

1. LocalSave の SaveAsync は型付き版と byte[] 版で同じ手順を使う。排他待ち、処理開始時、WriteSaveFile 内の CommitSaveFile には呼出元の ct を渡す。RunOnThreadPool 自体には CancellationToken.None を指定し、ワーカー内で元の ct を検査する。
2. CommitSaveFile は一時ファイル書込後、File.Move（新規）または File.Replace（更新）へ進む直前に最後の ct.ThrowIfCancellationRequested() を行う。ここで取り消したら一時ファイルを片付け、本体は未作成または旧版のまま。検査通過後の取消要求は受け付けず、ファイル操作が正常に戻った時点で成功とする。操作自体が失敗したら、同時に取消要求があっても保存エラーを返す。排他解除とメインスレッド復帰にも取消を適用しない。
3. SignalBreakSaveRepository はこの完了結果を SaveOutcome に変換する。成功後の旧キー削除に失敗した場合は記録して次回読込時に再試行し、成功を覆さない。LoadoutProcessor は待機を途中で打ち切らず、返された値で CompleteSave を一度だけ呼ぶ。以降、画面の有効性は表示更新と遷移にだけ使う。再読込と Store 解放はこの完了を待つ。

### 報酬との接続

1. [PBI-0003](../../../../../backlog/sample-game/pbi-0003-weapon-rewards-and-upgrades/README.md) 側が報酬を判定し、最新の LoadoutSaveData の所持と WeaponProgress を更新して同じ ISignalBreakSaveRepository.SaveAsync を完了してから帰還する。報酬保存と兵科保存は同時に開始しない。失敗時は以前の保存値を使う。抽選・Lv 更新規則は今回実装しない。
2. 帰還・再起動のたびに RestoreAsync が ISignalBreakSaveRepository.LoadAsync(token) で全件を再取得し、Restore が Game 内の旧記録を差し替える。GetEquipmentCatalog() は基礎性能と武器・項目・Lv 別の補正定義を返す。LoadoutModel.TryResolve が装備 ID から進行値を引き TryApplyProgress に渡す。強化記録なしは基礎値。補正は毎回基礎値から一度だけ適用し、範囲外なら装備無効とする。
3. GetState と TryGetConfirmed はともに TryResolve を使い、表示と次戦の SortiePlan に同じ性能を渡す。Battle で基礎値に戻したり再加算したりしない。

## 3. ユースケース別のクラス連携

### 初回、帰還、再起動

1. 現行の OutGameSessionNode は LoadAsync 完了後に Initialize、Activate を呼ぶ。この順序を維持する。OutGame.SessionUseCase.LoadAsync は IMasterRepository.LoadAsync と LoadoutProcessor.RestoreAsync(GetEquipmentCatalog(), token) → LoadoutDomainService.Restore まで待つ。Initialize は旧 SetRole の代わりに GetState(null) → SetSelection で初期状態を保持させる。初期案は未確定・操作不可。Activate の入力開始時にも操作条件を検査する。
2. Missing の場合のみ LoadoutModel が初期所持フラグの全武器を取得し、LoadoutConstant の両兵科分を所持・適合チェックする。両初期武器の設定不備は初期化エラーとして保存を止める。正常なら保存開始待ちにする。SortieTopScreenPresenter.Activate が入力と表示を購読し、最新値を Bind した後で OnTopOpenedAsync(scope.Token) → LoadoutProcessor.SaveAsync("0001", token) を開始する。画面遷移は保存を待たない。成功で確定印、右欄、出撃と兵科選択を有効にし「出撃」に合わせる。失敗時は確定なし。「再試行」に合わせ、RetryInitialSaveAsync またはタイトルへ戻る操作だけを許す。
3. Loaded なら保存装備を個別に TryResolve し、Constant で補完しない。未所持・別兵科用・参照不能は閲覧のみで画像と性能を消し「装備無効」。不明な確定 ID または無効な確定装備は印を外し「出撃する兵科なし」、兵科選択に合わせる。有効候補があれば再確定を案内し、両方無効なら「利用できる装備がありません」。Unreadable は自動作成・上書き・出撃を止める。全体破損の復旧手順と文言は保留。

トップの有効期間を持つ Presenter が処理を監視し、scope 終了で取消を要求する。LoadoutProcessor は受理された保存ごとに一度だけ CompleteSave を呼び、Canceled なら未確定のまま初期案を開始待ちに戻す。置換済みなら成功を反映する。解除済みの購読には通知せず、再入場の読込は先行保存の終了後に行う。SortieViewModel は最新状態を保持し、初回描画より早い完了でも Bind 時と描画時に最新の印・操作可否・フォーカスを使う。保存中はガイドとフォーカス線を隠し、Back を含む全操作を止め、解除後は入力の中立を待つ。

### 閲覧、詳細、保存、取り消し

1. Top の Presenter → SortieUseCase.OpenRoleSelection → IAppNavigator.TransitionToSortieRoleSelectAsync。確定行、先頭有効行、先頭行の順で選ぶ。上下・ホバー → SortieRoleSelectScreenPresenter → SelectRole → SortieDomainService.SelectRole → GetState(candidate) → SetSelection。中央のみ替え、右欄と印は維持。SortieViewModel は画像待ちの枠を読込中にし、世代が古い結果を解放する。
2. 決定・クリック → OpenRoleInformation(role) で対象行を同期して TransitionToSortieRoleInformationAsync。背面を止め、初期位置は「戻る」。開いた押下を消費する。左右で選択し、戻るボタンと Back は Back() で一段だけ戻す。詳細からは元の行へ、一覧からは ClearRole 後トップの兵科選択へ戻る。
3. 詳細 Presenter → ConfirmRoleAsync → LoadoutProcessor.SaveAsync → TryBeginSave → SetSelection → Repository.SaveAsync → CompleteSave → SetSelection。保存待ちの間は画面と UseCase の双方で移動、クリック、決定、戻る、Back、二重保存、出撃を止める。ガイドとフォーカス線を隠し、入力が中立に戻るまで持ち越さない。保存は一時ファイルへの書込後に一括置換し、Canceled なら案を破棄する。Succeeded なら確定し、閉じた画面には通知しない。
4. 成功時だけ確定値を交換し、印と共通右欄を更新して一覧の元の行へ戻す。失敗時は詳細で同じ候補の再試行に合わせる。戻ると旧確定で出撃可能、旧確定なしなら出撃不可。同じ兵科の再確定も保存装備を維持。トップからミッションまでの右欄と詳細の候補欄は、実弾なら装弾数（発）と一発の威力、照射なら T（秒）と D（/秒）をアイコン・シルエットごと入れ替える。

### 出撃と装着

1. SortieUseCase.OpenMissionSelection と ConfirmDeparture の承認時に TryGetConfirmed を検査する。取消なら難易度へ戻る。承認時の結果で SortiePlan を作り IAppNavigator.TransitionToBattleAsync(plan) → BattleSessionNode.SetPlan → SessionUseCase.LoadAsync。
2. Battle の IMasterRepository.FindBattleLoadout、FindBattlePlayer、FindBattleWeapon に各定義 ID を渡す。固定 player_001 を外し、生成したプレイヤーの実体 ID を BattleDomainService.PlayerId から取得して Port 検索、装着、非表示、削除に統一する。BattleRoster に解決済み性能を渡し BattleProgressDomainService.Start → ModelStore.CreateBattleProgress で満タンから始める。
3. PlayerActorCoordinator が Prefab と ActorData から生成し、WeaponActorProcessor.EquipAsync(ownerId, weapon, body, token) → WeaponActorCoordinator で手の装着点に武器を一つ付ける。0002 は Animator、移動、当たり判定、背負い装備のボーン、照射・装填モーションと銃口を登録する。ロード失敗・取消時も取得済みの分を撤収し、出撃準備に失敗を返す。

### 戦闘ロード失敗と再出撃

1. 現行の AppNavigator.Battle は handle.Exception を記録し、難易度画面に残った場合だけ任務選択を復元する。変更後は SortieUseCase.ConfirmDepartureAsync が承認後に再検証した plan を渡し、AppNavigator が遷移開始から入力を遮断する。Battle の有効化完了で Started を返す。呼出元は結果を受けて終了し、破棄され得る旧画面には触れない。
2. BattleSessionNode はモデル・Actor・HUD の取得途中の例外や取消でも Unload と共通の撤収を実行し、元のエラーを遷移ハンドルへ伝える。入力・Tick 停止 → HUD 購読解除と画面返却 → 照射・弾停止と敵登録解除 → 武器、敵、プレイヤーの返却 → Battle のモデルと資産の解放の順。取得済みのものだけを対象にし、scope 終了時の HUD 返却と二重実行しない。Game の確定兵装は残す。
3. AppNavigator は撤収完了と遷移終了を待つ。Game 終了による取消は Canceled で復帰しない。ほかの失敗・中断は難易度に残った場合も TransitionToSortieTopAsync() でトップへ戻す。既にトップなら再遷移しない。復帰先の OutGameSessionNode.Resolver から現在の SessionUseCase を取得し、NotifyBattleLoadFailure → SetSelection → ShowBattleLoadFailure を実行する。
4. トップは有効な確定装備なら「出撃」に合わせ、無効なら通常の無効復元の制限を使う。入力が中立に戻ってから遮断を解除し ReturnedToTop を返す。任務と難易度は再選択する。トップ自体の復帰失敗は RecoveryFailed として Navigator が両エラーを記録し、旧画面への入力を再開せずタイトルへの復帰を試みる。

### 照射、命中、装填

1. UserInputGateway → WeaponUseCase.SetFireInput → BattleProgressDomainService.SetWeaponInput。BattleFlowUseCase は銃口・照準・所有者から GetShotPath を求め射程と遮蔽で切る。FindBeamTarget の TargetId を Tick に渡し、同じ経路・Distance・TargetId を Present に渡す。
2. BattleFlowUseCase → BattleProgressDomainService.Tick → WeaponModel.Tick。現行の 0.1 秒上限で時間を捨てず、長い戦闘フレームを分割し押下は最初だけ渡す。実弾は保持中に連射間隔ごとに一発消費し、既存の Fired → ProjectilePresenter.Play → WeaponHitUseCase の経路で一発の威力を適用。レーザーでは実弾を生成しない。
3. レーザー保持中は外れても残量を消費。LaserModel.Advance に残量で照射できる時間までを渡す。標的変更、離脱、Stop で経過と回数をゼロにする。同一実体への連続時間が n × t に達するたび、floor(D × t × n) − floor(D × t × (n − 1)) を RecordBeamHit に渡す。整数時間単位に揃え境界を比較し、複数回分も順に処理。空と同時の最終回を含めてから停止し、自動装填に入る。余った時間は装填へ渡す。
4. 両武器とも満タン未満でのみ手動装填でき、装填中は再装填・発射を無視。回避開始で攻撃停止、新規装填を禁止し既存装填は進める。手動・自動とも完了時に満タンへ戻す。レーザーは完了時に保持中なら解除を待ち、次の押下で再開。完了時に離していれば次の押下から使える。
5. BattleFlowUseCase → WeaponActorProcessor.Present → ShowBeam で銃口と終点を更新。接触中だけ命中演出を出し、間隔未満ではダメージ表示を出さない。解除・回避・装填・終了は HideBeam。BeamProjectile の Play、Tick、StopImmediate で追従と停止を試し、継続表示に適さなければ同じ Port 内で専用表示に替える。衝突通知からの二重加算は禁止。
6. BattleFlowUseCase → IHudViewModelPort.SetBattle → HudViewModel → IHudViewModel → WeaponStatusUIView。残弾/容量（発）かエネルギー比率、別行に装填進行を描く。装填可能時だけ R/X、完了後の保持中だけ左クリック/RT の押し直しを案内。回避中は操作案内を隠し、終了時に再評価する。

### 撤収と再入場

画面非活性化で Presenter の scope と行購読を解除し、画像要求を取り消してハンドルを返す。戦闘決着・撤退では BattleFlowUseCase が入力と攻撃を止め、WeaponActorProcessor.Hide、ProjectilePresenter.StopAll、敵の UnregisterEnemy を実行。SessionUseCase が Tick と表示購読を止めて武器、プレイヤーの順に Delete し、Store とロード資産を解放する。途中失敗と通常終了で二重返却しない。Game 終了時は保存結果を確定して共有 Store を解放する。

### 検証方針

| 条件 / タスク ID（末尾2桁） | 方法と合格基準 |
| --- | --- |
| 01・02・08・13・14 / 03・04・07・09 | EditMode で初期所持全件、Constant 不整合、無効片方・両方、不明 ID、読込不能、保存失敗を注入。仕様末尾の初回・変更・無効復元の3例を実ファイルでも再現し、失敗前後の保存値、印、再試行、再起動後の出撃可否を照合 |
| 01～03・08 / 09・10・16 | PlayMode で保存を遅延し全入力の遮断、解除後の連打、戻る位置、画像の逆順完了を確認。16:9 と別比率、パッドとマウス・キーボードで全身、手元、文字、機器案内、単位、強化後の表示と次戦の一致を比較 |
| 04～07 / 01・02・12～15 | Unity で実ビーム Prefab を試し、0001 → 0002 → 0001 を反復。移動・回避・被弾・照射・装填の手と背中、照準追従、遮蔽・離脱・解除時の演出を録画。途中ロード取消、撤退、帰還後に Actor、購読、Tick、判定の残存・重複がないこと |
| 05・07・09・11・12 / 05・06・11 | 両武器で満タン、消費直後、空、装填中の回避・再入力を比較。HUD とモデルの残量・進行が一致し、レーザーは手動・自動完了時の保持で消費ゼロ、解除後の再押下でのみ再開 |
| 10・13 / 05・07・08 | EditMode で T=1、D=13、t=0.25/0.5 の列が 3,3,3,4 / 6,7。異なるフレーム分割でも計13。T=t=0.25、D=4 は1回1、t のみ0.5 または D のみ3は拒否。T=2、D=13、t=0.25 で0.85秒後に変更・離脱すると計9、再接触0.15秒で追加なし、0.25秒で3。同じ任務で両武器の射程、秒間火力、残量、装填時間を比較し採用値を決める |

### 境界条件の回帰確認

| 条件 / タスク | 操作と判定 |
| --- | --- |
| 01・08・14 / 03・04・09 | PlayMode で初期保存を同期完了、初回描画後の成功・失敗、置換前後の終了に分ける。購読前に書込がなく、受理ごとに開始・完了が各1回。保存中の全入力停止、成功時の出撃、失敗時の再試行とタイトル復帰、再入場時の印とファイルの一致を確認 |
| 02・04・06・08 / 02・04・14 | 0002 確定後、プレイヤー生成後、武器装着中、HUD 読込中にそれぞれ失敗を注入。難易度画面残存時と OutGame 再生成時の双方で返却漏れ・二重返却ゼロ、トップで失敗表示と入力復帰を確認。同じ兵装で再出撃し Actor・HUD・Tick が各一組だけ動くこと。Game 終了時は再遷移なし |
| 02・03・08 / 03・04・16 | 報酬保存をテストデータで代替し、レーザーの D が 13 から 15 になる補正と別武器の Lv を設定。帰還、同兵科再確定、0001 へ変更、再起動、0002 再選択後も両記録を維持。表示は 15/秒、次戦 t=0.25 秒で1秒連続命中の合計は15。保存失敗時は直前の値を維持 |
| 08・14 / 03・04 | 旧兵科 0002 と戦績だけを用意し初回保存を失敗させる。再試行成功で 0001、旧キーのみ削除。0002 を確定して再起動し、レーザーと元の戦績を確認 |
| 01・08 / 03・04 | EditMode で両 SaveAsync を実ファイルで検査。テスト用の同期点で最終検査前に取消し、本体未作成または旧版、作業ファイルなしを確認。検査通過後に置換エラーを注入し、同時取消でも保存失敗となることを確認 |
| 01・08・14 / 03・04・09 | 初回 0001 と変更 0001 → 0002 の各 PlayMode テストで、Move / Replace 成功直後、ワーカーが戻る前に同期点で止め、画面 scope を取り消して再開する。メインスレッド復帰後に Succeeded が1回、閉じた画面への通知が0回であること。実ファイルの兵科・装備、解放前の TryGetConfirmed、再入場後の印・右欄・出撃対象が初回は 0001 とマシンガン、変更は 0002 とレーザーで一致すること。最終検査前の取消では Canceled が1回、初回は未確定で再入場時に初期保存を再開し、変更は 0001 を維持 |

実装時はアセンブリ検査と Unity コンパイルで公開範囲と DI を確認する。

旧版からの更新では、SignalBreakSaveRepository が `Missing` を返した場合に兵科 0001 で新規作成する。初回保存成功後、または有効な SaveData を読み込めたときに、同 Repository が残っている `SignalBreak.Role` だけを `PlayerPrefs.DeleteKey` で削除し、`PlayerPrefs.Save` で反映する。初回保存の Failed・Canceled または読込不能時は削除を保留する。旧キーの削除前に中断しても次回は SaveData を優先し、勝利数・撃破数・最高スコアを維持する。
