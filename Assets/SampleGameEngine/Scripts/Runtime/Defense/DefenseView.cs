using System.Collections.Generic;
using UnityEngine;

namespace SampleGameEngine {
    /// <summary>
    /// 中継機と群れを描画し、戦闘中の一時的な演出を管理する
    /// </summary>
    public sealed partial class DefenseView : MonoBehaviour {
        /// <summary>
        /// レーダーに描く一機分の情報
        /// </summary>
        private struct Blip {
            public Vector3 Position;
            public Color32 Color;
        }

        private static readonly Color32 Steel = new(32, 47, 72, 255);
        private static readonly Color32 Shell = new(104, 129, 163, 255);
        private static readonly Color32 Amber = new(255, 84, 4, 0);
        private static readonly Color32 Violet = new(169, 28, 255, 0);
        private static readonly Color32 Red = new(252, 12, 24, 0);
        private static readonly Color32 Cyan = new(8, 210, 245, 0);
        private static readonly Color32 Light = new(239, 249, 255, 0);

        [SerializeField, Tooltip("群れと基地の描画シェーダー")]
        private Shader _shader;

        private readonly List<Blip> _blips = new();
        private readonly List<(Vector3 Center, float Time)> _bursts = new();

        private Material _material;
        private DefenseMesh _city;
        private DefenseMesh _fleet;
        private Transform _grip;
        private Transform _support;
        private Vector3 _relay;
        private Vector3 _player;
        private Vector3 _forward;
        private Vector3 _traceStart;
        private Vector3 _traceEnd;
        private Vector3 _pulseCenter;
        private float _traceTime;
        private float _pulseTime;
        private float _hitTime;
        private float _damageTime;
        private float _bossHealth;
        private float _danger;
        private bool _visible;

        /// <summary>
        /// 表示用リソースを解放する
        /// </summary>
        private void OnDestroy() {
            _fleet?.Dispose();
            _city?.Dispose();
            Destroy(_material);
            ReleaseSound();
        }

        /// <summary>
        /// 戦場を初期化して一回分の描画を開始する
        /// </summary>
        /// <param name="relay">中継機の位置</param>
        /// <param name="player">プレイヤーの位置</param>
        /// <param name="aim">画面中央のレイ</param>
        /// <param name="hasDeck">基地の床を描画するか</param>
        public void Begin(Vector3 relay, Transform player, Ray aim, bool hasDeck) {
            if (_material == null) {
                _material = new Material(_shader);
                _city = new DefenseMesh(transform, _material, "Relay district");
                _fleet = new DefenseMesh(transform, _material, "Drone swarm");
                var animator = player.GetComponentInChildren<Animator>();
                if (animator != null && animator.isHuman) {
                    _grip = animator.GetBoneTransform(HumanBodyBones.RightHand);
                    _support = animator.GetBoneTransform(HumanBodyBones.LeftHand);
                }

                _relay = relay;
                BuildDistrict(hasDeck);
                InitializeSound();
            }

            _visible = true;
            _player = player.position;
            _forward = Vector3.ProjectOnPlane(aim.direction, Vector3.up).normalized;
            _blips.Clear();
            _bossHealth = 0.0f;
            _danger = 0.0f;
            DrawRelay();
            DrawWeapon(aim.direction);
        }

        /// <summary>
        /// 表示を終了する
        /// </summary>
        public void Hide() {
            _visible = false;
            _bursts.Clear();
            _blips.Clear();
            _fleet?.Submit();
        }

        /// <summary>
        /// 飛行機械を描き、予告円とレーダー情報を更新する
        /// </summary>
        /// <param name="id">機体番号</param>
        /// <param name="position">機体中心</param>
        /// <param name="sniper">狙撃機か</param>
        /// <param name="boss">指揮機か</param>
        /// <param name="health">残り耐久の割合</param>
        /// <param name="flash">被弾直後か</param>
        /// <param name="target">爆撃位置</param>
        /// <param name="warning">予告中の残り秒数</param>
        public void DrawDrone(int id, Vector3 position, bool sniper, bool boss, float health, bool flash, Vector3 target, float warning) {
            var color = boss ? Red : sniper ? Violet : Amber;
            _blips.Add(new Blip { Position = position, Color = color });
            if (boss) {
                _bossHealth = health;
            }

            var forward = Vector3.ProjectOnPlane((sniper || boss ? _player : _relay) - position, Vector3.up).normalized;
            var right = Vector3.Cross(Vector3.up, forward);
            float size = boss ? 2.35f : sniper ? 1.0f : 0.76f;
            float flap = Mathf.Sin(Time.time * 14.0f + id) * 0.15f;
            var z = forward * size;
            var x = right * size;
            var y = Vector3.up * size;
            var hull = flash ? Light : Steel;
            _fleet.Gem(position, x * 0.94f, y * 0.68f, z * 1.18f, hull);
            _fleet.Gem(position + y * 0.29f, x * 0.87f, y * 0.52f, z, flash ? Light : Shell);
            _fleet.Gem(position + z * 0.72f, x * 0.68f, y * 0.36f, z * 0.65f, color);
            _fleet.Gem(position + z * 1.22f, x * 0.28f, y * 0.17f, z * 0.22f, Light);
            for (int sign = -1; sign <= 1; sign += 2) {
                var side = x * sign;
                var joint = position + side * 0.8f;
                var tip = joint + side * 0.96f + y * (flap + (sniper ? 0.96f : 0.19f)) - z * 0.48f;
                _fleet.Gem(joint, tip - joint, y * 0.33f, z * 0.64f, hull);
                _fleet.Beam(joint + z * 0.54f, tip, 0.055f * size, color);
                _fleet.Gem(joint - y * 0.33f, side * 0.2f, y * 0.19f, z * 0.95f - y * 0.31f, hull);
                _fleet.Gem(joint - y * 0.5f + z * 0.65f, side * 0.11f, y * 0.12f, z * 0.25f, color);
                if (boss) {
                    _fleet.Gem(joint + y * 0.68f, side * 0.22f, y + side * 0.46f, z * 0.68f, Red);
                    _fleet.Gem(joint - y * 0.72f, side * 0.32f, y - side * 0.66f, z * 0.62f, Steel);
                }
            }

            var shadow = new Vector3(position.x, _relay.y + 0.035f, position.z);
            _fleet.Ring(shadow, 0.01f, size * 0.59f, Steel, 10);
            if (warning > 0.0f) {
                float radius = boss ? 4.0f : 2.6f;
                var point = target + Vector3.up * 0.15f;
                _fleet.Ring(point, radius, 0.14f, Red);
                _fleet.Ring(point, radius * warning / 1.6f, 0.06f, Amber);
                _fleet.Beam(position, point, 0.022f, Red);
                if (Vector3.Distance(point, _player) < radius) {
                    _danger = Mathf.Max(_danger, 1.61f - warning);
                }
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
        /// <param name="hit">命中したか</param>
        /// <param name="impact">弾道の終点</param>
        /// <param name="pulse">パルスを発動したか</param>
        public void Submit(bool fired, bool hit, Vector3 impact, bool pulse) {
            if (fired) {
                _traceEnd = impact;
                _traceTime = Time.time + 0.072f;
                PlayShot();
            }

            if (hit) {
                _hitTime = Time.time + 0.145f;
            }

            if (pulse) {
                _pulseTime = Time.time + 0.55f;
                _pulseCenter = _player;
                PlayPulse();
            }

            if (_traceTime > Time.time) {
                _fleet.Beam(_traceStart, _traceEnd, 0.026f, Cyan);
                _fleet.Gem(_traceStart, Vector3.right * 0.21f, Vector3.up * 0.24f, _forward * 0.4f, Light);
                _fleet.Gem(_traceEnd, Vector3.right * 0.28f, Vector3.up * 0.28f, Vector3.forward * 0.28f, Light);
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
                _fleet.Gem(burst.Center, Vector3.right * radius, Vector3.up * radius, Vector3.forward * radius, t < 0.22f ? Light : Amber);
                for (int j = 0; j < 14; j++) {
                    var offset = new Vector3(Mathf.Sin(j * 2.4f), j * 0.16f - 0.42f, Mathf.Cos(j * 2.4f));
                    var point = burst.Center + offset * (t * 2.7f) + Vector3.down * (t * t * 2.0f);
                    _fleet.Beam(point, point + offset * (radius * 0.63f), 0.11f * radius, j % 3 == 0 ? Steel : Amber);
                }
            }

            _fleet.Submit();
        }

        /// <summary>
        /// 両手の位置から銃身と照準器を描き、弾道の起点を更新する
        /// </summary>
        /// <param name="direction">照準方向</param>
        private void DrawWeapon(Vector3 direction) {
            var grip = _grip != null ? _grip.position : _player + Vector3.up * 1.18f;
            var support = _support != null ? _support.position : grip + _forward * 0.34f;
            var axis = Vector3.Slerp((support - grip).normalized, direction, 0.62f);
            var right = Vector3.Cross(Vector3.up, axis).normalized;
            var up = Vector3.Cross(axis, right);
            var center = (grip + support) * 0.5f + up * 0.085f;
            _traceStart = center + axis * 0.78f;
            _fleet.Beam(grip, center, 0.085f, Steel);
            _fleet.Gem(center, right * 0.14f, up * 0.17f, axis * 0.61f, Steel);
            _fleet.Gem(center + up * 0.09f, right * 0.115f, up * 0.11f, axis * 0.43f, Shell);
            _fleet.Beam(center, _traceStart, 0.058f, Steel);
            _fleet.Beam(center + up * 0.17f - axis * 0.14f, center + up * 0.17f + axis * 0.08f, 0.062f, Steel);
            _fleet.Beam(center - right * 0.1f, center + axis * 0.42f - right * 0.07f, 0.018f, Cyan);
            _fleet.Beam(_traceStart - axis * 0.08f, _traceStart, 0.069f, Cyan);
        }

        /// <summary>
        /// 中継機と防衛区域外周の建造物を組み立てる
        /// </summary>
        /// <param name="hasDeck">基地の床を描画するか</param>
        private void BuildDistrict(bool hasDeck) {
            if (hasDeck) {
                _city.Box(Vector3.down * 0.018f, new Vector3(99.0f, 0.055f, 99.0f), new Color32(84, 104, 121, 128));
            }

            var random = new System.Random(7541);
            for (int i = 0; i < (hasDeck ? 74 : 16); i++) {
                float angle = i * 2.4f; // 同じ方角に建物が重ならないようにずらす
                var direction = new Vector3(Mathf.Cos(angle), 0.0f, Mathf.Sin(angle));
                var origin = direction * random.Next(49, 84);
                float height = random.Next(7, 30);
                float width = random.Next(4, 10);
                _city.Box(origin + Vector3.up * (height * 0.5f - 1.0f), new Vector3(width, height + 2.0f, width), i % 3 == 0 ? Shell : Steel);
                _city.Box(origin + Vector3.up * height, new Vector3(width * 0.7f, 2.4f, width * 0.7f), Steel);
                for (int j = 1; j < height; j += 4) {
                    _city.Box(origin + Vector3.up * j, new Vector3(width + 0.1f, 0.16f, width + 0.1f), i % 6 == 0 ? Amber : Shell);
                }

                if (i % 3 == 0) {
                    _city.Box(origin + Vector3.up * height, new Vector3(0.16f, 9.0f, 0.16f), Steel);
                    _city.Box(origin + Vector3.up * (height + 4.5f), Vector3.one * 0.32f, Red);
                }
            }

            for (int i = 0; i < 12; i++) {
                var forward = Quaternion.Euler(0.0f, 30.0f * i, 0.0f) * Vector3.forward;
                _city.Beam(_relay + forward * 2.2f, _relay + forward * 3.3f, 0.07f, Cyan);
                for (int j = 0; j < 4; j++) {
                    var point = forward * (35.0f + 1.25f * j);
                    _city.Box(point + Vector3.up * 2.2f, new Vector3(1.0f, 4.4f, 1.0f), Steel);
                    _city.Box(point + Vector3.up * 4.2f, new Vector3(1.1f, 0.25f, 1.1f), Cyan);
                }
            }

            _city.Ring(_relay + Vector3.up * 0.04f, 2.0f, 0.15f, Cyan, 12);
            _city.Ring(_relay + Vector3.up * 0.04f, 16.0f, 0.06f, Shell, 72);
            _city.Box(_relay, new Vector3(2.4f, 0.56f, 2.4f), Steel);
            _city.Submit();
        }

        /// <summary>
        /// 回転する信号コアを描く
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
