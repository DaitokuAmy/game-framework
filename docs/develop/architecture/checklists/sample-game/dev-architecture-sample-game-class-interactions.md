# クラス間連携

## 適用条件

SampleGame で UseCase への入力、または UseCase から外界・表示への出力を追加・変更・レビューするときに使う。対象となる入力・出力の経路ごとに確認する。

## 参照規約

- [クラス配置ガイドの経路表](../../rules/sample-game/dev-architecture-sample-game-class-placement.md#usecase-を境にした処理の流れ)
- [アセンブリ設計](../../rules/sample-game/dev-architecture-sample-game-assembly-design.md)

## 確認項目

- [ ] 入力元は「UseCase への入力」の表のどの行に当てはまるか。通知の受け手と UseCase をたどれ、操作の判断と進行は UseCase にあるか。
- [ ] UseCase から外界や表示への依頼は「UseCase からの出力」の表のどの行に当てはまるか。複数の経路を使う場合は、経路ごとに契約と実装をたどれるか。
- [ ] 各型は該当する行で指定したアセンブリに属しているか。実ファイルを含む `.asmdef` または `.asmref` で確認する。Repository、Gateway、ViewPort、ViewModelPort の各契約は Application、外界への具象実装は Infrastructure、表示への具象実装は Presentation にあるか。
- [ ] 一度限りの表示操作と、再 Bind 時にも必要な表示状態を区別できる。[ジャンプの実例](../../../design/features/sample-game/examples/dev-design-sample-game-player-jump.md) では両方の経路を使う。
- [ ] View の読み取り用契約は、利用する View と同じアセンブリにあるか。View のアセンブリは Presentation を参照していないか。
