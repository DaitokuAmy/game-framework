using SampleGame.Core;
using SampleGame.Game.Core;
using SampleGame.OutGame.Domain;

namespace SampleGame.OutGame.DomainService {
    /// <summary>
    /// 出撃準備中の兵装と保存状態を管理する
    /// </summary>
    public sealed class LoadoutDomainService {
        private readonly LoadoutModel _model = new();

        /// <summary>初回保存待ちか</summary>
        public bool Initial => _model.Initial;
        /// <summary>保存中か</summary>
        public bool Saving => _model.Saving;
        /// <summary>確定済みの兵科</summary>
        public SortieRole? Confirmed => _model.Confirmed;

        /// <summary>
        /// 読み込んだ兵装を復元する
        /// </summary>
        /// <param name="weapons">武器一覧</param>
        /// <param name="status">読込状態</param>
        /// <param name="data">保存された兵装</param>
        public void Restore(EquipmentCatalog weapons, LoadStatus status, LoadoutSaveData data) =>
            _model.Restore(weapons, status, data);

        /// <summary>
        /// 指定兵科の武器を解決する
        /// </summary>
        /// <param name="roleId">兵科 ID</param>
        public LoadoutResolutionDto ResolveEquipment(string roleId) {
            var resolved = _model.TryResolve(roleId, out var weapon);
            return new LoadoutResolutionDto(roleId, resolved ? weapon : null);
        }

        /// <summary>
        /// 有効な候補の保存を開始する
        /// </summary>
        /// <param name="roleId">兵科 ID</param>
        /// <param name="data">保存候補</param>
        public bool TryBeginSave(string roleId, out LoadoutSaveData data) => _model.TryBeginSave(roleId, out data);

        /// <summary>
        /// 対象兵科が装備できる所持武器を取得する
        /// </summary>
        /// <param name="roleId">兵科 ID</param>
        public EquipmentSnapshot[] GetAvailableWeapons(string roleId) => _model.GetAvailableWeapons(roleId);

        /// <summary>
        /// 武器変更の保存候補を作る
        /// </summary>
        /// <param name="roleId">兵科 ID</param>
        /// <param name="weaponId">武器 ID</param>
        /// <param name="data">保存候補</param>
        /// <param name="confirmRole">兵科も出撃用に確定するか</param>
        public bool TryBeginEquipmentSave(string roleId, string weaponId, out LoadoutSaveData data, bool confirmRole) =>
            _model.TryBeginEquipmentSave(roleId, weaponId, out data, confirmRole);

        /// <summary>
        /// 保存の成否を確定状態に反映する
        /// </summary>
        /// <param name="outcome">保存結果</param>
        public void CompleteSave(SaveOutcome outcome) => _model.CompleteSave(outcome);
    }
}
