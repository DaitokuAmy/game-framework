namespace SampleGame.Core {
    /// <summary>
    /// 兵科別の標準装備のマスター
    /// </summary>
    public interface IBattleLoadoutMaster {
        /// <summary>兵科別の標準装備マスターの ID</summary>
        string Id { get; }
        /// <summary>装備を使う兵科</summary>
        SortieRole Role { get; }
        /// <summary>装甲の上限</summary>
        int Armor { get; }
        /// <summary>操作キャラクターの BattlePlayer ID</summary>
        string BattlePlayerId { get; }
    }
}
