using UnityEngine;
#if USE_VCONTAINER
using VContainer;
#endif

namespace GameFramework.NavigationSystem {
    /// <summary>
    /// シーンまたは Prefab のサービスを所属 Session に登録する
    /// </summary>
    public abstract class ServiceInstaller : MonoBehaviour {
#if USE_VCONTAINER
        /// <summary>
        /// Session のサービス登録を構成する
        /// </summary>
        /// <param name="builder">Session の登録先</param>
        protected abstract void Configure(IContainerBuilder builder);

        /// <summary>
        /// Session の構築時にこの Installer の登録処理を呼び出す
        /// </summary>
        /// <param name="builder">Session の登録先</param>
        internal void Install(IContainerBuilder builder) => Configure(builder);
#else
        /// <summary>
        /// Session のサービス登録を構成する
        /// </summary>
        /// <param name="registry">Session の登録先</param>
        protected abstract void Configure(IServiceRegistry registry);

        /// <summary>
        /// Session の構築時にこの Installer の登録処理を呼び出す
        /// </summary>
        /// <param name="registry">Session の登録先</param>
        internal void Install(IServiceRegistry registry) => Configure(registry);
#endif
    }
}
