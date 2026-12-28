using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameFramework;
using GameFramework.ActorSystem;
using GameFramework.AssetSystem;
using SampleGame.Core;
using SampleGame.Infrastructure;
using SampleGame.Lifecycle;
using SampleGame.OutGame.Application;
using SampleGame.OutGame.View;
using SampleGameEngine;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SampleGame.OutGame.Lifecycle {
    /// <summary>
    /// 出撃画面の撮影とキャラクターの生成・解放を管理する
    /// </summary>
    internal sealed class SortiePreviewCoordinator : ISortiePreviewCoordinator, IDisposable {
        private readonly Scene _scene;
        private readonly UIScreenRoot _screenRoot;
        private readonly SimpleAssetStorage _assets = new(AssetUtility.CreateAssetLoaders());

        private GameObject _root;
        private ActorBody _character;
        private SortieCameraActorView _camera;
        private (string Player, string Weapon) _displayed;
        private int _requestVersion;
        private bool _disposed;

        /// <summary>
        /// 撮影対象の配置先と UI ルートを受け取る
        /// </summary>
        /// <param name="scene">出撃準備のシーン</param>
        /// <param name="screenRoot">Main が所有する UI ルート</param>
        public SortiePreviewCoordinator(Scene scene, UIScreenRoot screenRoot) {
            _scene = scene;
            _screenRoot = screenRoot;
        }

        /// <inheritdoc/>
        public async UniTask<bool> ShowAsync(SortieCameraShot shot, IBattlePlayerMaster player, IBattleWeaponMaster weapon, CancellationToken token) {
            if (_disposed || token.IsCancellationRequested || !_scene.isLoaded) {
                return false;
            }
            var version = ++_requestVersion;
            var layer = LayerMask.NameToLayer("SortiePreview");
            if (layer < 0) {
                return false;
            }

            var playerRequest = new CharacterPrefabAssetRequest(player?.AssetKey);
            if (!playerRequest.IsValid) {
                Hide();
                return false;
            }
            var requested = (player.Id, weapon?.Id);
            if (_character != null && _displayed == requested) {
                _camera.SelectShot((int)shot);
                _character.GetComponent<SortieCharacterActorView>().SetFacing(shot == SortieCameraShot.WeaponSelection);
                _character.SetActive(true);
                return true;
            }
            if (_character != null) {
                _character.SetActive(false);
            }

            try {
                var cameraRequest = new CameraPrefabAssetRequest("sortie");
                var cameraPrefab = await _assets.LoadAsync<GameObject>(cameraRequest.Address, token);
                if (_disposed || version != _requestVersion || token.IsCancellationRequested || cameraPrefab == null) {
                    return false;
                }

                EnsureCamera(cameraPrefab);
                _camera.SelectShot((int)shot);
                var dataRequest = new BattleCharacterActorDataRequest(player.DataKey);
                var (prefab, data) = await UniTask.WhenAll(
                    _assets.LoadAsync<GameObject>(playerRequest.Address, token),
                    _assets.LoadAsync<BattleCharacterActorData>(dataRequest.Address, token));
                GameObject weaponPrefab = null;
                BattleWeaponActorData weaponData = null;
                if (weapon != null) {
                    var weaponRequest = new WeaponPrefabAssetRequest(weapon.AssetKey);
                    var weaponDataRequest = new BattleWeaponActorDataRequest(weapon.DataKey);
                    (weaponPrefab, weaponData) = await UniTask.WhenAll(
                        _assets.LoadAsync<GameObject>(weaponRequest.Address, token),
                        _assets.LoadAsync<BattleWeaponActorData>(weaponDataRequest.Address, token));
                }
                if (_disposed || version != _requestVersion || token.IsCancellationRequested || prefab == null || data == null) {
                    return false;
                }
                ReleaseCharacter();
                var instance = Object.Instantiate(prefab, _root.transform);
                instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0, 18, 0));
                _character = new ActorBody(instance, new ActorBody3DBuilder());
                var view = instance.AddComponent<SortieCharacterActorView>();
                view.Attach(data.LocomotionController, weaponPrefab, weaponData != null ? weaponData.GripOffset : Vector3.zero, layer);
                view.SetFacing(shot == SortieCameraShot.WeaponSelection);
                _displayed = requested;
                return true;
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested) {
                return false;
            }
            catch (Exception exception) {
                ReleaseCharacter();
                DebugLog.Exception(exception);
                return false;
            }
        }

        /// <inheritdoc/>
        public void Hide() {
            _requestVersion++;
            if (_character != null) {
                _character.SetActive(false);
            }
        }

        /// <inheritdoc/>
        public void Release() {
            Hide();
            ReleaseCharacter();
            if (_root != null) {
                _screenRoot.SetBackgroundCamera(null);
                _root.SetActive(false);
                Object.Destroy(_root);
            }
            _root = null;
            _camera = null;
        }

        /// <inheritdoc/>
        public void Dispose() {
            _disposed = true;
            Release();
            _assets.Dispose();
        }

        /// <summary>
        /// 表示中の素体を装備とともに解放する
        /// </summary>
        private void ReleaseCharacter() {
            if (_character == null) {
                return;
            }

            _character.SetActive(false);
            _character.Dispose();
            _character = null;
            _displayed = default;
        }

        /// <summary>
        /// 調整済みのカメラと照明をシーンに置く
        /// </summary>
        /// <param name="prefab">出撃用カメラリグ</param>
        private void EnsureCamera(GameObject prefab) {
            if (_root != null) {
                return;
            }
            var rig = Object.Instantiate(prefab);
            var camera = rig.GetComponentInChildren<SortieCameraActorView>();
            if (camera == null || camera.Camera == null) {
                Object.Destroy(rig);
                throw new InvalidOperationException("出撃カメラの構成が不正です");
            }
            SceneManager.MoveGameObjectToScene(rig, _scene);
            _root = rig;
            _camera = camera;
            _screenRoot.SetBackgroundCamera(camera.Camera);
        }
    }
}
