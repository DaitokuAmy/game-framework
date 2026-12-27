using GameFramework;

namespace SampleGameEngine {
    /// <summary>
    /// 注入先を持たない View から登録済みの効果音を再生
    /// </summary>
    public static class Sound {
        private static ISoundPlayback s_soundPlayback;
        private static object s_binding;

        /// <summary>
        /// 指定スコープの間だけ効果音の再生先を接続する
        /// </summary>
        /// <param name="soundPlayback">登録済みの効果音の再生先</param>
        /// <param name="scope">再生先の寿命</param>
        public static void Bind(ISoundPlayback soundPlayback, IScope scope) {
            var binding = new object();
            s_binding = binding;
            s_soundPlayback = soundPlayback;
            DomainReloadHook.Register(ClearBinding);
            scope.ExpiredEvent += () => {
                if (ReferenceEquals(s_binding, binding)) {
                    ClearBinding();
                }
            };
        }
        /// <summary>
        /// 登録済みの効果音を一度再生する
        /// </summary>
        /// <param name="sheetName">キューシート名</param>
        /// <param name="cueName">キュー名</param>
        public static void PlayOneShot(string sheetName, string cueName) => s_soundPlayback?.PlayOneShot(sheetName, cueName);

        /// <summary>
        /// 効果音の再生先との接続を解除する
        /// </summary>
        private static void ClearBinding() {
            DomainReloadHook.Unregister(ClearBinding);
            s_binding = null;
            s_soundPlayback = null;
        }
    }
}
