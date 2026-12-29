// rev 2026-12-29

using Ans.Net10.Common;

namespace Ans.Net10.Codegen
{

    /// <summary>
    /// Конфигурация параметров генерации исходного кода целевого решения.
    /// </summary>
    public sealed class CodegenOptions
    {

        /* inits properties */

        public string SolutionDirectory { get; init; } = SuppApp.VSSolutionPath;

        public string SolutionName { get; init; } = SuppApp.VSSolutionName;

        public string SchemaXmlPath { get; init; }
            = Path.Combine(SuppApp.VSProjectPath, "schema.xml");

        /// <summary>
        /// Суффикс имени проекта общей библиотеки ядра данных (например, <c>RaspExam.Common</c>).
        /// Если не задан (<see langword="null"/> или пусто) — генерация слоя <c>Common</c> отключается.
        /// </summary>
        public string? ProjectCommonName { get; init; }

        /// <summary>
        /// Суффикс имени проекта веб-приложения управления данными (АРМ).
        /// Если не задан — генерация слоя <c>ARMWebApp</c> отключается.
        /// </summary>
        public string? ProjectARMName { get; init; }

        /// <summary>
        /// Суффикс имени проекта Web API (например, <c>RaspExam.WebAPI</c>).
        /// Если не задан — генерация слоя <c>ApiWebApp</c> отключается.
        /// </summary>
        public string? ProjectApiName { get; init; }

        public string DbContextName { get; init; } = "AppDbContext";

        /// <summary>
        /// Переопределяет версию генерируемого Web API. Если не задано — берется из схемы.
        /// </summary>
        public int? ApiVersion { get; init; }

        /* module switches */

        public bool GenerateCommon { get; init; } = true;
        public bool GenerateResources { get; init; } = true;
        public bool GenerateARMWebApp { get; init; } = true;

        public bool GenerateApiWebApp { get; init; } = true;
        public bool GenerateApiModels { get; init; } = true;
        public bool GenerateApiServices { get; init; } = true;
        public bool GenerateApiEndpoints { get; init; } = true;

        /* scope filters */

        public IReadOnlySet<string>? IncludeCatalogs { get; init; }
        public IReadOnlySet<string>? ExcludeCatalogs { get; init; }
        public IReadOnlySet<string>? ExcludeEntities { get; init; }

        /* computed properties */

        public bool IsCommonEnabled
            => GenerateCommon && !string.IsNullOrWhiteSpace(ProjectCommonName);

        public bool IsResourcesEnabled
            => IsCommonEnabled && GenerateResources;

        public bool IsARMEnabled
            => GenerateARMWebApp && !string.IsNullOrWhiteSpace(ProjectARMName);

        public bool IsApiEnabled
            => GenerateApiWebApp && !string.IsNullOrWhiteSpace(ProjectApiName);

        public string CommonNamespace
            => $"{SolutionName}.{ProjectCommonName}";

        public string CommonPath
            => Path.Combine(SolutionDirectory, CommonNamespace);

        public string ARMWebAppNamespace
            => $"{SolutionName}.{ProjectARMName}";

        public string ARMWebAppPath
            => Path.Combine(SolutionDirectory, ARMWebAppNamespace);

        public string ApiWebAppNamespace
            => $"{SolutionName}.{ProjectApiName}";

        public string ApiWebAppPath
            => Path.Combine(SolutionDirectory, ApiWebAppNamespace);

    }

}
