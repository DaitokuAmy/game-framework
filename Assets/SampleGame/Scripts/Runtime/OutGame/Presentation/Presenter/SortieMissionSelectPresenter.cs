using System;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameFramework;
using GameFramework.UISystem;
using R3;
using SampleGame.Core;
using SampleGame.OutGame.Application;
using SampleGame.OutGame.View;
using UnityEngine;
using VContainer;

namespace SampleGame.OutGame.Presentation {
    /// <summary>
    /// ミッション一覧を表示し、決定したミッションで難易度選択を開く
    /// </summary>
    public class SortieMissionSelectPresenter : UIScreenPresenter<SortieMissionSelectUIScreen> {
        [Inject]
        private IMasterRepository _masterRepository;
        [Inject]
        private IUIAssetRepository _uiAssetRepository;
        [Inject]
        private SortieUseCase _sortieUseCase;

        private int _previewVersion;

        /// <inheritdoc/>
        public override string ScreenAssetId => "Assets/SampleGame/UI/OutGame/Prefabs/Screen/pfb_ui_out_game_sortie_mission_select_screen.prefab";

        /// <inheritdoc/>
        protected override void Activate(IScope scope) {
            var missions = _masterRepository.BattleMissions
                .Where(record => record != null && !string.IsNullOrWhiteSpace(record.Id) && !string.IsNullOrWhiteSpace(record.Name))
                .ToArray();
            View.SetMissions(missions.Select(mission => mission.Name).ToArray(), scope);
            if (missions.Length == 0) {
                View.SetDetails("ミッション選択", "選択できるミッションがありません。");
                return;
            }

            var cancellationToken = scope.Token;
            var focusedIndex = -1;
            void ShowPreview(int index) {
                if (focusedIndex != index) {
                    focusedIndex = index;
                    ShowPreviewAsync(missions[index], cancellationToken).Forget();
                }
            }

            View.FocusedIndexSubject.TakeUntil(scope).Subscribe(ShowPreview);
            View.SelectedIndexSubject.TakeUntil(scope).Subscribe(index => {
                ShowPreview(index);
                View.FocusMission(index);
                _sortieUseCase.OpenDifficultySelectionAsync(missions[index].Id).Forget();
            });

            var index = Mathf.Max(0, Array.FindIndex(missions, record => record.Id == _sortieUseCase.SelectedMissionId));
            ShowPreview(index);
            View.SetDefaultMissionFocus(index);
        }

        private async UniTask ShowPreviewAsync(IBattleMissionMaster record, CancellationToken cancellationToken) {
            var version = ++_previewVersion;
            View.SetDetails(record.Name, record.Description);
            try {
                var thumbnail = await _uiAssetRepository.LoadThumbnailAsync(record.ThumbnailAssetKey, cancellationToken);
                if (version == _previewVersion && !cancellationToken.IsCancellationRequested) {
                    View.SetThumbnail(thumbnail);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) {
            }
            catch (Exception exception) {
                Debug.LogWarning($"ミッションのサムネイルを読み込めませんでした。ID: {record.Id}\n{exception.Message}");
            }
        }
    }
}
