#if !USE_VCONTAINER
using System;

namespace GameFramework {
    /// <summary>
    /// 構築中のコンテナへサービスを登録する
    /// </summary>
    public interface IServiceRegistry {
        /// <summary>
        /// 最初の解決時に生成して登録元のコンテナが所有するサービスを登録する
        /// </summary>
        /// <typeparam name="T">登録と解決に使うサービスの型</typeparam>
        /// <param name="create">登録元の Resolver を受け取り、サービスを生成するファクトリ</param>
        void Register<T>(Func<IServiceResolver, T> create) where T : class;

        /// <summary>
        /// 生成済みのサービスを登録し、指定された場合に所有権も引き受ける
        /// </summary>
        /// <typeparam name="T">登録と解決に使うサービスの型</typeparam>
        /// <param name="instance">登録する生成済みのサービス</param>
        /// <param name="ownsInstance">コンテナが所有権を引き受ける場合は true</param>
        void RegisterInstance<T>(T instance, bool ownsInstance = false) where T : class;
    }
}
#endif
