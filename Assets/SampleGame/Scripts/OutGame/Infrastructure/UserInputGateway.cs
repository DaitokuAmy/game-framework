using GameFramework;
using SampleGame.OutGame.Application;

namespace SampleGame.OutGame.Infrastructure {
    /// <summary>
    /// OutGame のユーザー入力を UseCase に接続する
    /// </summary>
    public sealed class UserInputGateway {
        private readonly IUserInputSource _input;
        private readonly SortieUseCase _sortie;

        /// <summary>
        /// 入力元と操作の実行先を指定する
        /// </summary>
        /// <param name="input">OutGame の入力元</param>
        /// <param name="sortie">出撃操作の UseCase</param>
        public UserInputGateway(IUserInputSource input, SortieUseCase sortie) {
            _input = input;
            _sortie = sortie;
        }

        /// <summary>
        /// OutGame がアクティブな間だけ入力を受け付ける
        /// </summary>
        /// <param name="scope">アクティブ期間のスコープ</param>
        public void Activate(IScope scope) {
            _input.BackRequested += _sortie.Back;
            scope.ExpiredEvent += () => {
                _input.BackRequested -= _sortie.Back;
                _input.Disable();
            };
            _input.Enable();
        }
    }
}
