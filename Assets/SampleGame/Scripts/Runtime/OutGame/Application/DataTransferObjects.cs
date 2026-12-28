using SampleGame.Core;

namespace SampleGame.OutGame.Application {
    /// <summary>
    /// 選択中の兵科と解決済みの出撃装備
    /// </summary>
    public readonly struct SortieEquipmentDto {
        /// <summary>兵科の装備定義</summary>
        public IBattleLoadoutMaster Loadout { get; }
        /// <summary>強化後の武器</summary>
        public EquipmentSnapshot Weapon { get; }

        /// <summary>
        /// 兵科の装備情報をまとめる
        /// </summary>
        /// <param name="loadout">兵科の装備定義</param>
        /// <param name="weapon">強化後の武器</param>
        public SortieEquipmentDto(IBattleLoadoutMaster loadout, EquipmentSnapshot weapon) {
            Loadout = loadout;
            Weapon = weapon;
        }
    }
}
