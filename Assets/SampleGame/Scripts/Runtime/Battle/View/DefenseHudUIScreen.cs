using System.Collections.Generic;
using GameFramework.UISystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SampleGame.Battle.View {
    /// <summary>
    /// 防衛戦の計器と作戦終了時の報告を表示する
    /// </summary>
    public sealed class DefenseHudUIScreen : UIScreen {
        private static readonly Color32 Amber = new(255, 189, 81, 255);
        private static readonly Color32 Red = new(255, 92, 81, 255);
        private static readonly Color32 Blue = new(99, 226, 245, 255);

        [SerializeField]
        private TMP_Text _rank;
        [SerializeField]
        private TMP_Text _wave;
        [SerializeField]
        private TMP_Text _remaining;
        [SerializeField]
        private TMP_Text _score;
        [SerializeField]
        private TMP_Text _countdown;
        [SerializeField]
        private TMP_Text _armor;
        [SerializeField]
        private TMP_Text _integrity;
        [SerializeField]
        private TMP_Text _weapon;
        [SerializeField]
        private TMP_Text _ammo;
        [SerializeField]
        private TMP_Text _capacity;
        [SerializeField]
        private TMP_Text _reload;
        [SerializeField]
        private TMP_Text _pulse;
        [SerializeField]
        private TMP_Text _resultHeader;
        [SerializeField]
        private TMP_Text _outcome;
        [SerializeField]
        private TMP_Text _resultStatus;
        [SerializeField]
        private TMP_Text _resultWave;
        [SerializeField]
        private TMP_Text _resultKills;
        [SerializeField]
        private TMP_Text _resultIntegrity;
        [SerializeField]
        private TMP_Text _finalScore;
        [SerializeField]
        private CanvasGroup _resultShade;
        [SerializeField]
        private CanvasGroup _titleGroup;
        [SerializeField]
        private CanvasGroup _scoreGroup;
        [SerializeField]
        private CanvasGroup _statsGroup;
        [SerializeField]
        private CanvasGroup _returnGroup;
        [SerializeField]
        private RectTransform _letterboxTop;
        [SerializeField]
        private RectTransform _letterboxBottom;
        [SerializeField]
        private RectTransform _scoreLine;
        [SerializeField]
        private Image _armorFill;
        [SerializeField]
        private Image _integrityFill;
        [SerializeField]
        private Image _ammoFill;
        [SerializeField]
        private Image _pulseFill;
        [SerializeField]
        private Image _bossFill;
        [SerializeField]
        private Image _contact;
        [SerializeField]
        private GameObject _instruments;
        [SerializeField]
        private GameObject _result;
        [SerializeField]
        private GameObject _warning;
        [SerializeField]
        private GameObject _hitMarker;
        [SerializeField]
        private GameObject _damage;
        [SerializeField]
        private RectTransform _radar;

        private readonly List<Image> _contacts = new();

        private int _previousArmor;
        private int _previousIntegrity;
        private int _previousScore;
        private bool _reloading;
        private float _scoreUntil;
        private float _loadedUntil;
        private float _hitUntil;
        private float _damageUntil;

        /// <summary>
        /// カメラ基準の水平距離をレーダーの範囲に収める
        /// </summary>
        /// <param name="index">表示順</param>
        /// <param name="offset">水平距離</param>
        /// <param name="type">表示種別</param>
        public void SetContact(int index, Vector2 offset, DefenseContact type) {
            while (index >= _contacts.Count) {
                var contact = Instantiate(_contact, _radar);
                contact.transform.SetAsFirstSibling();
                _contacts.Add(contact);
            }

            var marker = _contacts[index];
            marker.gameObject.SetActive(true);
            marker.rectTransform.anchoredPosition = Vector2.ClampMagnitude(offset / 36.0f, 1.0f) * (_radar.rect.width * 0.41f);
            marker.rectTransform.sizeDelta = Vector2.one * (type is DefenseContact.Relay or DefenseContact.Commander ? 13.0f : 8.0f);
            marker.color = type switch {
                DefenseContact.Relay => Blue,
                DefenseContact.Commander => Red,
                DefenseContact.Sniper => new Color32(225, 144, 255, 255),
                _ => Amber
            };
        }

        /// <summary>
        /// レーダーの余剰表示を消し、警報と照準を更新する
        /// </summary>
        /// <param name="count">表示件数</param>
        /// <param name="health">指揮機の耐久率</param>
        /// <param name="danger">予告範囲内か</param>
        /// <param name="hit">射撃が命中したか</param>
        public void ShowSituation(int count, float health, bool danger, bool hit) {
            for (int i = count; i < _contacts.Count; i++) {
                _contacts[i].gameObject.SetActive(false);
            }

            if (hit) {
                _hitUntil = Time.time + 0.14f;
            }

            _hitMarker.SetActive(Time.time < _hitUntil);
            _hitMarker.transform.localScale = Vector3.one * (1.0f + Mathf.Max(0.0f, _hitUntil - Time.time) * 3.0f);
            _warning.transform.localScale = Vector3.one * (1.0f + 0.035f * Mathf.Sin(Time.time * 12.0f));
            _warning.SetActive(danger);
            _bossFill.transform.parent.gameObject.SetActive(health > 0.0f);
            SetFill(_bossFill, health);
        }

        /// <summary>
        /// 次の増援と現在の戦果を表示する
        /// </summary>
        /// <param name="rank">難易度</param>
        /// <param name="wave">開始済みの波数</param>
        /// <param name="countdown">増援までの秒数</param>
        /// <param name="remaining">残り機数</param>
        /// <param name="kills">撃破数</param>
        /// <param name="score">戦果</param>
        public void ShowMission(string rank, int wave, float countdown, int remaining, int kills, int score) {
            _rank.text = rank;
            _wave.SetText("WAVE   {0:00} / 03", countdown > 0.0f ? wave + 1 : wave);
            _remaining.SetText("残敵   {0:00}    撃破   {1:00}", (float)remaining, kills);
            if (score > _previousScore) {
                _scoreUntil = Time.time + 0.25f;
            }

            _previousScore = score;
            float gain = Mathf.Clamp01((_scoreUntil - Time.time) * 4.0f);
            _score.rectTransform.localScale = Vector3.one * (1.0f + 0.13f * gain);
            _score.color = Color.Lerp(Color.white, Amber, gain);
            _score.SetText("{0:000000}  PT", score);
            _countdown.transform.parent.gameObject.SetActive(countdown > 0.0f);
            if (countdown > 0.0f) {
                _countdown.SetText("第 {0} 波 接近中     {1:1} s", wave + 1, countdown);
            }
        }

        /// <summary>
        /// 耐久値と被弾警告を更新する
        /// </summary>
        /// <param name="armor">装甲値</param>
        /// <param name="maximum">最大装甲値</param>
        /// <param name="integrity">中継機の耐久率</param>
        public void ShowHealth(int armor, int maximum, int integrity) {
            if (_previousArmor > armor || _previousIntegrity > integrity) {
                _damageUntil = Time.time + 0.32f;
            }

            _previousArmor = armor;
            _previousIntegrity = integrity;
            _damage.SetActive(_damageUntil > Time.time);
            float shock = Mathf.Clamp01((_damageUntil - Time.time) / 0.32f);
            _damage.transform.localScale = new Vector3(1.0f, 1.0f - 0.035f * shock, 1.0f);
            _armor.rectTransform.localScale = Vector3.one * (1.0f + 0.12f * shock);
            _armor.SetText("{0} / {1}", (float)armor, maximum);
            _integrity.SetText("{0} %", integrity);
            SetFill(_armorFill, (float)armor / maximum);
            SetFill(_integrityFill, integrity * 0.01f);
            _armorFill.color = armor <= maximum * 0.25f ? Red : Color.white;
            _integrityFill.color = integrity <= 25 ? Red : Blue;
        }

        /// <summary>
        /// 装填中は残弾ゲージを装填進捗に切り替える
        /// </summary>
        /// <param name="weapon">主武器名</param>
        /// <param name="ammo">残弾数</param>
        /// <param name="capacity">弾倉の容量</param>
        /// <param name="reload">装填の残り秒数</param>
        /// <param name="duration">装填時間</param>
        /// <param name="pulse">パルスの再使用までの秒数</param>
        public void ShowWeapon(string weapon, int ammo, int capacity, float reload, float duration, float pulse) {
            _weapon.text = weapon;
            _ammo.SetText("{0:00}", ammo);
            _capacity.SetText("/ {0:00}", capacity);
            if (reload > 0.0f) {
                _reload.SetText("装填中    {0:1} s", reload);
            }
            else {
                _reload.text = "リロード   R / X";
            }

            SetFill(_ammoFill, reload > 0.0f ? 1.0f - reload / duration : (float)ammo / capacity);
            _ammoFill.color = reload > 0.0f ? Amber : Color.white;
            if (_reloading && reload <= 0.0f) {
                _loadedUntil = Time.time + 0.32f;
            }

            _reloading = reload > 0.0f;
            float loaded = Mathf.Clamp01((_loadedUntil - Time.time) / 0.32f);
            _ammo.rectTransform.localScale = Vector3.one * (1.0f + loaded * 0.18f);
            _ammo.color = _reloading ? Amber : Color.Lerp(Color.white, Blue, loaded);
            SetFill(_pulseFill, 1.0f - pulse / 9.0f);
            if (pulse > 0.0f) {
                _pulse.SetText("再使用   {0:1} s", pulse);
            }
            else {
                _pulse.text = "パルス   右クリック / LT";
            }
        }

        /// <summary>
        /// 計器を閉じて戦闘結果を表示する
        /// </summary>
        /// <param name="won">防衛に成功したか</param>
        /// <param name="destroyed">プレイヤーの装甲が尽きたか</param>
        /// <param name="rank">難易度</param>
        /// <param name="weapon">使用武器</param>
        /// <param name="wave">到達した波数</param>
        /// <param name="kills">撃破数</param>
        /// <param name="integrity">中継機の耐久率</param>
        public void ShowResult(bool won, bool destroyed, string rank, string weapon, int wave, int kills, int integrity) {
            _instruments.SetActive(false);
            _result.SetActive(true);
            _resultHeader.text = $"SIGNAL BREAK     /     {rank}     /     {weapon}";
            _outcome.text = won ? "防衛成功" : "作戦失敗";
            _outcome.color = won ? Color.white : Red;
            _resultStatus.text = won ? "通信回線の復旧を確認" : destroyed ? "装甲損壊により作戦を中断" : "中継機の信号が消失";
            _resultWave.SetText("{0:00} / 03", wave);
            _resultKills.SetText("{0:00}", kills);
            _resultIntegrity.SetText("{0} %", integrity);
        }

        /// <summary>
        /// カメラが被写体を捉えてから戦果を順に表示する
        /// </summary>
        /// <param name="progress">決着演出の進行率</param>
        /// <param name="score">最終得点</param>
        public void SetResultProgress(float progress, int score) {
            float bars = Mathf.SmoothStep(0.0f, 1.0f, progress / 0.09f);
            _letterboxTop.localScale = _letterboxBottom.localScale = new Vector3(1.0f, bars, 1.0f);
            _resultShade.alpha = Mathf.SmoothStep(0.0f, 1.0f, Mathf.InverseLerp(0.26f, 0.56f, progress));
            Reveal(_titleGroup, progress, 0.34f);
            Reveal(_scoreGroup, progress, 0.47f);
            Reveal(_statsGroup, progress, 0.64f);
            Reveal(_returnGroup, progress, 0.86f);
            float count = Mathf.InverseLerp(0.5f, 0.89f, progress);
            float amount = 1.0f - (1.0f - count) * (1.0f - count);
            _finalScore.SetText("{0:000000}", Mathf.RoundToInt(score * amount));
            _scoreLine.localScale = new Vector3(amount, 1.0f, 1.0f);
            float pop = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(0.89f, 0.98f, progress));
            _finalScore.rectTransform.localScale = Vector3.one * (1.0f + pop * 0.055f);
        }

        /// <summary>
        /// 戦果の各段を左からフェードインする
        /// </summary>
        /// <param name="group">表示する段</param>
        /// <param name="progress">演出の進行率</param>
        /// <param name="start">表示を開始する進行率</param>
        private static void Reveal(CanvasGroup group, float progress, float start) {
            float t = Mathf.SmoothStep(0.0f, 1.0f, (progress - start) / 0.13f);
            group.alpha = t;
            ((RectTransform)group.transform).anchoredPosition = Vector2.left * (48.0f * (1.0f - t));
        }

        /// <summary>
        /// 左端を基準にゲージの表示幅を変える
        /// </summary>
        /// <param name="fill">左端にピボットを置いたゲージ</param>
        /// <param name="ratio">表示割合</param>
        private static void SetFill(Image fill, float ratio) {
            fill.rectTransform.localScale = new Vector3(Mathf.Clamp01(ratio), 1.0f, 1.0f);
        }
    }
}
