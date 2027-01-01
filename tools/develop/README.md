# 開発ツール

## C# の整形

Unity で `game-framework.sln` と C# プロジェクトファイルを生成する。
PowerShell 7 と `jb` が必要。動作確認には JetBrains ReSharper GlobalTools 2026.3.2 を使用した。

リポジトリルートから、生成済みソリューションに含まれる C# ファイルを指定する。

```powershell
./tools/develop/format-csharp.ps1 -Path @(
    'Assets/SampleGame/Scripts/Runtime/Battle/Application/UseCase/PlayerUseCase.cs'
    'Assets/SampleGame/Scripts/Runtime/Battle/Application/UseCase/PauseUseCase.cs'
)
```

引数は現在のディレクトリを基準とするファイルパス、または絶対パス。
`Built-in: Reformat Code` が `.editorconfig` と共有 `game-framework.sln.DotSettings` に従って整形する。
Unity に追加したばかりのファイルは、ソリューションを再生成してから指定する。

## Roslyn アナライザー

[ビルドとテスト](roslyn/README.md)
