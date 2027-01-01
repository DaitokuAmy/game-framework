using UnityEngine;
#if USE_ANIMATION_RIGGING
using UnityEngine.Animations.Rigging;
#endif

namespace GameFramework.ActorSystem {
    /// <summary>
    /// MeshとAvatar、GameObjectの構成に応じた3D ColliderとRigを追加するBuilder
    /// </summary>
    public class ActorBody3DBuilder : IActorBodyBuilder {
        /// <inheritdoc/>
        public void Build(ActorBody body, GameObject gameObject) {
            if (!body.ContainsBodyComponent<MeshComponent>()) {
                body.AddBodyComponent(new MeshComponent());
            }

            if (!body.ContainsBodyComponent<AvatarComponent>()) {
                body.AddBodyComponent(new AvatarComponent());
            }

#if USE_ANIMATION_RIGGING
            if (!body.ContainsBodyComponent<RigComponent>() && gameObject.GetComponent<RigBuilder>() != null) {
                body.AddBodyComponent(new RigComponent());
            }
#endif

            if (!body.ContainsBodyComponent<ColliderComponent>() &&
                (gameObject.GetComponentInChildren<ColliderParts>() != null ||
                 gameObject.GetComponent<Rigidbody>() != null ||
                 gameObject.GetComponent<CharacterController>() != null)) {
                body.AddSerializedBodyComponent<ColliderComponent>();
            }

            BuildInternal(body, gameObject);
        }

        /// <summary>
        /// 標準の3D構成に続けて追加構成を組み立てる
        /// </summary>
        /// <param name="body">構築対象のActorBody</param>
        /// <param name="gameObject">制御対象のGameObject</param>
        protected virtual void BuildInternal(ActorBody body, GameObject gameObject) {
        }
    }
}
