#if !USE_VCONTAINER
namespace GameFramework {
    /// <summary>
    /// スコープから登録済みのサービスを解決する
    /// </summary>
    public interface IServiceResolver {
        /// <summary>
        /// 登録されたサービスを取得する
        /// </summary>
        /// <typeparam name="T">解決するサービスの登録型</typeparam>
        T Resolve<T>() where T : class;
    }
}
#endif
