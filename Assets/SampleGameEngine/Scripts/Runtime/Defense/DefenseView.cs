using System.Collections.Generic;
using UnityEngine;

namespace SampleGameEngine {
    /// <summary>
    /// 中継機と群れを描画し、戦闘中の一時的な演出を管理する
    /// </summary>
    public sealed partial class DefenseView : MonoBehaviour {
        private static readonly Color32 Steel = new(32, 47, 72, 255);
        private static readonly Color32 Amber = new(255, 84, 4, 0);
        private static readonly Color32 Red = new(252, 12, 24, 0);
        private static readonly Color32 Cyan = new(8, 210, 245, 0);
        private static readonly Color32 Light = new(239, 249, 255, 0);

        [SerializeField, Tooltip("戦闘エフェクト用シェーダー")]
        private Shader _shader;
        [SerializeField, Tooltip("右手に追従する主武器")]
        private Transform _weaponPrefab;
        [SerializeField, Tooltip("全機種共通の機体")]
        private Transform _dronePrefab;
        [SerializeField, Tooltip("突撃機の装甲")]
        private Material _strikerArmor;
        [SerializeField, Tooltip("狙撃機の装甲")]
        private Material _sniperArmor;
        [SerializeField, Tooltip("指揮機の装甲")]
        private Material _commanderArmor;
        [SerializeField, Tooltip("被弾時の発光")]
        private Material _flashArmor;

        private readonly List<(Vector3 Center, float Time)> _bursts = new();
        private readonly List<(Transform Root, MeshRenderer Hull)> _drones = new();

        private Material _material;
        private DefenseMesh _fleet;
        private Transform _weapon;
        private int _droneCount;
        private Transform _grip;
        private Transform _support;
        private Quaternion _gripOffset;
        private Vector3 _relay;
        private Vector3 _player;
        private Vector3 _forward;
        private Vector3 _aim;
        private Vector3 _traceStart;
        private Vector3 _traceEnd;
        private Vector3 _pulseCenter;
        private float _traceTime;
        private float _reloadRatio;
        private float _pulseTime;

        /// <summary>
        /// 表示用リソースを解放する
        /// </summary>
        private void OnDestroy() {
            _fleet?.Dispose();
            Destroy(_material);
            ReleaseSound();
        }

        /// <summary>
        /// 戦場を初期化して一回分の描画を開始する
        /// </summary>
        /// <param name="relay">中継機の位置</param>
        /// <param name="player">プレイヤーの位置</param>
        /// <param name="aim">画面中央のレイ</param>
        public void Begin(Vector3 relay, Transform player, Ray aim) {
            if (_material == null) {
                _material = new Material(_shader);
                _fleet = new DefenseMesh(transform, _material, "Drone swarm");
                var animator = player.GetComponentInChildren<Animator>();
                if (animator != null && animator.isHuman) {
                    _grip = animator.GetBoneTransform(HumanBodyBones.RightHand);
                    _support = animator.GetBoneTransform(HumanBodyBones.LeftHand);
                }

                _weapon = Instantiate(_weaponPrefab, transform);
                _relay = relay;
                InitializeSound();
            }

            _weapon.gameObject.SetActive(true);
            _droneCount = 0;
            _player = player.position;
            _forward = Vector3.ProjectOnPlane(aim.direction, Vector3.up).normalized;
            DrawRelay();
            _aim = aim.direction;
        }

        /// <summary>
        /// 表示を終了する
        /// </summary>
        public void Hide() {
            if (_weapon != null) {
                _weapon.gameObject.SetActive(false);
            }

            _droneCount = 0;
            HideUnusedDrones();
            _bursts.Clear();
            _fleet?.Submit();
        }

        /// <summary>
        /// 飛行機械を描き、予告円を更新する
        /// </summary>
        /// <param name="id">機体番号</param>
        /// <param name="position">機体中心</param>
        /// <param name="sniper">狙撃機か</param>
        /// <param name="boss">指揮機か</param>
        /// <param name="flash">被弾直後か</param>
        /// <param name="target">爆撃位置</param>
        /// <param name="warning">予告中の残り秒数</param>
        public void DrawDrone(int id, Vector3 position, bool sniper, bool boss, bool flash, Vector3 target, float warning) {
            var forward = Vector3.ProjectOnPlane((sniper || boss ? _player : _relay) - position, Vector3.up).normalized;
            if (_droneCount == _drones.Count) {
                var root = Instantiate(_dronePrefab, transform);
                _drones.Add((root, root.GetComponentInChildren<MeshRenderer>()));
            }

            var drone = _drones[_droneCount++];
            drone.Root.gameObject.SetActive(true);
            var armor = flash ? _flashArmor : boss ? _commanderArmor : sniper ? _sniperArmor : _strikerArmor;
            if (drone.Hull.sharedMaterial != armor) {
                drone.Hull.sharedMaterial = armor;
            }

            float size = boss ? 2.35f : sniper ? 1.0f : 0.76f;
            float bank = Mathf.Sin(Time.time * 3.0f + id) * 9.0f;
            var rotation = Quaternion.LookRotation(forward == Vector3.zero ? Vector3.forward : forward) * Quaternion.Euler(0.0f, 0.0f, bank);
            drone.Root.SetPositionAndRotation(position, rotation);
            drone.Root.localScale = Vector3.one * (size * 3.0f);
            if (warning > 0.0f) {
                float radius = boss ? 4.0f : 2.6f;
                var point = target + Vector3.up * 0.15f;
                _fleet.Ring(point, radius, 0.14f, Red);
                _fleet.Ring(point, radius * warning / 1.6f, 0.06f, Amber);
                _fleet.Beam(position, point, 0.022f, Red);
            }
        }

        /// <summary>
        /// 命中または自爆地点に破片を出す
        /// </summary>
        /// <param name="point">爆心</param>
        public void Explode(Vector3 point) {
            _bursts.Add((point, Time.time));
            PlayExplosion();
        }

        /// <summary>
        /// 武器の軌跡と破片を描画してフレームを確定する
        /// </summary>
        /// <param name="fired">射撃したか</param>
        /// <param name="impact">弾道の終点</param>
        /// <param name="pulse">パルスを発動したか</param>
        /// <param name="reloadRatio">装填の残り時間の比率</param>
        public void Submit(bool fired, Vector3 impact, bool pulse, float reloadRatio) {
            if ((_reloadRatio > 0.0f) != (reloadRatio > 0.0f)) {
                _sound.PlayOneShot(_magazine, 0.35f);
            }

            if (_reloadRatio <= 0.0f && reloadRatio > 0.0f && _grip != null) {
                _gripOffset = Quaternion.Inverse(_grip.rotation) * _weapon.rotation;
            }

            _reloadRatio = reloadRatio;
            HideUnusedDrones();
            if (_weapon.gameObject.activeSelf) {
                DrawWeapon(_aim);
            }

            if (fired) {
                _traceEnd = impact;
                _traceTime = Time.time + 0.072f;
                PlayShot();
            }

            if (pulse) {
                _pulseTime = Time.time + 0.55f;
                _pulseCenter = _player;
                PlayPulse();
            }

            if (_traceTime > Time.time) {
                _fleet.Beam(_traceStart, _traceEnd, 0.026f, Cyan);
                _fleet.Flare(_traceStart, 0.48f, Light);
                _fleet.Flare(_traceEnd, 0.65f, Cyan);
            }

            if (_pulseTime > Time.time) {
                float radius = (1.0f - (_pulseTime - Time.time) / 0.55f) * 16.0f;
                _fleet.Ring(_pulseCenter + Vector3.up * 0.28f, radius, 0.45f, Cyan, 64);
                _fleet.Ring(_pulseCenter + Vector3.up * 1.1f, radius, 0.08f, Light, 64);
            }

            for (int i = _bursts.Count - 1; i >= 0; i--) {
                var burst = _bursts[i];
                float t = (Time.time - burst.Time) / 0.54f;
                if (t >= 1.0f) {
                    _bursts.RemoveAt(i);
                    continue;
                }

                float radius = 1.0f - t;
                _fleet.Flare(burst.Center, 2.8f * radius, Amber);
                for (int j = 0; j < 14; j++) {
                    var offset = new Vector3(Mathf.Sin(j * 2.4f), j * 0.16f - 0.42f, Mathf.Cos(j * 2.4f));
                    var point = burst.Center + offset * (t * 2.7f) + Vector3.down * (t * t * 2.0f);
                    _fleet.Beam(point, point + offset * (radius * 0.63f), 0.035f * radius, j % 3 == 0 ? Steel : Amber);
                }
            }

            _fleet.Submit();
        }

        /// <summary>
        /// 入力と砲撃の演出を終え、決着した地点に光を残す
        /// </summary>
        /// <param name="won">防衛に成功したか</param>
        /// <param name="lostRelay">中継機を失ったか</param>
        /// <param name="progress">演出の進行率</param>
        public void DrawResult(bool won, bool lostRelay, float progress) {
            if (progress == 0.0f) {
                EndMusic(won);
                _weapon.gameObject.SetActive(false);
                _droneCount = 0;
                HideUnusedDrones();
                _bursts.Clear();
                _traceTime = 0.0f;
                _pulseTime = 0.0f;
                _reloadRatio = 0.0f;
                if (!won) {
                    Explode(lostRelay ? _relay + Vector3.up : _player + Vector3.up);
                }
            }

            if (lostRelay) {
                for (int i = 0; i < 24; i++) {
                    var direction = Quaternion.Euler(0.0f, i * 137.5f, 0.0f) * Vector3.forward;
                    var point = _relay + direction * (0.32f + i % 5 * 0.37f) + Vector3.up * 0.08f;
                    _fleet.Gem(point, Vector3.right * 0.24f, Vector3.up * (0.2f + i % 3 * 0.22f), direction * 0.44f, Steel);
                    _fleet.Flare(point + Vector3.up * (progress * (1 + i % 5)), 0.22f, Amber);
                }
            }

            Submit(false, Vector3.zero, false, 0.0f);
        }

        /// <summary>
        /// 最大同時表示数まで再利用する機体のうち、余った分を隠す
        /// </summary>
        private void HideUnusedDrones() {
            for (int i = _droneCount; i < _drones.Count; i++) {
                _drones[i].Root.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// 装填で左手が弾倉に移る間は右手の回転に銃身を合わせる
        /// </summary>
        /// <param name="direction">照準方向</param>
        private void DrawWeapon(Vector3 direction) {
            var grip = _grip != null ? _grip.position : _player + Vector3.up * 1.18f;
            var support = _support != null ? _support.position : grip + _forward * 0.34f;
            var axis = Vector3.Slerp((support - grip).normalized, direction, 0.62f);
            var rotation = Quaternion.LookRotation(axis);
            if (_reloadRatio > 0.0f && _grip != null) {
                float weight = Mathf.SmoothStep(0.0f, 1.0f, Mathf.Min(_reloadRatio, 1.0f - _reloadRatio) * 7.0f);
                rotation = Quaternion.Slerp(rotation, _grip.rotation * _gripOffset, weight);
            }

            _weapon.SetPositionAndRotation(grip + rotation * new Vector3(0.0f, 0.054f, 0.14f), rotation);
            _traceStart = _weapon.TransformPoint(0.0f, 0.02f, 0.51f);
        }

        /// <summary>
        /// 防衛対象のコアと光柱を描く
        /// </summary>
        private void DrawRelay() {
            var x = Quaternion.Euler(0.0f, Time.time * 70.0f, 0.0f) * Vector3.right;
            var z = Vector3.Cross(Vector3.up, x);
            _fleet.Gem(_relay + Vector3.up * 1.85f, x * 0.76f, Vector3.up * 1.45f, z * 0.76f, Cyan);
            _fleet.Ring(_relay + Vector3.up * 1.2f, 1.1f, 0.18f, Light, 12);
            _fleet.Ring(_relay + Vector3.up * 2.5f, 1.1f, 0.18f, Cyan, 12);
            _fleet.Beam(_relay, _relay + Vector3.up * 48.0f, 0.085f, Cyan);
        }
    }
}
