#if USE_VCONTAINER
using VContainer;
#else
using System;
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
        /// VContainer に Session のサービスを登録する
        /// </summary>
        /// <param name="builder">Session が所有する VContainer の登録先</param>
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
#else
        /// <summary>
        /// 標準または独自のコンテナに Session のサービスを登録する
        /// </summary>
        /// <param name="registry">Session が所有するコンテナの登録先</param>
        protected virtual void Configure(IServiceRegistry registry) { }

        /// <inheritdoc/>
        internal sealed override (IServiceResolver Resolver, IDisposable Owner) CreateOwnedServices(IServiceResolver parentResolver) {
            var createContainer = Engine.SessionContainerFactory;
            if (createContainer != null) {
                var scope = createContainer(parentResolver, Configure);
                if (scope.Resolver == null || scope.Owner == null) {
                    scope.Owner?.Dispose();
                    throw new InvalidOperationException("The session container factory must return a resolver and an owner.");
                }

                return scope;
            }

            var container = new ServiceContainer(parentResolver);
            try {
                Configure(container);
                container.Seal();
                return (container, container);
            }
            catch {
                container.Dispose();
                throw;
            }
        }
#endif
    }
}
