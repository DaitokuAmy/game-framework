using System;
using UnityEngine;

namespace SampleGameEngine {
    /// <summary>
    /// キューシート内の SE を参照する
    /// </summary>
    [Serializable]
    public struct SECueReference {
        [SerializeField]
        private string _sheetName;
        [SerializeField]
        private int _cueId;

        /// <summary>キューシート名</summary>
        public string SheetName => _sheetName;
        /// <summary>シート内のキュー ID</summary>
        public int CueId => _cueId;
        /// <summary>参照が設定されているか</summary>
        public bool IsAssigned => !string.IsNullOrEmpty(_sheetName);
    }
}
