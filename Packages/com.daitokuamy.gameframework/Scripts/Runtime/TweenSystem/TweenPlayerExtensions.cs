using System;
using UnityEngine;
using UnityEngine.UI;

namespace GameFramework.TweenSystem {
    /// <summary>
    /// TweenPlayerのTweener生成ヘルパー
    /// </summary>
    public static class TweenPlayerExtensions {
        /// <summary>
        /// DelayTweenerを生成して初期化
        /// </summary>
        /// <param name="source">Tweener を生成するプレイヤー</param>
        /// <param name="seconds">待機時間（秒）</param>
        public static Tweener Delay(this TweenPlayer source, float seconds) {
            return source.CreateTweener<DelayTweener>().Setup(seconds);
        }

        /// <summary>
        /// 指定した開始値から終了値まで補間し、補間値をコールバックに渡すTweenerを生成
        /// </summary>
        /// <param name="source">Tweener を生成するプレイヤー</param>
        /// <param name="from">補間の開始値</param>
        /// <param name="to">補間の終了値</param>
        /// <param name="duration">1 サイクルの補間時間（秒）</param>
        /// <param name="onUpdate">補間値を受け取るコールバック</param>
        public static Tweener ValueTo(this TweenPlayer source, float from, float to, float duration, Action<float> onUpdate) {
            if (onUpdate == null) {
                throw new ArgumentNullException(nameof(onUpdate));
            }

            return source.CreateTweener<ValueTweener>().Setup(from, to, duration, onUpdate);
        }

        /// <summary>
        /// 再生開始時に取得した値から終了値まで補間し、補間値をコールバックに渡すTweenerを生成
        /// </summary>
        /// <param name="source">Tweener を生成するプレイヤー</param>
        /// <param name="from">再生開始時に開始値を取得する関数</param>
        /// <param name="to">補間の終了値</param>
        /// <param name="duration">1 サイクルの補間時間（秒）</param>
        /// <param name="onUpdate">補間値を受け取るコールバック</param>
        public static Tweener ValueTo(this TweenPlayer source, Func<float> from, float to, float duration, Action<float> onUpdate) {
            if (from == null) {
                throw new ArgumentNullException(nameof(from));
            }

            if (onUpdate == null) {
                throw new ArgumentNullException(nameof(onUpdate));
            }

            return source.CreateTweener<ValueTweener>().Setup(0.0f, to, duration, onUpdate, from);
        }

        /// <summary>
        /// MoveToTweenerを生成して初期化
        /// </summary>
        /// <param name="source">Tweener を生成するプレイヤー</param>
        /// <param name="target">補間対象のコンポーネント</param>
        /// <param name="to">終了位置</param>
        /// <param name="duration">1 サイクルの補間時間（秒）</param>
        /// <param name="space">補間に使う座標空間</param>
        public static MoveToTweener MoveTo(this TweenPlayer source, Transform target, Vector3 to, float duration, Space space = Space.World) {
            return source.CreateTweener<MoveToTweener>().Setup(target, to, duration, space);
        }

        /// <summary>
        /// ScaleToTweenerを生成して初期化
        /// </summary>
        /// <param name="source">Tweener を生成するプレイヤー</param>
        /// <param name="target">補間対象のコンポーネント</param>
        /// <param name="to">終了時のローカルスケール</param>
        /// <param name="duration">1 サイクルの補間時間（秒）</param>
        public static ScaleToTweener ScaleTo(this TweenPlayer source, Transform target, Vector3 to, float duration) {
            return source.CreateTweener<ScaleToTweener>().Setup(target, to, duration);
        }

        /// <summary>
        /// RotateToTweenerを生成して初期化
        /// </summary>
        /// <param name="source">Tweener を生成するプレイヤー</param>
        /// <param name="target">補間対象のコンポーネント</param>
        /// <param name="toEuler">終了時のオイラー角（度）</param>
        /// <param name="duration">1 サイクルの補間時間（秒）</param>
        /// <param name="space">補間に使う座標空間</param>
        public static RotateToTweener RotateTo(this TweenPlayer source, Transform target, Vector3 toEuler, float duration, Space space = Space.World) {
            return source.CreateTweener<RotateToTweener>().Setup(target, toEuler, duration, space);
        }

        /// <summary>
        /// 指定軸まわりの相対回転を生成
        /// </summary>
        /// <param name="source">Tweener を生成するプレイヤー</param>
        /// <param name="target">補間対象のコンポーネント</param>
        /// <param name="axis">回転軸</param>
        /// <param name="angle">回転量（度）</param>
        /// <param name="duration">1 サイクルの補間時間（秒）</param>
        /// <param name="space">補間に使う座標空間</param>
        public static RotateByTweener RotateBy(this TweenPlayer source, Transform target, Vector3 axis, float angle, float duration, Space space = Space.Self) {
            return source.CreateTweener<RotateByTweener>().Setup(target, axis, angle, duration, space);
        }

        /// <summary>
        /// RectTransformAnchoredPositionTweenerを生成して初期化
        /// </summary>
        /// <param name="source">Tweener を生成するプレイヤー</param>
        /// <param name="target">補間対象のコンポーネント</param>
        /// <param name="to">終了時のアンカー基準位置</param>
        /// <param name="duration">1 サイクルの補間時間（秒）</param>
        public static RectTransformAnchoredPositionTweener AnchoredPositionTo(this TweenPlayer source, RectTransform target, Vector2 to, float duration) {
            return source.CreateTweener<RectTransformAnchoredPositionTweener>().Setup(target, to, duration);
        }

        /// <summary>
        /// RectTransformSizeDeltaTweenerを生成して初期化
        /// </summary>
        /// <param name="source">Tweener を生成するプレイヤー</param>
        /// <param name="target">補間対象のコンポーネント</param>
        /// <param name="to">終了時の sizeDelta</param>
        /// <param name="duration">1 サイクルの補間時間（秒）</param>
        public static RectTransformSizeDeltaTweener SizeDeltaTo(this TweenPlayer source, RectTransform target, Vector2 to, float duration) {
            return source.CreateTweener<RectTransformSizeDeltaTweener>().Setup(target, to, duration);
        }

        /// <summary>
        /// GraphicColorTweenerを生成して初期化
        /// </summary>
        /// <param name="source">Tweener を生成するプレイヤー</param>
        /// <param name="target">補間対象のコンポーネント</param>
        /// <param name="to">終了色</param>
        /// <param name="duration">1 サイクルの補間時間（秒）</param>
        public static GraphicColorTweener GraphicColorTo(this TweenPlayer source, Graphic target, Color to, float duration) {
            return source.CreateTweener<GraphicColorTweener>().Setup(target, to, duration);
        }

        /// <summary>
        /// GraphicAlphaTweenerを生成して初期化
        /// </summary>
        /// <param name="source">Tweener を生成するプレイヤー</param>
        /// <param name="target">補間対象のコンポーネント</param>
        /// <param name="to">終了時のアルファ値</param>
        /// <param name="duration">1 サイクルの補間時間（秒）</param>
        public static GraphicAlphaTweener GraphicAlphaTo(this TweenPlayer source, Graphic target, float to, float duration) {
            return source.CreateTweener<GraphicAlphaTweener>().Setup(target, to, duration);
        }

        /// <summary>
        /// CanvasGroupAlphaTweenerを生成して初期化
        /// </summary>
        /// <param name="source">Tweener を生成するプレイヤー</param>
        /// <param name="target">補間対象のコンポーネント</param>
        /// <param name="to">終了時のアルファ値</param>
        /// <param name="duration">1 サイクルの補間時間（秒）</param>
        public static CanvasGroupAlphaTweener CanvasGroupAlphaTo(this TweenPlayer source, CanvasGroup target, float to, float duration) {
            return source.CreateTweener<CanvasGroupAlphaTweener>().Setup(target, to, duration);
        }

        /// <summary>
        /// ImageFillAmountTweenerを生成して初期化
        /// </summary>
        /// <param name="source">Tweener を生成するプレイヤー</param>
        /// <param name="target">補間対象のコンポーネント</param>
        /// <param name="to">終了時の表示量</param>
        /// <param name="duration">1 サイクルの補間時間（秒）</param>
        public static ImageFillAmountTweener ImageFillAmountTo(this TweenPlayer source, Image target, float to, float duration) {
            return source.CreateTweener<ImageFillAmountTweener>().Setup(target, to, duration);
        }

        /// <summary>
        /// SliderValueTweenerを生成して初期化
        /// </summary>
        /// <param name="source">Tweener を生成するプレイヤー</param>
        /// <param name="target">補間対象のコンポーネント</param>
        /// <param name="to">終了時のスライダー値</param>
        /// <param name="duration">1 サイクルの補間時間（秒）</param>
        public static SliderValueTweener SliderValueTo(this TweenPlayer source, Slider target, float to, float duration) {
            return source.CreateTweener<SliderValueTweener>().Setup(target, to, duration);
        }

        /// <summary>
        /// ScrollRectNormalizedPositionTweenerを生成して初期化
        /// </summary>
        /// <param name="source">Tweener を生成するプレイヤー</param>
        /// <param name="target">補間対象のコンポーネント</param>
        /// <param name="to">終了時の正規化スクロール位置</param>
        /// <param name="duration">1 サイクルの補間時間（秒）</param>
        public static ScrollRectNormalizedPositionTweener ScrollNormalizedPositionTo(this TweenPlayer source, ScrollRect target, Vector2 to, float duration) {
            return source.CreateTweener<ScrollRectNormalizedPositionTweener>().Setup(target, to, duration);
        }
    }
}
