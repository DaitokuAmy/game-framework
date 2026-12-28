using System;
using System.Linq;
using SampleGame.Core;
using static SampleGame.Game.Domain.LoadoutConstants;
using SampleGame.Game.Core;

namespace SampleGame.Game.Domain {
    /// <summary>
    /// 所持品と装備の適合を確認し、保存できた兵科だけを確定する
    /// </summary>
    public sealed class LoadoutModel {
        private EquipmentCatalog _catalog;
        private LoadoutSaveData _data;
        private LoadoutSaveData _pending;

        /// <summary>初回保存を待っているか</summary>
        public bool Initial { get; private set; }
        /// <summary>保存処理中か</summary>
        public bool Saving => _pending != null;
        /// <summary>確定済みの有効な兵科</summary>
        public SortieRole? Confirmed => !Initial && TryResolve(_data?.confirmedRoleId, out _)
            ? _data.confirmedRoleId == RangerId ? SortieRole.Ranger : SortieRole.WingDiver
            : null;

        /// <summary>
        /// ファイルがない場合のみ初期装備を作る
        /// </summary>
        /// <param name="weapons">ロード済みの武器一覧</param>
        /// <param name="status">読込結果</param>
        /// <param name="data">読込済みの兵装</param>
        public void Restore(EquipmentCatalog weapons, LoadStatus status, LoadoutSaveData data) {
            _catalog = weapons;
            Initial = status == LoadStatus.Missing;
            _data = Initial ? new LoadoutSaveData {
                version = 1,
                confirmedRoleId = RangerId,
                ownedWeaponIds = weapons.Weapons.Where(weapon => weapon.InitiallyOwned).Select(weapon => weapon.Id).ToArray(),
                equipment = new[] {
                    new LoadoutSaveData.Equipment { roleId = RangerId, weaponId = RangerWeaponId },
                    new LoadoutSaveData.Equipment { roleId = WingDiverId, weaponId = WingDiverWeaponId }
                },
                progress = Array.Empty<LoadoutSaveData.WeaponProgress>()
            } : data;
        }

        /// <summary>
        /// 保存済みの装備が所持済みで対象兵科に適合するか調べる
        /// </summary>
        /// <param name="roleId">兵科 ID</param>
        /// <param name="weapon">解決した武器</param>
        public bool TryResolve(string roleId, out EquipmentSnapshot weapon) {
            weapon = null;
            if (_data == null || roleId != RangerId && roleId != WingDiverId) {
                return false;
            }

            var matches = _data.equipment.Where(item => item.roleId == roleId).ToArray();
            if (matches.Length != 1 || !_data.ownedWeaponIds.Contains(matches[0].weaponId)) {
                return false;
            }

            var id = matches[0].weaponId;
            var progress = _data.progress.Where(item => item.weaponId == id).ToArray();
            if (progress.Length > 1 || !_catalog.TryApplyProgress(id, progress.FirstOrDefault(), out var resolved) ||
                resolved.RoleId != roleId) {
                return false;
            }
            weapon = resolved;
            return true;
        }

        /// <summary>
        /// 二重保存を防ぎ、最新の所持品を含む保存候補を作る
        /// </summary>
        /// <param name="roleId">確定する兵科 ID</param>
        /// <param name="data">保存候補</param>
        public bool TryBeginSave(string roleId, out LoadoutSaveData data) {
            data = null;
            if (Saving || !TryResolve(roleId, out _) ||
                Initial && (roleId != RangerId || !TryResolve(WingDiverId, out _))) {
                return false;
            }

            _pending = _data.WithRole(roleId);
            data = _pending;
            return true;
        }

        /// <summary>
        /// 置換成功時だけ候補を確定する
        /// </summary>
        /// <param name="outcome">ファイル操作の完了結果</param>
        public void CompleteSave(SaveOutcome outcome) {
            if (outcome == SaveOutcome.Succeeded) {
                _data = _pending;
                Initial = false;
            }
            _pending = null;
        }
    }
}
