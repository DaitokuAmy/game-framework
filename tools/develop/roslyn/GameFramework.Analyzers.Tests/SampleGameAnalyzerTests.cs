using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Xunit;

namespace GameFramework.Analyzers.Tests {
    /// <summary>SampleGame の許容例と違反例をコンパイルして診断を確認する</summary>
    public sealed class SampleGameAnalyzerTests {
        /// <summary>
        /// Application 内の操作と共有手順を判別する
        /// </summary>
        /// <param name="source">操作を宣言するソース</param>
        /// <param name="expectedCount">警告の期待件数</param>
        [Theory]
        [InlineData("class PlayerUseCase { void Run(WeaponUseCase weapon) => weapon.SetFireInput(); }", 1)]
        [InlineData("class PauseUseCase { bool Check(BattleFlowUseCase battle) => battle.Finished; }", 1)]
        [InlineData("class PlayerUseCase { System.Action Run(WeaponUseCase weapon) => weapon.SetFireInput; }", 1)]
        [InlineData("class PlayerUseCase { void Run(WeaponUseCase weapon) => weapon?.SetFireInput(); }", 1)]
        [InlineData("class PlayerUseCase { void Run() => this.Stop(); void Stop() {} }", 0)]
        [InlineData("class SessionUseCase { void Run(WeaponActorProcessor processor) => processor.Hide(); }", 0)]
        [InlineData("class EnemyActorProcessor { void Run(WeaponUseCase weapon) => weapon.SetFireInput(); }", 1)]
        [InlineData("class SessionUseCase { void Run(IUserInputGateway gateway) => gateway.Enable(); }", 0)]
        public async Task ApplicationProcedureAccess(string source, int expectedCount) {
            var compilation = CreateCompilation("SampleGame.Application", source + """
                public class WeaponUseCase { public void SetFireInput() {} }
                public class BattleFlowUseCase { public bool Finished => true; }
                internal sealed class WeaponActorProcessor { public void Hide() {} }
                public interface IUserInputGateway { void Enable(); }
                """);

            await AssertWarnings(compilation, new ProcedureCallAnalyzer(), "GFSG001", expectedCount);
        }

        /// <summary>
        /// Infrastructure 内の契約経由の操作と Application への通知を判別する
        /// </summary>
        /// <param name="source">Infrastructure 側のソース</param>
        /// <param name="expectedCount">警告の期待件数</param>
        [Theory]
        [InlineData("class ActorAssetRepository { void Run(IUserInputGateway gateway) => gateway.Enable(); }", 1)]
        [InlineData("class ActorAssetRepository { void Run(UserInputGateway gateway) => gateway.Enable(); }", 1)]
        [InlineData("class ActorAssetRepository { void Run(IAssetRepository repository) => repository.Load(); }", 1)]
        [InlineData("class UserInputGateway { public void Enable() {} void Run(IAssetRepository repository) => repository.Load(); }", 1)]
        [InlineData("class ActorAssetRepository : IAssetRepository { public void Load() {} void Run() => ((IAssetRepository)this).Load(); }", 0)]
        [InlineData("class PlayerContactSensorGateway { void Run(PlayerUseCase player) => player.ObserveGround(); }", 0)]
        public async Task InfrastructureProcedureAccess(string source, int expectedCount) {
            var application = CreateCompilation("SampleGame.Application", """
                public interface IUserInputGateway { void Enable(); }
                public interface IAssetRepository { void Load(); }
                public class PlayerUseCase { public void ObserveGround() {} }
                """);
            var compilation = CreateCompilation("SampleGame.Infrastructure", source, dependency: application);
            if (!source.Contains("class UserInputGateway")) {
                compilation = compilation.AddSyntaxTrees(CSharpSyntaxTree.ParseText(
                    "class UserInputGateway : IUserInputGateway { public void Enable() {} }"));
            }

            await AssertWarnings(compilation, new ProcedureCallAnalyzer(), "GFSG001", expectedCount);
        }

        /// <summary>
        /// DomainService から別の DomainService への呼び出しを検出する
        /// </summary>
        [Fact]
        public async Task DomainServiceAccess() {
            var compilation = CreateCompilation("SampleGame.DomainService", """
                class BattleDomainService {
                    void Run(BattleProgressDomainService progress) => progress.Tick();
                }
                class BattleProgressDomainService { public void Tick() {} }
                """);

            await AssertWarnings(compilation, new ProcedureCallAnalyzer(), "GFSG001", 1);
        }

        /// <summary>
        /// Presenter の継承と別の Presenter への委譲を判別する
        /// </summary>
        /// <param name="source">派生クラスのソース</param>
        /// <param name="expectedCount">警告の期待件数</param>
        [Theory]
        [InlineData("class PauseDialogPresenter : MessageDialogPresenter { void Run() => base.Show(); }", 0)]
        [InlineData("class PauseDialogPresenter : MessageDialogPresenter { void Run(MessageDialogPresenter dialog) => dialog.Show(); }", 1)]
        public async Task PresenterAccess(string source, int expectedCount) {
            var compilation = CreateCompilation("SampleGame.Presentation",
                source + "class MessageDialogPresenter { public void Show() {} }");

            await AssertWarnings(compilation, new ProcedureCallAnalyzer(), "GFSG001", expectedCount);
        }

        /// <summary>
        /// 接尾辞とアセンブリの対応を確認する
        /// </summary>
        /// <param name="assemblyName">宣言先のアセンブリ名</param>
        /// <param name="source">検査する型宣言</param>
        /// <param name="expectedCount">警告の期待件数</param>
        [Theory]
        [InlineData("SampleGame.Application", "class PlayerUseCase {}", 0)]
        [InlineData("SampleGame.Presentation", "class PlayerUseCase {}", 1)]
        [InlineData("SampleGame.Application", "class BattleEffectPresenter {}", 1)]
        [InlineData("SampleGame.Presentation", "class ActorPresenter {} class PlayerActorDisplay : ActorPresenter {}", 1)]
        [InlineData("SampleGame.Domain", "class LoadoutDomainService {}", 1)]
        [InlineData("SampleGame.Infrastructure", "internal sealed class WeaponActorProcessor {}", 1)]
        [InlineData("SampleGame.Application", "interface IUserInputGateway {}", 0)]
        [InlineData("SampleGame.Infrastructure", "interface IUserInputGateway {}", 1)]
        [InlineData("OtherGame", "class PlayerUseCase {}", 0)]
        public async Task SuffixPlacement(string assemblyName, string source, int expectedCount) {
            await AssertWarnings(CreateCompilation(assemblyName, source), new SuffixPlacementAnalyzer(), "GFSG002", expectedCount);
        }

        /// <summary>
        /// 契約から Repository の接尾辞を検査する
        /// </summary>
        /// <param name="className">実装クラス名</param>
        /// <param name="expectedCount">警告の期待件数</param>
        [Theory]
        [InlineData("SignalBreakSaveRepository", 0)]
        [InlineData("SignalBreakSave", 1)]
        public async Task RepositoryContractSuffix(string className, int expectedCount) {
            var application = CreateCompilation("SampleGame.Application", "public interface ISignalBreakSaveRepository {}");
            var compilation = CreateCompilation("SampleGame.Infrastructure", $"class {className} : ISignalBreakSaveRepository {{}}",
                dependency: application);

            await AssertWarnings(compilation, new SuffixPlacementAnalyzer(), "GFSG002", expectedCount);
        }

        /// <summary>
        /// DTO のファイル名と型種別を確認する
        /// </summary>
        /// <param name="filePath">宣言ファイルのパス</param>
        /// <param name="source">検査する型宣言</param>
        /// <param name="expectedCount">警告の期待件数</param>
        [Theory]
        [InlineData("OutGame/Application/DataTransferObjects.cs", "public readonly struct SortieEquipmentDto {}", 0)]
        [InlineData("DomainService/DataTransferObjects.cs", "public class LoadoutResolutionDto {}", 0)]
        [InlineData("SortieEquipmentDto.cs", "public readonly struct SortieEquipmentDto {}", 1)]
        [InlineData("DataTransferObjects.cs", "public struct SortieEquipment {}", 1)]
        [InlineData("DataTransferObjects.cs", "public enum LoadStatusDto { Loaded }", 1)]
        [InlineData("DataTransferObjects.cs", "public static class LoadStatusDto {}", 1)]
        [InlineData("Definitions.cs", "public enum LoadStatus { Loaded }", 0)]
        public async Task DtoDeclaration(string filePath, string source, int expectedCount) {
            var compilation = CreateCompilation("SampleGame.Application", source, filePath);
            await AssertWarnings(compilation, new DtoDeclarationAnalyzer(), "GFSG003", expectedCount);
        }

        /// <summary>
        /// 検査対象のアセンブリをメモリ内でコンパイルする
        /// </summary>
        /// <param name="assemblyName">対象のアセンブリ名</param>
        /// <param name="source">検査するソース</param>
        /// <param name="filePath">ソースのファイルパス</param>
        /// <param name="dependency">参照アセンブリのコンパイル</param>
        private static CSharpCompilation CreateCompilation(string assemblyName, string source, string filePath = "Example.cs",
            CSharpCompilation dependency = null) {
            var compilation = CSharpCompilation.Create(assemblyName, new[] { CSharpSyntaxTree.ParseText(source, path: filePath) },
                new[] { MetadataReference.CreateFromFile(typeof(object).Assembly.Location) },
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            if (dependency == null) {
                return compilation;
            }

            using var stream = new MemoryStream();
            var result = dependency.Emit(stream);
            Assert.True(result.Success, string.Join("\n", result.Diagnostics));
            return compilation.AddReferences(MetadataReference.CreateFromImage(stream.ToArray()));
        }

        /// <summary>
        /// コンパイルと診断の件数・識別子・重大度を確認する
        /// </summary>
        /// <param name="compilation">検査対象のコンパイル</param>
        /// <param name="analyzer">実行するアナライザー</param>
        /// <param name="id">診断 ID</param>
        /// <param name="expectedCount">警告の期待件数</param>
        private static async Task AssertWarnings(CSharpCompilation compilation, DiagnosticAnalyzer analyzer, string id, int expectedCount) {
            Assert.Empty(compilation.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));
            var diagnostics = await compilation.WithAnalyzers(ImmutableArray.Create(analyzer)).GetAnalyzerDiagnosticsAsync();
            Assert.True(diagnostics.Length == expectedCount, $"Expected {expectedCount} warnings. Found: {string.Join("\n", diagnostics)}");
            Assert.All(diagnostics, diagnostic => {
                Assert.Equal(id, diagnostic.Id);
                Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);
                Assert.True(diagnostic.Location.IsInSource);
            });
        }
    }
}
