using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using SampleGame.Application;
using SampleGame.Game.Application;
using SampleGame.OutGame.DomainService;
using VContainer;

namespace SampleGame.OutGame.Application {
    /// <summary>
    /// OutGame セッションのロード、初期化、入力受付を担う
    /// </summary>
    public sealed class SessionUseCase {
        [Inject]
        private IMasterRepository _masterRepository;
        [Inject]
        private LoadoutDomainService _loadout;
        [Inject]
        private ISignalBreakSaveRepository _saveRepository;
        [Inject]
        private IDialogNavigator _dialogNavigator;
        [Inject]
        private SortieDomainService _sortieDomainService;
        [Inject]
        private IUserInputGateway _userInputGateway;
        [Inject]
        private ISortieViewModelPort _sortieViewModelPort;

        /// <summary>
        /// OutGame セッションで使うマスターを読み込む
        /// </summary>
        /// <param name="cancellationToken">ロードを中止するトークン</param>
        public async UniTask LoadAsync(CancellationToken cancellationToken) {
            await _masterRepository.LoadAsync(cancellationToken);
            await UniTask.WaitUntil(() => !_loadout.Saving, cancellationToken: cancellationToken);
            var result = await _saveRepository.LoadAsync(cancellationToken);
            _loadout.Restore(_masterRepository.GetEquipmentCatalog(), result.Status, result.Data);
        }

        /// <summary>
        /// 取得済みのマスターで OutGame のモデルを初期化する
        /// </summary>
        public void Initialize() {
            _sortieDomainService.InitializeMissions(_masterRepository.BattleMissions);

            var missionMasters = _sortieDomainService.GetMissionMasters();
            var names = missionMasters.Select(master => master.Name).ToArray();
            _sortieViewModelPort.SetRole(_loadout.Confirmed);
            _sortieViewModelPort.SetMissionList(names, names.Length > 0 ? 0 : -1);
            if (names.Length == 0) {
                _sortieViewModelPort.SetMissionPreview("ミッション選択", "選択できるミッションがありません。", null);
            }
        }

        /// <summary>
        /// 復帰後の画面に兵装と再出撃の案内を表示する
        /// </summary>
        public void NotifyBattleLoadFailure() {
            _sortieDomainService.ClearMissionSelection();
            _sortieViewModelPort.SetRole(_loadout.Confirmed);
            _dialogNavigator.ShowMessageDialogAsync("出撃できませんでした", "戦闘の読み込みに失敗しました。任務を選び直してください。",
                decideText: "確認", cancelText: "戻る").Forget();
        }

        /// <summary>
        /// OutGame の入力受付を開始する
        /// </summary>
        public void Activate() {
            _userInputGateway.Enable();
        }

        /// <summary>
        /// OutGame の入力受付を終了する
        /// </summary>
        public void Deactivate() {
            _userInputGateway.Disable();
        }
    }
}
