#if USE_VCONTAINER
using VContainer;
#endif

namespace GameFramework.NavigationSystem {
    /// <summary>
    /// 最上位または別の Session の配下に置ける NavNode
    /// </summary>
    public abstract class SessionNode : NavNode, ISessionNode {
        /// <inheritdoc/>
        protected override bool IsParallelLoading => false;

#if USE_VCONTAINER
        /// <summary>
        /// Session が所有するサービスを登録する
        /// </summary>
        protected virtual void Configure(IContainerBuilder builder) { }

        /// <inheritdoc/>
        internal sealed override IObjectResolver CreateOwnedObjectResolver(IObjectResolver parentResolver) {
            if (parentResolver != null) {
                return parentResolver.CreateScope(Configure);
            }

            var builder = new ContainerBuilder();
            Configure(builder);
            return builder.Build();
        }
#endif
    }
}
