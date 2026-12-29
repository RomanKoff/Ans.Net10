// rev 2026-12-29

using Ans.Net10.Codegen.Generators;
using Ans.Net10.Codegen.Models;
using Ans.Net10.Codegen.Xml;

namespace Ans.Net10.Codegen
{

    /// <summary>
    /// Контракт генератора артефактов исходного кода на основе семантической модели схемы.
    /// </summary>
    public interface ICodeGenerator
    {
        /// <summary>
        /// Асинхронно выполняет генерацию файлов целевого слоя.
        /// </summary>
        /// <param name="schema">Обогащенная семантическая модель схемы данных.</param>
        /// <param name="options">Параметры конфигурации кодогенерации.</param>
        /// <param name="cancellationToken">Токен отмены асинхронной операции.</param>
        /// <returns>Задача, представляющая асинхронную операцию генерации.</returns>
        Task GenerateAsync(
            SchemaModel schema,
            CodegenOptions options,
            CancellationToken cancellationToken = default);
    }



    /// <summary>
    /// Единый координатор запуска генераторов исходного кода целевого решения.
    /// </summary>
    public static class Gen
    {

        /* functions */


        /// <summary>
		/// Возвращает список активных генераторов целевого решения.
		/// </summary>
		/// <returns>Коллекция генераторов <see cref="ICodeGenerator"/>.</returns>
		public static IReadOnlyList<ICodeGenerator> GetGenerators()
        {
            return
            [
                new CommonEntitiesGen(),
                new CommonDbContextGen(),
                new CommonRepositoriesGen(),
                new CommonDbHubGen(),
                new CommonResourcesGen(),
                new ApiModelsGen(),
                new ApiServicesGen(),
                new ApiEndpointsGen(),
            ];
        }


        /* methods */


        /// <summary>
		/// Асинхронно загружает схему данных из <see cref="CodegenOptions.SchemaXmlPath"/>, строит модель
		/// и выполняет генерацию всех подключенных слоев решения.
		/// </summary>
		/// <param name="options">Параметры конфигурации кодогенерации.</param>
		/// <param name="cancellationToken">Токен отмены асинхронной операции.</param>
		/// <returns>Задача, представляющая асинхронную операцию генерации.</returns>
		public static async Task GenerateAsync(
            CodegenOptions options,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(options);

            var loadResult1 = await SchemaXmlLoader.LoadFromFileAsync(
                options.SchemaXmlPath,
                cancellationToken);
            var schemaModel1 = SchemaModelBuilder.Build(loadResult1.Schema);

            await GenerateAsync(schemaModel1, options, cancellationToken);
        }


        /// <summary>
        /// Асинхронно выполняет генерацию всех подключенных слоев решения на основе <paramref name="schema"/>.
        /// </summary>
        /// <param name="schema">Обогащенная семантическая модель схемы данных.</param>
        /// <param name="options">Параметры конфигурации кодогенерации.</param>
        /// <param name="cancellationToken">Токен отмены асинхронной операции.</param>
        /// <returns>Задача, представляющая асинхронную операцию генерации.</returns>
        public static async Task GenerateAsync(
            SchemaModel schema,
            CodegenOptions options,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(schema);
            ArgumentNullException.ThrowIfNull(options);

            foreach (var generator1 in GetGenerators())
            {
                cancellationToken.ThrowIfCancellationRequested();
                await generator1.GenerateAsync(schema, options, cancellationToken);
            }
        }

    }

}
