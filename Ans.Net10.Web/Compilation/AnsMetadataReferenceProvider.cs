// rev 2026-11-27

using Microsoft.CodeAnalysis;
using System.Collections.Immutable;

namespace Ans.Net10.Web.Compilation
{

    /// <summary>
    /// Потокобезопасный провайдер метаданных сборок (<see cref="MetadataReference"/>), 
    /// обеспечивающий компилятор Roslyn ссылками на базовые библиотеки платформы и сборки приложения.
    /// </summary>
    public sealed class AnsMetadataReferenceProvider
    {

        private readonly Lazy<ImmutableArray<MetadataReference>> _baseReferences;


        /* ctor */


        /// <summary>
        /// Инициализирует новый экземпляр класса <see cref="AnsMetadataReferenceProvider"/>.
        /// </summary>
        public AnsMetadataReferenceProvider()
        {
            _baseReferences = new Lazy<ImmutableArray<MetadataReference>>(
                _buildBaseReferences,
                LazyThreadSafetyMode.ExecutionAndPublication);
        }


        /* functions */


        /// <summary>
        /// Возвращает базовые ссылки на метаданные стандартных и подключенных при старте сборок.
        /// </summary>
        /// <returns>Неизменяемый массив базовых ссылок <see cref="MetadataReference"/>.</returns>
        public ImmutableArray<MetadataReference> GetBaseReferences()
        {
            return _baseReferences.Value;
        }


        /* privates */


        private static ImmutableArray<MetadataReference> _buildBaseReferences()
        {
            var references1 = new List<MetadataReference>();
            var loadedPaths1 = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") is string tpa1
                && !string.IsNullOrEmpty(tpa1))
                foreach (var path1 in tpa1.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
                    if (File.Exists(path1)
                        && loadedPaths1.Add(path1))
                        references1.Add(MetadataReference.CreateFromFile(path1));

            foreach (var assembly1 in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (assembly1.IsDynamic
                    || string.IsNullOrEmpty(assembly1.Location))
                    continue;
                if (File.Exists(assembly1.Location)
                    && loadedPaths1.Add(assembly1.Location))
                    references1.Add(MetadataReference.CreateFromFile(assembly1.Location));
            }

            return [.. references1];
        }

    }

}
