using System.Threading;
using Cysharp.Threading.Tasks;
using SampleGame.Application;
using SampleGame.Core;
using SampleGame.OutGame.DomainService;
using SampleGameEngine;
using VContainer;
using SampleGame.Game.Application;
using SampleGame.Game.Core;

namespace SampleGame.OutGame.Application {
    /// <summary>
    /// 出撃準備の画面操作と出撃確認を進める
    /// </summary>
    public sealed class SortieUseCase {
        [Inject]
        private IAppNavigator _appNavigator;
        [Inject]
        private IDialogNavigator _dialogNavigator;
        [Inject]
        private IUIAssetRepository _uiAssetRepository;
        [Inject]
        private SortieDomainService _domainService;
        [Inject]
        private ISortieViewModelPort _viewModelPort;
        [Inject]
        private IBattleRecordRepository _recordRepository;
        [Inject]
        private IMasterRepository _masterRepository;
        [Inject]
        private LoadoutDomainService _loadout;
        [Inject]
        private ISignalBreakSaveRepository _saveRepository;
        [Inject]
        private ISortiePreviewCoordinator _preview;

        private CancellationTokenSource _confirmation;
        private IBattleMissionMaster _previewMissionMaster;
        private int _previewVersion;
        private bool _weaponSelectionOpen;

        /// <summary>情報を表示する兵科</summary>
        public SortieRole SelectedRole => _domainService.Candidate ?? _loadout.Confirmed ?? SortieRole.Ranger;
        /// <summary>保存に成功した兵科</summary>
        public SortieRole? ConfirmedRole => _loadout.Confirmed;
        /// <summary>初期保存が必要か</summary>
        public bool Initial => _loadout.Initial;
        /// <summary>保存中か</summary>
        public bool Saving => _loadout.Saving;

        /// <summary>
        /// 兵科に設定された標準装備と主武器を取得する
        /// </summary>
        /// <param name="role">選択した兵科</param>
        public SortieEquipmentDto GetEquipment(SortieRole role) {
            return FindEquipment(role) ?? throw new System.InvalidOperationException($"標準装備がありません: {role}");
        }

        /// <summary>
        /// マスターが利用できるときに兵科の表示用装備を取得する
        /// </summary>
        /// <param name="role">選択した兵科</param>
        public SortieEquipmentDto? FindEquipment(SortieRole role) {
            var loadout = _masterRepository.FindBattleLoadout(role);
            return loadout == null ? null : new SortieEquipmentDto(loadout, _loadout.ResolveEquipment(loadout.Id).Weapon);
        }

        /// <summary>
        /// 兵科と現在の武器を出撃用のカメラへ渡す
        /// </summary>
        /// <param name="role">表示対象の兵科</param>
        /// <param name="shot">画面の構図</param>
        /// <param name="token">画面の有効期間</param>
        public UniTask<bool> ShowPreviewAsync(SortieRole role, SortieCameraShot shot, CancellationToken token) {
            if (token.IsCancellationRequested || FindEquipment(role) is not { } equipment) {
                return UniTask.FromResult(false);
            }
            var player = _masterRepository.FindBattlePlayer(equipment.Loadout.BattlePlayerId);
            return _preview.ShowAsync(shot, player, equipment.Weapon, token);
        }

        /// <summary>
        /// 一覧を優先する画面でキャラを隠す
        /// </summary>
        public void HidePreview() => _preview.Hide();

        /// <summary>
        /// 保存された防衛戦の成績を表示する
        /// </summary>
        public void ShowRecords() {
            _dialogNavigator.ShowMessageDialogAsync("戦歴確認", $"防衛成功　{_recordRepository.Wins} 回　　撃破数　{_recordRepository.Kills} 機\n最高得点　{_recordRepository.BestScore:N0} pt", decideText: "確認", cancelText: "戻る").Forget();
        }

        /// <summary>
        /// 防衛目標と操作を表示する
        /// </summary>
        public void ShowControls() {
            _dialogNavigator.ShowMessageDialogAsync("中継機を守れ", "移動 WASD / 左スティック　照準 マウス / 右スティック\n射撃 左クリック / RT　パルス 右クリック / LT　装填 R / X\nジャンプ Space / A　回避 左Ctrl / LB　ポーズ Esc / B", decideText: "確認", cancelText: "戻る").Forget();
        }

        /// <summary>
        /// ミッション一覧で候補を選択する
        /// </summary>
        /// <param name="index">ミッション一覧でのインデックス</param>
        public void SelectMission(int index) {
            var master = _domainService.GetMissionMasterAt(index);
            if (_previewMissionMaster == master) {
                return;
            }

            _previewMissionMaster = master;
            var version = ++_previewVersion;
            _viewModelPort.SetMissionPreview(master.Name, master.Description, null, isLoading: true);
            LoadMissionThumbnailAsync(master, version).Forget();
        }

        /// <summary>
        /// ミッション選択を開く
        /// </summary>
        public void OpenMissionSelection() {
            if (_appNavigator.IsTransitioning || Saving || !ConfirmedRole.HasValue) {
                return;
            }

            _domainService.ClearMissionSelection();
            _viewModelPort.SetSelectedMissionIndex(-1);
            if (_domainService.GetMissionMasters().Count > 0) {
                SelectMission(0);
            }

            _appNavigator.TransitionToSortieMissionSelectAsync().Forget();
        }

        /// <summary>
        /// 兵科選択を開く
        /// </summary>
        public void OpenRoleSelection() {
            if (_appNavigator.IsTransitioning || Initial || Saving) {
                return;
            }

            _domainService.ClearRole();
            _appNavigator.TransitionToSortieRoleSelectAsync().Forget();
        }

        /// <summary>
        /// 閲覧候補を記録して詳細を表示する
        /// </summary>
        /// <param name="role">決定した兵科</param>
        public void SelectRole(SortieRole role) {
            if (_appNavigator.IsTransitioning || Saving || Initial) {
                return;
            }

            _domainService.SelectRole(role);
            _appNavigator.TransitionToSortieWeaponSelectAsync().Forget();
        }

        /// <summary>
        /// 閲覧中の兵科に対応する武器一覧を開く
        /// </summary>
        public void OpenWeaponSelection() {
            if (_appNavigator.IsTransitioning || Initial || Saving) {
                return;
            }
            _appNavigator.TransitionToSortieWeaponSelectAsync().Forget();
        }

        /// <summary>
        /// 武器一覧の表示を開始し、候補の兵科を戻るまで保持する
        /// </summary>
        public void EnterWeaponSelection() {
            _weaponSelectionOpen = true;
        }

        /// <summary>
        /// 武器一覧に対応する中央の構図で兵科と武器を表示する
        /// </summary>
        /// <param name="weapon">一覧で閲覧している武器</param>
        /// <param name="token">一覧の有効期間</param>
        public UniTask<bool> ShowWeaponPreviewAsync(EquipmentSnapshot weapon, CancellationToken token) {
            if (token.IsCancellationRequested || FindEquipment(SelectedRole) is not { } equipment) {
                return UniTask.FromResult(false);
            }
            var player = _masterRepository.FindBattlePlayer(equipment.Loadout.BattlePlayerId);
            return _preview.ShowAsync(SortieCameraShot.WeaponSelection, player, weapon, token);
        }

        /// <summary>
        /// 閲覧中の兵科に適合する所持武器を取得する
        /// </summary>
        public EquipmentSnapshot[] GetAvailableWeapons() =>
            _loadout.GetAvailableWeapons(_masterRepository.FindBattleLoadout(SelectedRole).Id);

        /// <summary>
        /// 閲覧中の兵科に武器を装備し、保存できたら兵科選択に戻る
        /// </summary>
        /// <param name="weaponId">選択した武器 ID</param>
        /// <param name="token">画面の有効期間</param>
        public async UniTask<SaveOutcome> ConfirmWeaponAsync(string weaponId, CancellationToken token) {
            var roleId = _masterRepository.FindBattleLoadout(SelectedRole).Id;
            if (!_loadout.TryBeginEquipmentSave(roleId, weaponId, out var data, confirmRole: true)) {
                return SaveOutcome.Failed;
            }

            var outcome = await SaveLoadoutAsync(data, token);
            if (outcome == SaveOutcome.Succeeded && _weaponSelectionOpen && !token.IsCancellationRequested) {
                Back();
            }
            return outcome;
        }

        /// <summary>
        /// 初期確定または閲覧候補を保存する
        /// </summary>
        /// <param name="token">画面の有効期間</param>
        public UniTask<SaveOutcome> ConfirmRoleAsync(CancellationToken token) {
            var role = Initial ? SortieRole.Ranger : SelectedRole;
            var loadout = _masterRepository.FindBattleLoadout(role);
            return _loadout.TryBeginSave(loadout.Id, out var data)
                ? SaveLoadoutAsync(data, token)
                : UniTask.FromResult(SaveOutcome.Failed);
        }

        /// <summary>
        /// 選択したミッションを確定する
        /// </summary>
        /// <param name="index">決定したミッションの一覧でのインデックス</param>
        public void ConfirmMission(int index) {
            if (_appNavigator.IsTransitioning) {
                return;
            }

            _domainService.SelectMission(_domainService.GetMissionMasterAt(index).Id);
            SelectMission(index);
            _viewModelPort.SetSelectedMissionIndex(index);
            _appNavigator.TransitionToSortieDifficultySelectAsync().Forget();
        }

        /// <summary>
        /// 出撃の確認を表示し、承認された場合に Battle への遷移を依頼する
        /// </summary>
        /// <param name="difficulty">選択した難易度のインデックス</param>
        public void ConfirmDeparture(int difficulty) {
            if (_appNavigator.IsTransitioning || _confirmation != null || Saving || !ConfirmedRole.HasValue) {
                return;
            }

            var missionId = _domainService.SelectedMissionId;
            if (!string.IsNullOrEmpty(missionId)) {
                ConfirmDepartureAsync(missionId, difficulty).Forget();
            }
        }

        /// <summary>
        /// 出撃確認を開いている場合は取り消し、それ以外は出撃準備を一つ前の画面に戻す
        /// </summary>
        public void Back() {
            if (Saving) {
                return;
            }
            if (_weaponSelectionOpen) {
                if (!_appNavigator.IsTransitioning) {
                    _weaponSelectionOpen = false;
                    _domainService.ClearRole();
                    _appNavigator.Back();
                }
                return;
            }
            if (_domainService.Candidate.HasValue) {
                _domainService.ClearRole();
                _viewModelPort.SetRole(ConfirmedRole);
            }
            if (_confirmation != null) {
                _confirmation.Cancel();
                return;
            }

            if (!_appNavigator.IsTransitioning) {
                _appNavigator.Back();
            }
        }

        /// <summary>
        /// 出撃確認の結果を待ち、承認された場合に出撃する
        /// </summary>
        /// <param name="missionId">出撃先のミッション ID</param>
        /// <param name="difficulty">選択した難易度</param>
        private async UniTaskVoid ConfirmDepartureAsync(string missionId, int difficulty) {
            var equipment = GetEquipment(ConfirmedRole.Value);
            var loadout = equipment.Loadout;
            var weapon = equipment.Weapon;
            var plan = new SortiePlan(missionId, loadout.Id, difficulty, weapon);
            using var confirmation = new CancellationTokenSource();
            _confirmation = confirmation;
            bool isCanceled;
            bool confirmed;
            try {
                (isCanceled, confirmed) = await _dialogNavigator.ShowMessageDialogAsync("出撃確認", $"{plan.Rank}　/　{weapon.Name}　/　装甲 {loadout.Armor}\n中継機を守り、全３波を撃退してください。",
                    decideText: "出撃", cancellationToken: confirmation.Token).SuppressCancellationThrow();
            }
            finally {
                _confirmation = null;
            }

            if (!isCanceled && confirmed && !confirmation.IsCancellationRequested && !Saving &&
                ConfirmedRole == loadout.Role && _loadout.ResolveEquipment(loadout.Id).Weapon is { } current &&
                current.Id == plan.WeaponId) {
                await _appNavigator.TransitionToBattleAsync(plan);
            }
        }

        /// <summary>
        /// 選択中のミッションのサムネイルを表示状態に反映する
        /// </summary>
        /// <param name="master">サムネイルを取得するミッション</param>
        /// <param name="version">読み込み開始時の選択バージョン</param>
        private async UniTaskVoid LoadMissionThumbnailAsync(IBattleMissionMaster master, int version) {
            var request = new MissionThumbnailAssetRequest(master.ThumbnailAssetKey);
            var (isCanceled, thumbnail) = await _uiAssetRepository.LoadThumbnailAsync(request, default).SuppressCancellationThrow();
            if (!isCanceled && version == _previewVersion) {
                _viewModelPort.SetMissionPreview(master.Name, master.Description, thumbnail);
            }
        }

        /// <summary>
        /// セーブの置換結果をドメインと画面へ通知する
        /// </summary>
        /// <param name="data">保存候補</param>
        /// <param name="token">画面の有効期間</param>
        private async UniTask<SaveOutcome> SaveLoadoutAsync(LoadoutSaveData data, CancellationToken token) {
            var outcome = await _saveRepository.SaveAsync(data, token);
            _loadout.CompleteSave(outcome);
            if (outcome == SaveOutcome.Succeeded && !token.IsCancellationRequested) {
                _viewModelPort.SetRole(_loadout.Confirmed);
            }
            return outcome;
        }
    }
}
