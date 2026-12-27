using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using SampleGame.Application;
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
        private IDefenseRecordRepository _recordRepository;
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
        public UniTask LoadAsync(CancellationToken cancellationToken) => _masterRepository.LoadAsync(cancellationToken);

        /// <summary>
        /// 取得済みのマスターで OutGame のモデルを初期化する
        /// </summary>
        public void Initialize() {
            _sortieDomainService.InitializeMissions(_masterRepository.BattleMissions);

            var missionMasters = _sortieDomainService.GetMissionMasters();
            var names = missionMasters.Select(master => master.Name).ToArray();
            _sortieViewModelPort.SetRole(_recordRepository.Role);
            _sortieViewModelPort.SetMissionList(names, names.Length > 0 ? 0 : -1);
            if (names.Length == 0) {
                _sortieViewModelPort.SetMissionPreview("ミッション選択", "選択できるミッションがありません。", null);
            }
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
