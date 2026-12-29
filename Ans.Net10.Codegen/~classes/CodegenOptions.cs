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


        /// <summary>
        /// Переопределяет версию генерируемого Web API. Если не задано — берется из схемы.
        /// </summary>
        public int? ApiVersion { get; init; }


        /// <summary>
        /// Корневой каталог решения (по умолчанию определяется автоматически через <see cref="SuppApp.VSSolutionPath"/>).
        /// </summary>
        public string SolutionDirectory { get; init; } = SuppApp.VSSolutionPath;


        /// <summary>
        /// Базовое имя / пространство имен решения (по умолчанию определяется через <see cref="SuppApp.VSSolutionName"/>).
        /// </summary>
        public string SolutionName { get; init; } = SuppApp.VSSolutionName;


        /// <summary>
        /// Путь к файлу XML-схемы данных (по умолчанию <c>schema.xml</c> в корне проекта генератора <see cref="SuppApp.VSProjectPath"/>).
        /// </summary>
        public string SchemaXmlPath { get; init; }
            = Path.Combine(SuppApp.VSProjectPath, "schema.xml");


        /// <summary>
        /// Суффикс имени проекта общей библиотеки ядра данных (по умолчанию <c>Common</c>).
        /// </summary>
        public string ProjectCommonName { get; init; } = "Common";


        /// <summary>
        /// Суффикс имени проекта веб-приложения управления данными (АРМ).
        /// Если не задан, наследует значение <see cref="ProjectCommonName"/>.
        /// </summary>
        public string? ProjectARMName { get; init; }


        /// <summary>
        /// Суффикс имени проекта Web API.
        /// Если не задан, наследует значение <see cref="ProjectARMName"/> (и далее <see cref="ProjectCommonName"/>).
        /// </summary>
        public string? ProjectApiName { get; init; }


        /// <summary>
        /// Имя единого класса контекста базы данных Entity Framework Core.
        /// </summary>
        public string DbContextName { get; init; } = "AppDbContext";


        /// <summary>
        /// Включает генерацию слоя данных (<c>Entities</c>, <c>DbContext</c>, <c>Repositories</c>, <c>DbHub</c>).
        /// </summary>
        public bool GenerateCommon { get; init; } = true;


        /// <summary>
        /// Включает генерацию файлов ресурсов локализации (<c>.resx</c>).
        /// </summary>
        public bool GenerateResources { get; init; } = true;


        /// <summary>
        /// Включает генерацию интерфейса управления на Blazor Web App (<c>ARMWebApp</c>).
        /// </summary>
        public bool GenerateARMWebApp { get; init; } = true;


        /// <summary>
        /// Включает генерацию конечных точек Web API (<c>ApiWebApp</c>).
        /// </summary>
        public bool GenerateApiWebApp { get; init; } = true;


        /* computed properties */


        /// <summary>
        /// Итоговый суффикс проекта АРМ с учетом каскадного наследования от <see cref="ProjectCommonName"/>.
        /// </summary>
        public string EffectiveARMName
            => string.IsNullOrWhiteSpace(ProjectARMName) ? ProjectCommonName : ProjectARMName;


        /// <summary>
        /// Итоговый суффикс проекта Web API с учетом каскадного наследования от <see cref="EffectiveARMName"/>.
        /// </summary>
        public string EffectiveApiName
            => string.IsNullOrWhiteSpace(ProjectApiName) ? EffectiveARMName : ProjectApiName;


        /// <summary>
        /// Пространство имен и имя проекта библиотеки ядра данных (например, <c>Data.Common</c>).
        /// </summary>
        public string CommonNamespace
            => $"{SolutionName}.{ProjectCommonName}";


        /// <summary>
        /// Каталог проекта библиотеки ядра данных.
        /// </summary>
        public string CommonPath
            => Path.Combine(SolutionDirectory, CommonNamespace);


        /// <summary>
        /// Пространство имен и имя проекта веб-приложения управления (например, <c>Data.ARMWebApp</c>).
        /// </summary>
        public string ARMWebAppNamespace
            => $"{SolutionName}.{EffectiveARMName}";


        /// <summary>
        /// Каталог проекта веб-приложения управления.
        /// </summary>
        public string ARMWebAppPath
            => Path.Combine(SolutionDirectory, ARMWebAppNamespace);


        /// <summary>
        /// Пространство имен и имя проекта Web API (например, <c>Data.WebApi</c>).
        /// </summary>
        public string ApiWebAppNamespace
            => $"{SolutionName}.{EffectiveApiName}";


        /// <summary>
        /// Каталог проекта Web API.
        /// </summary>
        public string ApiWebAppPath
            => Path.Combine(SolutionDirectory, ApiWebAppNamespace);

    }

}
