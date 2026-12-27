using System.Threading;
using Cysharp.Threading.Tasks;
using SampleGame.Application;
using SampleGame.Core;
using SampleGame.OutGame.DomainService;
using SampleGameEngine;
using VContainer;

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
        private IDefenseRecordRepository _recordRepository;
        [Inject]
        private IMasterRepository _masterRepository;

        private CancellationTokenSource _confirmation;
        private IBattleMissionMaster _previewMissionMaster;
        private int _previewVersion;

        /// <summary>情報を表示する兵科</summary>
        public SortieRole SelectedRole => _recordRepository.Role;

        /// <summary>
        /// 兵科に設定された標準装備と主武器を取得する
        /// </summary>
        /// <param name="role">選択した兵科</param>
        public (IBattleLoadoutMaster Loadout, IBattleWeaponMaster Weapon) GetEquipment(SortieRole role) {
            var loadout = _masterRepository.FindBattleLoadout(role) ?? throw new System.InvalidOperationException($"標準装備がありません: {role}");
            var weapon = _masterRepository.FindBattleWeapon(loadout.BattleWeaponId) ?? throw new System.InvalidOperationException($"主武器がありません: {loadout.BattleWeaponId}");
            return (loadout, weapon);
        }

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
            _dialogNavigator.ShowMessageDialogAsync("中継機を守れ", "移動 WASD / 左スティック　照準 マウス / 右スティック\n射撃 左クリック / RT　パルス 右クリック / LT　装填 R / X\nジャンプ Space / A　回避 左Ctrl / LB　撤退 Esc / B", decideText: "確認", cancelText: "戻る").Forget();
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
            if (_appNavigator.IsTransitioning) {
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
            if (_appNavigator.IsTransitioning) {
                return;
            }

            _appNavigator.TransitionToSortieRoleSelectAsync().Forget();
        }

        /// <summary>
        /// 選択した兵科を確定する
        /// </summary>
        /// <param name="role">決定した兵科</param>
        public void ConfirmRole(SortieRole role) {
            if (_appNavigator.IsTransitioning) {
                return;
            }

            _recordRepository.Role = role;
            _viewModelPort.SetRole(role);
            _appNavigator.TransitionToSortieRoleInformationAsync().Forget();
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
            if (_appNavigator.IsTransitioning || _confirmation != null) {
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
            var (loadout, weapon) = GetEquipment(SelectedRole);
            var plan = new SortiePlan(missionId, loadout.Id, difficulty);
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

            if (!isCanceled && confirmed && !confirmation.IsCancellationRequested) {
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
    }
}
