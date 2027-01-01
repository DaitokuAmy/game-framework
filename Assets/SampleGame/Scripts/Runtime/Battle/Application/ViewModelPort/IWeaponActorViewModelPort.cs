namespace SampleGame.Battle.Application {
    /// <summary>
    /// 武器の表示状態を設定する
    /// </summary>
    public interface IWeaponActorViewModelPort {
        /// <summary>
        /// 装備中の武器の Body を有効または無効にする
        /// </summary>
        /// <param name="active">武器を表示するか</param>
        void SetBodyActive(bool active);
    }
}
