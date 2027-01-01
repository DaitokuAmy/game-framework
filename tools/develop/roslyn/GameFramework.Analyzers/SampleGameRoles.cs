using System;
using Microsoft.CodeAnalysis;

namespace GameFramework.Analyzers {
    /// <summary>SampleGame の型名と層の対応</summary>
    internal static class SampleGameRoles {
        internal const string Application = "SampleGame.Application";
        internal const string DomainService = "SampleGame.DomainService";
        internal const string Infrastructure = "SampleGame.Infrastructure";
        internal const string Presentation = "SampleGame.Presentation";

        private static readonly string[] s_suffixes = { "UseCase", "DomainService", "Repository", "Gateway", "Presenter", "Processor" };

        /// <summary>
        /// 検査対象の Runtime アセンブリかを判定する
        /// </summary>
        /// <param name="assemblyName">アセンブリ名</param>
        internal static bool IsRuntimeAssembly(string assemblyName) =>
            assemblyName is Application or DomainService or Infrastructure or Presentation
                or "SampleGame.Core" or "SampleGame.Domain" or "SampleGame.View" or "SampleGame.Lifecycle";

        /// <summary>
        /// 型名に含まれる役割を取得する
        /// </summary>
        /// <param name="name">型名</param>
        internal static string GetNamedRole(string name) {
            foreach (var suffix in s_suffixes) {
                if (name.EndsWith(suffix, StringComparison.Ordinal)) {
                    return suffix;
                }
            }

            return null;
        }

        /// <summary>
        /// 契約または基底型からクラスの役割を取得する
        /// </summary>
        /// <param name="type">対象のクラス</param>
        internal static string GetContractRole(INamedTypeSymbol type) {
            foreach (var contract in type.AllInterfaces) {
                var role = GetNamedRole(contract.Name);
                if (contract.ContainingAssembly.Name == Application && contract.Name.StartsWith("I", StringComparison.Ordinal)
                    && role is "Repository" or "Gateway") {
                    return role;
                }
            }

            for (var ancestor = type.BaseType; ancestor != null; ancestor = ancestor.BaseType) {
                if ((ancestor.ContainingAssembly.Name == "GameFramework" || ancestor.ContainingAssembly.Name == Presentation)
                    && GetNamedRole(ancestor.Name) == "Presenter") {
                    return "Presenter";
                }
            }

            return null;
        }

        /// <summary>
        /// 操作の実装を担当する SampleGame の層を取得する
        /// </summary>
        /// <param name="type">操作の型</param>
        internal static string GetProcedureLayer(INamedTypeSymbol type) {
            if (type == null || !IsRuntimeAssembly(type.ContainingAssembly.Name)) {
                return null;
            }

            var role = GetNamedRole(type.Name);
            if (type.TypeKind == TypeKind.Class && (GetContractRole(type) ?? role) is "UseCase" or "DomainService" or "Repository" or "Gateway" or "Presenter") {
                return type.ContainingAssembly.Name;
            }

            if (type.TypeKind == TypeKind.Interface && type.ContainingAssembly.Name == Application
                && type.Name.StartsWith("I", StringComparison.Ordinal)) {
                if (role is "Repository" or "Gateway") {
                    return Infrastructure;
                }

                if (type.Name.EndsWith("ViewPort", StringComparison.Ordinal)) {
                    return Presentation;
                }
            }

            return null;
        }
    }
}
