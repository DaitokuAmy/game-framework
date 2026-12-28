using SampleGame.Core;

namespace SampleGame.OutGame.DomainService {
    /// <summary>
    /// 兵科の装備解決結果
    /// </summary>
    public readonly struct LoadoutResolutionDto {
        /// <summary>照会した兵科 ID</summary>
        public string RoleId { get; }
        /// <summary>解決済みの武器。装備できない場合は null</summary>
        public EquipmentSnapshot Weapon { get; }
        /// <summary>武器を装備できるか</summary>
        public bool Resolved => Weapon != null;

        /// <summary>
        /// 照会した兵科と解決済みの武器をまとめる
        /// </summary>
        /// <param name="roleId">照会した兵科 ID</param>
        /// <param name="weapon">解決済みの武器</param>
        public LoadoutResolutionDto(string roleId, EquipmentSnapshot weapon) {
            RoleId = roleId;
            Weapon = weapon;
        }
    }
}
