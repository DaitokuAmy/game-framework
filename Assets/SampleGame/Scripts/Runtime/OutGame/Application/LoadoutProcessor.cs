using System.Threading;
using Cysharp.Threading.Tasks;
using SampleGame.Application;
using SampleGame.Core;
using SampleGame.Game.Application;
using SampleGame.Game.Core;
using SampleGame.Game.DomainService;

namespace SampleGame.OutGame.Application {
    /// <summary>
    /// 兵装の復元と確定処理を順に実行する
    /// </summary>
    internal sealed class LoadoutProcessor {
        private readonly LoadoutDomainService _service;
        private readonly ISignalBreakSaveRepository _repository;
        private readonly ISortieViewModelPort _view;

        /// <summary>
        /// 兵装の保持先、保存先、通知先を受け取る
        /// </summary>
        /// <param name="service">ゲーム中の兵装</param>
        /// <param name="repository">保存先</param>
        /// <param name="view">画面への通知先</param>
        public LoadoutProcessor(LoadoutDomainService service, ISignalBreakSaveRepository repository, ISortieViewModelPort view) {
            _service = service;
            _repository = repository;
            _view = view;
        }

        /// <summary>
        /// 先行する保存が確定してから最新の兵装を読み直す
        /// </summary>
        /// <param name="masters">ロード済みのマスター</param>
        /// <param name="token">読込の取消</param>
        public async UniTask RestoreAsync(IMasterRepository masters, CancellationToken token) {
            await UniTask.WaitUntil(() => !_service.Saving, cancellationToken: token);
            var result = await _repository.LoadAsync(token);
            _service.Restore(masters.GetEquipmentCatalog(), result.Status, result.Data);
        }

        /// <summary>
        /// 保存結果を反映した後で有効な画面に確定値を通知する
        /// </summary>
        /// <param name="roleId">確定候補の兵科 ID</param>
        /// <param name="token">画面の有効期間</param>
        public async UniTask<SaveOutcome> SaveAsync(string roleId, CancellationToken token) {
            if (!_service.TryBeginSave(roleId, out var data)) {
                return SaveOutcome.Failed;
            }

            var outcome = await _repository.SaveAsync(data, token);
            _service.CompleteSave(outcome);
            if (outcome == SaveOutcome.Succeeded && !token.IsCancellationRequested) {
                _view.SetRole(_service.Confirmed.Value);
            }
            return outcome;
        }
    }
}
