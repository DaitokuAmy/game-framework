using UnityEngine;

namespace SampleGameEngine {
    public sealed partial class DefenseView {
        private static readonly Color Panel = new(0.015f, 0.055f, 0.10f, 0.92f);
        private static readonly Color Aqua = new(0.19f, 0.95f, 1.0f);
        private static readonly Color Gold = new(1.0f, 0.72f, 0.25f);
        private static readonly Color Danger = new(1.0f, 0.27f, 0.23f);

        private GUIStyle _style;
        private string _weapon;
        private string _rank;
        private int _armor;
        private int _maxArmor;
        private int _integrity;
        private int _ammo;
        private int _magazine;
        private int _kills;
        private int _score;
        private int _wave;
        private int _remaining;
        private float _countdown;
        private float _cooldown;
        private float _reload;
        private bool _finished;
        private bool _won;

        /// <summary>
        /// 戦闘中の武器と残量を反映する
        /// </summary>
        /// <param name="weapon">武器名</param>
        /// <param name="ammo">残弾数</param>
        /// <param name="magazine">装弾数</param>
        /// <param name="reload">装填待ち時間</param>
        /// <param name="cooldown">パルス再使用待ち時間</param>
        public void ShowWeapon(string weapon, int ammo, int magazine, float reload, float cooldown) {
            _weapon = weapon;
            _ammo = ammo;
            _magazine = magazine;
            _reload = reload;
            _cooldown = cooldown;
        }

        /// <summary>
        /// 中継機耐久と装甲を反映する
        /// </summary>
        /// <param name="armor">残り装甲</param>
        /// <param name="maxArmor">最大装甲</param>
        /// <param name="integrity">中継機の残り耐久率</param>
        public void ShowHealth(int armor, int maxArmor, int integrity) {
            if (_armor > armor || _integrity > integrity) {
                _damageTime = Time.time + 0.35f;
            }

            _armor = armor;
            _maxArmor = maxArmor;
            _integrity = integrity;
        }

        /// <summary>
        /// 進行状況または結果を表示する
        /// </summary>
        /// <param name="rank">難易度</param>
        /// <param name="wave">進行中の波</param>
        /// <param name="remaining">残機数</param>
        /// <param name="countdown">次の波までの秒数</param>
        /// <param name="kills">撃破数</param>
        /// <param name="score">得点</param>
        /// <param name="finished">決着したか</param>
        /// <param name="won">防衛成功か</param>
        public void ShowProgress(string rank, int wave, int remaining, float countdown, int kills, int score, bool finished, bool won) {
            _rank = rank;
            _wave = wave;
            _remaining = remaining;
            _countdown = countdown;
            _kills = kills;
            _score = score;
            _finished = finished;
            _won = won;
        }

        /// <summary>
        /// アスペクト比に合わせて画面の四隅に情報を配置する
        /// </summary>
        private void OnGUI() {
            if (!_visible || Event.current.type != EventType.Repaint) {
                return;
            }

            _style ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, wordWrap = false, padding = new RectOffset(), clipping = TextClipping.Clip };
            var matrix = GUI.matrix;
            var color = GUI.color;
            float scale = Mathf.Min(Screen.width / 1280.0f, Screen.height / 720.0f);
            float width = Screen.width / scale;
            float height = Screen.height / scale;
            float x = width * 0.5f;
            float y = height * 0.5f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1.0f));
            if (_finished) {
                DrawResult(x, y, width, height);
            }
            else {
                DrawStatus(width, height);
                DrawRadar(width - 111.0f, 112.0f);
                DrawReticle(x, y);
            }

            GUI.matrix = matrix;
            GUI.color = color;
        }

        /// <summary>
        /// 装甲、弾薬とミッション進行を表示する
        /// </summary>
        /// <param name="w">画面幅</param>
        /// <param name="h">画面高さ</param>
        private void DrawStatus(float w, float h) {
            if (_damageTime > Time.time) {
                Fill(0, 0, w, 10, Danger);
                Fill(0, h - 10, w, 10, Danger);
                Fill(0, 0, 10, h, Danger);
                Fill(w - 10, 0, 10, h, Danger);
            }

            Fill(26, 26, 269, 110, Panel);
            Fill(26, 26, 4, 110, Aqua);
            Label(43, 36, 240, 16, "DEFEND THE RELAY", Aqua);
            Label(43, 62, 240, 23, $"WAVE   {Mathf.Max(1, _wave):00} / 03", Color.white);
            Label(43, 100, 240, 15, $"{_rank}      {_remaining:00} HOSTILES", Gold);
            Label(28, 141, 330, 18, $"{_score:000000}   /   {_kills:00} KILLS", Color.white);
            Fill(26, h - 138, 269, 105, Panel);
            Label(42, h - 130, 248, 16, $"RELAY      {_integrity} %", Color.white);
            Gauge(42, h - 103, 235, _integrity * 0.01f, Aqua);
            Label(42, h - 90, 248, 16, $"ARMOR     {_armor} / {_maxArmor}", Color.white);
            Gauge(42, h - 62, 235, (float)_armor / _maxArmor, Gold);
            Fill(w - 295, h - 138, 269, 105, Panel);
            Label(w - 277, h - 130, 224, 16, _weapon, Aqua);
            Label(w - 277, h - 108, 230, 26, _reload > 0.0f ? $"RELOAD  {_reload:0.0}" : $"{_ammo:00} / {_magazine:00}", Color.white);
            Label(w - 277, h - 68, 230, 16, _cooldown > 0.0f ? $"PULSE   {_cooldown:0.0} s" : "PULSE    RMB / LT", _cooldown > 0.0f ? Gold : Aqua);
            Label(w * 0.5f - 340, h - 56, 680, 14, "LMB / RT   FIRE       SPACE / A   JUMP       ESC / B   WITHDRAW", Color.white, true);
            if (_bossHealth > 0.0f) {
                Fill(w * 0.5f - 180, 28, 360, 47, Panel);
                Label(w * 0.5f - 170, 31, 340, 16, "COMMAND SHIP", Color.white, true);
                Gauge(w * 0.5f - 165, 59, 330, _bossHealth, Danger);
            }

            if (_countdown > 0.0f) {
                Fill(w * 0.5f - 185, 126, 370, 53, Panel);
                Label(w * 0.5f - 185, 136, 370, 23, $"WAVE  {_wave + 1:00}   IN   {_countdown:0.0}", Aqua, true);
            }

            if (_danger > 0.0f) {
                Fill(w * 0.5f - 134, h * 0.68f, 268, 43, Panel);
                Label(w * 0.5f - 134, h * 0.68f + 4, 268, 22, "MOVE   /   INCOMING", Danger, true);
            }
        }

        /// <summary>
        /// カメラの前を上に固定したレーダーを表示する
        /// </summary>
        /// <param name="x">中心 X</param>
        /// <param name="y">中心 Y</param>
        private void DrawRadar(float x, float y) {
            Fill(x - 86, y - 86, 172, 172, Panel);
            Fill(x - 86, y - 86, 172, 2, Aqua);
            Fill(x - 77, y, 154, 1, Color.gray);
            Fill(x, y - 77, 1, 154, Color.gray);
            for (int i = 0; i < 48; i++) {
                float a = i * Mathf.PI / 24.0f;
                Fill(x + Mathf.Cos(a) * 74, y + Mathf.Sin(a) * 74, 2, 2, Aqua);
            }

            var right = Vector3.Cross(Vector3.up, _forward);
            for (int i = -1; i < _blips.Count; i++) {
                var delta = (i < 0 ? _relay : _blips[i].Position) - _player;
                var offset = Vector2.ClampMagnitude(new Vector2(Vector3.Dot(delta, right), -Vector3.Dot(delta, _forward)) * 2.1f, 74);
                Color c = i < 0 ? Aqua : _blips[i].Color;
                c.a = 1.0f;
                float size = i < 0 ? 10.0f : 6.0f;
                Fill(x + offset.x - size * 0.5f, y + offset.y - size * 0.5f, size, size, c);
            }

            Fill(x - 2, y - 6, 4, 9, Color.white);
            Fill(x - 5, y, 10, 4, Color.white);
        }

        /// <summary>
        /// 照準に命中を反映する
        /// </summary>
        /// <param name="x">照準 X</param>
        /// <param name="y">照準 Y</param>
        private void DrawReticle(float x, float y) {
            bool hit = _hitTime > Time.time;
            var c = hit ? Gold : Color.white;
            Fill(x - 2, y - 2, 4, 4, c);
            for (int i = -1; i <= 1; i += 2) {
                Fill(x + i * 16 - 6, y - 1, 12, 2, c);
                Fill(x - 1, y + i * 16 - 6, 2, 12, c);
                if (hit) {
                    for (int j = 8; j < 17; j++) {
                        Fill(x + i * j, y + j, 3, 3, Gold);
                        Fill(x + i * j, y - j, 3, 3, Gold);
                    }
                }
            }
        }

        /// <summary>
        /// 決着後の戦果を表示する
        /// </summary>
        /// <param name="x">画面中央 X</param>
        /// <param name="y">画面中央 Y</param>
        /// <param name="width">画面幅</param>
        /// <param name="height">画面高さ</param>
        private void DrawResult(float x, float y, float width, float height) {
            var accent = _won ? Aqua : Danger;
            Fill(0, 0, width, height, new Color(0.01f, 0.03f, 0.08f, 0.64f));
            Fill(x - 325, y - 156, 650, 312, Panel);
            Fill(x - 325, y - 156, 650, 4, accent);
            Label(x - 300, y - 125, 600, 16, $"SIGNAL BREAK   /   {_rank}   /   {_weapon}", accent, true);
            Label(x - 300, y - 94, 600, 45, _won ? "SIGNAL RESTORED" : _armor <= 0 ? "ARMOR DOWN" : "RELAY LOST", Color.white, true);
            Label(x - 300, y - 20, 600, 22, $"WAVE   {_wave}/3       KILLS   {_kills}       RELAY   {_integrity}%", Color.white, true);
            Label(x - 300, y + 23, 600, 30, $"SCORE    {_score:000000}", Gold, true);
            Label(x - 300, y + 102, 600, 17, "ESC / B     RETURN TO COMMAND", accent, true);
        }

        /// <summary>
        /// 残量のゲージを描画する
        /// </summary>
        /// <param name="x">左端</param>
        /// <param name="y">上端</param>
        /// <param name="width">幅</param>
        /// <param name="ratio">残量の割合</param>
        /// <param name="color">通常色</param>
        private static void Gauge(float x, float y, float width, float ratio, Color color) {
            Fill(x, y, width, 8, Color.gray);
            Fill(x, y, width * ratio, 8, ratio <= 0.25f ? Danger : color);
        }

        /// <summary>
        /// 表示領域を塗りつぶす
        /// </summary>
        /// <param name="x">左端</param>
        /// <param name="y">上端</param>
        /// <param name="w">幅</param>
        /// <param name="h">高さ</param>
        /// <param name="color">塗り色</param>
        private static void Fill(float x, float y, float w, float h, Color color) {
            GUI.color = color;
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
        }

        /// <summary>
        /// 背景に応じて影を落とした文字を表示する
        /// </summary>
        /// <param name="x">左端</param>
        /// <param name="y">上端</param>
        /// <param name="w">幅</param>
        /// <param name="size">文字サイズ</param>
        /// <param name="text">表示内容</param>
        /// <param name="color">文字色</param>
        /// <param name="center">中央に配置するか</param>
        private void Label(float x, float y, float w, int size, string text, Color color, bool center = false) {
            _style.fontSize = size;
            _style.alignment = center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            GUI.color = Color.white;
            _style.normal.textColor = Color.black;
            GUI.Label(new Rect(x + 1, y + 1, w, size + 12), text, _style);
            _style.normal.textColor = color;
            GUI.Label(new Rect(x, y, w, size + 12), text, _style);
        }
    }
}
