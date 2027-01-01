using System.Threading;
using Cysharp.Threading.Tasks;

namespace SampleGame.Battle.Application {
    /// <summary>
    /// バトル中のポーズダイアログを表示する
    /// </summary>
    internal interface IPauseDialogNavigator {
        /// <summary>
        /// ポーズダイアログを表示し、撤退が選ばれたかを返す
        /// </summary>
        /// <param name="cancellationToken">表示を中止するトークン</param>
        UniTask<bool> ShowAsync(CancellationToken cancellationToken);
    }
}
