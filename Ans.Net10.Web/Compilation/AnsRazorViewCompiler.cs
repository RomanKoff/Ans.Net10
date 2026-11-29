// rev 2026-11-28

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.Mvc.Razor.Compilation;
using Microsoft.AspNetCore.Mvc.Razor.Extensions;
using Microsoft.AspNetCore.Razor.Hosting;
using Microsoft.AspNetCore.Razor.Language;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;
using Microsoft.CodeAnalysis.Razor;
using Microsoft.CodeAnalysis.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Primitives;
using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Runtime.Loader;
using System.Text;

namespace Ans.Net10.Web.Compilation
{

    /// <summary>
    /// Высокопроизводительный рантайм-компилятор Razor-представлений (<c>.cshtml</c>) 
    /// на базе <see cref="RazorProjectEngine"/> и Roslyn (<see cref="CSharpCompilation"/>),
    /// полностью заменяющий устаревший механизм <c>Microsoft.AspNetCore.Mvc.Razor.RuntimeCompilation</c>.
    /// </summary>
    public sealed partial class AnsRazorViewCompiler
        : IViewCompiler,
        IDisposable
    {

        private readonly IWebHostEnvironment _env;
        private readonly LibWebOptions _options;
        private readonly AnsMetadataReferenceProvider _referenceProvider;
        private readonly ApplicationPartManager _partManager;
        private readonly IServiceProvider _services;
        private readonly ILogger<AnsRazorViewCompiler> _logger;

        private readonly ConcurrentDictionary<string, _CachedViewEntry> _cache = new(StringComparer.OrdinalIgnoreCase);
        private readonly ConcurrentDictionary<string, SemaphoreSlim> _compileLocks = new(StringComparer.OrdinalIgnoreCase);
        private readonly Lock _engineLock = new();
        private readonly FrozenDictionary<string, CompiledViewDescriptor> _precompiledViews = FrozenDictionary<string, CompiledViewDescriptor>.Empty;

        private RazorProjectEngine? _projectEngine;
        private AssemblyLoadContext? _viewsLoadContext;
        private CancellationTokenSource _resetTokenSource = new();
        private int _deltaCompiledCount;
        private long _lastCompileTicks;
        private bool _disposed;


        /* ctor */


        /// <summary>
        /// Инициализирует новый экземпляр класса <see cref="AnsRazorViewCompiler"/>.
        /// </summary>
        /// <param name="env">Среда выполнения веб-приложения для определения физического корня контента.</param>
        /// <param name="options">Параметры конфигурации библиотеки <c>Ans.Net10.Web</c>.</param>
        /// <param name="referenceProvider">Провайдер ссылок на метаданные сборок.</param>
        /// <param name="partManager">Менеджер прикладных частей приложения для обнаружения встроенных скомпилированных представлений.</param>
        /// <param name="logger">Экземпляр логгера компилятора.</param>
        public AnsRazorViewCompiler(
            IWebHostEnvironment env,
            LibWebOptions options,
            AnsMetadataReferenceProvider referenceProvider,
            ApplicationPartManager partManager,
            IServiceProvider services,
            ILogger<AnsRazorViewCompiler> logger)
        {
            ArgumentNullException.ThrowIfNull(env);
            ArgumentNullException.ThrowIfNull(options);
            ArgumentNullException.ThrowIfNull(referenceProvider);
            ArgumentNullException.ThrowIfNull(partManager);
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(logger);

            _env = env;
            _options = options;
            _referenceProvider = referenceProvider;
            _partManager = partManager;
            _services = services;
            _logger = logger;

            _viewsLoadContext = new AssemblyLoadContext($"AnsViews_{Guid.NewGuid():N}", isCollectible: true);
            _precompiledViews = _buildPrecompiledIndex(_partManager);
            _loadPrecompiledViews();
        }


        /* methods */


        /// <summary>
        /// Асинхронно компилирует или извлекает из кэша дескриптор Razor-представления по его виртуальному пути.
        /// </summary>
        /// <param name="relativePath">Относительный виртуальный путь к <c>.cshtml</c>-файлу (например, <c>"/Views/Home/Index.cshtml"</c>).</param>
        /// <returns>Задача, результатом которой является готовый дескриптор <see cref="CompiledViewDescriptor"/>.</returns>
        /// <exception cref="AnsRazorCompilationException">Вызывается при обнаружении ошибок синтаксиса Razor или C# в представлении.</exception>
        public async Task<CompiledViewDescriptor> CompileAsync(
            string relativePath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);
            ObjectDisposedException.ThrowIf(_disposed, this);

            var normalizedPath1 = _normalizePath(relativePath);

            if (_cache.TryGetValue(normalizedPath1, out var cached1) && _isCacheValid(cached1))
                return cached1.Descriptor;

            var pathLock1 = _compileLocks.GetOrAdd(normalizedPath1, static _ => new SemaphoreSlim(1, 1));
            await pathLock1.WaitAsync().ConfigureAwait(false);
            try
            {
                bool hadPreviousEntry1 = _cache.TryGetValue(normalizedPath1, out cached1);
                if (hadPreviousEntry1 && cached1 is not null && _isCacheValid(cached1))
                    return cached1.Descriptor;

                var entry1 = await _compileInternalAsync(normalizedPath1).ConfigureAwait(false);
                _cache[normalizedPath1] = entry1;

                if (!entry1.IsPrecompiled)
                {
                    Volatile.Write(ref _lastCompileTicks, Environment.TickCount64);
                    if (hadPreviousEntry1)
                    {
                        var threshold1 = _options.DynamicCompilation?.AutoResetThreshold ?? 100;
                        if (threshold1 > 0 && Interlocked.Increment(ref _deltaCompiledCount) >= threshold1)
                            ResetCache();
                    }
                }

                return entry1.Descriptor;
            }
            finally
            {
                pathLock1.Release();
            }
        }


        /// <summary>
        /// Принудительно очищает кэш скомпилированных представлений и выгружает динамический контекст сборок.
        /// </summary>
        public void ResetCache()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            CancellationTokenSource oldCts1;
            AssemblyLoadContext? oldContext1;

            lock (_engineLock)
            {
                _cache.Clear();
                _deltaCompiledCount = 0;
                _loadPrecompiledViews();

                oldCts1 = _resetTokenSource;
                _resetTokenSource = new CancellationTokenSource();

                oldContext1 = _viewsLoadContext;
                _viewsLoadContext = new AssemblyLoadContext($"AnsViews_{Guid.NewGuid():N}", isCollectible: true);
            }

            oldCts1.Cancel();
            oldCts1.Dispose();

            _clearMvcReflectionCaches();

            if (oldContext1 is not null)
            {
                foreach (var asm1 in oldContext1.Assemblies)
                    System.ComponentModel.TypeDescriptor.Refresh(asm1);
                oldContext1.Unload();
            }

            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);
            GC.WaitForPendingFinalizers();
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);

            _log.CacheReset(_logger);
        }


        /// <summary>
        /// Освобождает ресурсы компилятора и выгружает динамический контекст сборок представлений.
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            _cache.Clear();

            foreach (var semaphore1 in _compileLocks.Values)
                semaphore1.Dispose();
            _compileLocks.Clear();

            _resetTokenSource.Dispose();
            _viewsLoadContext?.Unload();
            _viewsLoadContext = null;
        }


        /// <summary>
        /// Выполняет пакетную компиляцию набора Razor-представлений в единую общую сборку
        /// для минимизации потребления памяти и ускорения прогрева кэша.
        /// </summary>
        /// <param name="relativePaths">Коллекция виртуальных путей к <c>.cshtml</c>-файлам.</param>
        /// <param name="cancellationToken">Токен отмены операции.</param>
        /// <returns>Сводный результат пакетной компиляции (количество успешных, ошибочных и список ошибок).</returns>
        public async
            Task<(int SucceededCount, int FailedCount, IReadOnlyList<AnsCompilationError> Errors)>
            CompileBatchAsync(
            IEnumerable<string> relativePaths,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(relativePaths);
            ObjectDisposedException.ThrowIf(_disposed, this);

            var engine1 = _getOrCreateProjectEngine();
            var toCompile1 = new List<(string NormalizedPath, RazorProjectItem Item, ImmutableArray<_TrackedFileStamp> Stamps, byte[] SourceBytes)>();
            var errors1 = new List<AnsCompilationError>();
            int succeeded1 = 0;
            int failed1 = 0;

            foreach (var rawPath1 in relativePaths)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var normalizedPath1 = _normalizePath(rawPath1);

                if (_cache.TryGetValue(normalizedPath1, out var cached1) && _isCacheValid(cached1))
                {
                    succeeded1++;
                    continue;
                }

                var projectItem1 = engine1.FileSystem.GetItem(normalizedPath1, fileKind: null);
                if (!projectItem1.Exists)
                {
                    if (_precompiledViews.TryGetValue(normalizedPath1, out var rclDescriptor1))
                    {
                        _attachExpirationTokens(rclDescriptor1, normalizedPath1);
                        var rclStamp1 = projectItem1.PhysicalPath is not null
                            ? [new _TrackedFileStamp(projectItem1.PhysicalPath, DateTime.MinValue)]
                            : ImmutableArray<_TrackedFileStamp>.Empty;
                        _cache[normalizedPath1] = new _CachedViewEntry(rclDescriptor1, rclStamp1, isPrecompiled: true);
                        succeeded1++;
                    }
                    else
                    {
                        failed1++;
                        errors1.Add(new AnsCompilationError(normalizedPath1, 0, 0, "ERR", "View file not found."));
                    }
                    continue;
                }

                var stamps1 = _collectTrackedFiles(engine1, projectItem1);
                using var stream1 = projectItem1.Read();
                using var ms1 = new MemoryStream();
                await stream1.CopyToAsync(ms1, cancellationToken).ConfigureAwait(false);
                var bytes1 = ms1.ToArray();

                toCompile1.Add((normalizedPath1, projectItem1, stamps1, bytes1));
            }

            if (toCompile1.Count == 0)
                return (succeeded1, failed1, errors1);

            await Task.Run(() =>
            {
                var syntaxTrees1 = new List<SyntaxTree>(toCompile1.Count);
                var treeToItem1 = new Dictionary<SyntaxTree, (string NormalizedPath, RazorProjectItem Item, ImmutableArray<_TrackedFileStamp> Stamps, byte[] SourceBytes)>();
                var embeddedTexts1 = new List<EmbeddedText>(toCompile1.Count);

                foreach (var entry1 in toCompile1)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var codeDoc1 = engine1.Process(entry1.Item);
                    var csharpDoc1 = codeDoc1.GetCSharpDocument();

                    var razorErrors1 = csharpDoc1.Diagnostics
                        .Where(static x => x.Severity == RazorDiagnosticSeverity.Error)
                        .Select(x => new AnsCompilationError(
                            x.Span.FilePath ?? entry1.NormalizedPath,
                            x.Span.LineIndex + 1,
                            x.Span.CharacterIndex + 1,
                            x.Id,
                            x.GetMessage()))
                        .ToArray();

                    if (razorErrors1.Length > 0)
                    {
                        failed1++;
                        errors1.AddRange(razorErrors1);
                        continue;
                    }

                    var targetPath1 = entry1.Item.PhysicalPath ?? entry1.NormalizedPath;
                    var tree1 = CSharpSyntaxTree.ParseText(
                        csharpDoc1.GeneratedCode,
                        CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Latest),
                        path: $"{targetPath1}.g.cs",
                        encoding: Encoding.UTF8);

                    syntaxTrees1.Add(tree1);
                    treeToItem1[tree1] = entry1;

                    if (entry1.Item.PhysicalPath is not null)
                        embeddedTexts1.Add(EmbeddedText.FromBytes(
                            entry1.Item.PhysicalPath,
                            new ArraySegment<byte>(entry1.SourceBytes),
                            SourceHashAlgorithm.Sha256));
                }

                if (syntaxTrees1.Count == 0)
                    return;

                var compilationOptions1 = new CSharpCompilationOptions(
                    OutputKind.DynamicallyLinkedLibrary,
                    optimizationLevel: OptimizationLevel.Debug,
                    nullableContextOptions: NullableContextOptions.Enable);

                var compilation1 = CSharpCompilation.Create(
                    $"AnsViewsBatch_{Guid.NewGuid():N}",
                    syntaxTrees1,
                    _referenceProvider.GetBaseReferences(),
                    compilationOptions1);

                var brokenTrees1 = new HashSet<SyntaxTree>();
                foreach (var diag1 in compilation1.GetDiagnostics(cancellationToken))
                {
                    if (!diag1.IsWarningAsError && diag1.Severity != DiagnosticSeverity.Error)
                        continue;

                    if (diag1.Location.SourceTree is { } badTree1 && treeToItem1.TryGetValue(badTree1, out var badEntry1))
                    {
                        brokenTrees1.Add(badTree1);
                        var lineSpan1 = diag1.Location.GetMappedLineSpan();
                        errors1.Add(new AnsCompilationError(
                            string.IsNullOrEmpty(lineSpan1.Path) ? badEntry1.NormalizedPath : lineSpan1.Path,
                            lineSpan1.StartLinePosition.Line + 1,
                            lineSpan1.StartLinePosition.Character + 1,
                            diag1.Id,
                            diag1.GetMessage()));
                    }
                    else
                    {
                        errors1.Add(new AnsCompilationError(string.Empty, 0, 0, diag1.Id, diag1.GetMessage()));
                    }
                }

                if (brokenTrees1.Count > 0)
                {
                    failed1 += brokenTrees1.Count;
                    compilation1 = compilation1.RemoveSyntaxTrees(brokenTrees1);
                }

                if (compilation1.SyntaxTrees.IsEmpty)
                    return;

                var validEmbedded1 = embeddedTexts1
                    .Where(et => !brokenTrees1.Any(bt => string.Equals(bt.FilePath, $"{et.FilePath}.g.cs", StringComparison.OrdinalIgnoreCase)))
                    .ToArray();

                using var peStream1 = new MemoryStream();
                var emitResult1 = compilation1.Emit(
                    peStream1,
                    options: new EmitOptions(debugInformationFormat: DebugInformationFormat.Embedded),
                    embeddedTexts: validEmbedded1);

                if (!emitResult1.Success)
                {
                    foreach (var diag1 in emitResult1.Diagnostics.Where(static x => x.IsWarningAsError || x.Severity == DiagnosticSeverity.Error))
                    {
                        var lineSpan1 = diag1.Location.GetMappedLineSpan();
                        errors1.Add(new AnsCompilationError(
                            lineSpan1.Path ?? string.Empty,
                            lineSpan1.StartLinePosition.Line + 1,
                            lineSpan1.StartLinePosition.Character + 1,
                            diag1.Id,
                            diag1.GetMessage()));
                    }
                    failed1 += compilation1.SyntaxTrees.Length;
                    return;
                }

                peStream1.Position = 0;
                AssemblyLoadContext loadContext1;
                lock (_engineLock)
                {
                    loadContext1 = _viewsLoadContext
                        ?? throw new ObjectDisposedException(nameof(AnsRazorViewCompiler));
                }

                var batchAssembly1 = loadContext1.LoadFromStream(peStream1);
                var loader1 = new RazorCompiledItemLoader();
                var itemsByPath1 = loader1.LoadItems(batchAssembly1)
                    .ToDictionary(x => _normalizePath(x.Identifier), StringComparer.OrdinalIgnoreCase);

                foreach (var (tree1, entry1) in treeToItem1)
                {
                    if (brokenTrees1.Contains(tree1))
                        continue;

                    if (itemsByPath1.TryGetValue(entry1.NormalizedPath, out var compiledItem1))
                    {
                        var descriptor1 = new CompiledViewDescriptor(compiledItem1);
                        _attachExpirationTokens(descriptor1, entry1.NormalizedPath);
                        _cache[entry1.NormalizedPath] = new _CachedViewEntry(descriptor1, entry1.Stamps, isPrecompiled: false);
                        succeeded1++;
                    }
                    else
                    {
                        failed1++;
                        errors1.Add(new AnsCompilationError(entry1.NormalizedPath, 0, 0, "ERR", "Compiled Razor item was not found in batch assembly."));
                    }
                }

            }, cancellationToken).ConfigureAwait(false);

            return (succeeded1, failed1, errors1);
        }


        /// <summary>
        /// Собирает отсортированный список виртуальных путей ко всем компилируемым Razor-представлениям
        /// в каталогах <c>Views</c> и <c>Pages</c> приложения.
        /// </summary>
        /// <returns>Список виртуальных путей вида <c>"/Views/Home/Index.cshtml"</c>.</returns>
        public IReadOnlyList<string> CollectApplicationViewPaths()
        {
            var result1 = new List<string>();
            _scanViewsDirectory(_env.ContentRootPath, "Views", result1);
            _scanViewsDirectory(_env.ContentRootPath, "Pages", result1);
            result1.Sort(StringComparer.OrdinalIgnoreCase);
            return result1;
        }


        /// <summary>
        /// Проверяет наличие фрагментированных точечных сборок и, если с момента последней компиляции
        /// прошло не менее заданного интервала тишины, пересобирает все представления приложения в единую пакетную сборку.
        /// </summary>
        /// <param name="idleThreshold">Минимальный период отсутствия новых компиляций.</param>
        /// <param name="cancellationToken">Токен отмены операции.</param>
        /// <returns>
        /// Кортеж с признаком выполнения дефрагментации и сводкой пакетной пересборки.
        /// </returns>
        public async
            Task<(bool Executed, int SucceededCount, int FailedCount, IReadOnlyList<AnsCompilationError> Errors)>
            DefragmentAsync(
            TimeSpan idleThreshold,
            CancellationToken cancellationToken = default)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (Volatile.Read(ref _deltaCompiledCount) <= 0)
                return (false, 0, 0, []);

            var elapsedMs1 = Environment.TickCount64 - Volatile.Read(ref _lastCompileTicks);
            if (elapsedMs1 < (long)idleThreshold.TotalMilliseconds)
                return (false, 0, 0, []);

            ResetCache();

            var paths1 = CollectApplicationViewPaths();
            if (paths1.Count == 0)
                return (true, 0, 0, []);

            var (succeeded1, failed1, errors1) = await CompileBatchAsync(paths1, cancellationToken)
                .ConfigureAwait(false);

            return (true, succeeded1, failed1, errors1);
        }


        /* functions */


        /// <summary>
        /// Определяет, принадлежит ли указанная сборка текущему активному контексту скомпилированных представлений.
        /// </summary>
        /// <param name="assembly">Проверяемая сборка.</param>
        /// <returns><see langword="true"/>, если сборка активна; <see langword="false"/>, если контекст сборки уже помечен на выгрузку.</returns>
        public bool IsActiveAssembly(
            System.Reflection.Assembly assembly)
        {
            var ctx1 = AssemblyLoadContext.GetLoadContext(assembly);
            lock (_engineLock)
            {
                return ReferenceEquals(ctx1, _viewsLoadContext);
            }
        }


        /* privates */


        private static FrozenDictionary<string, CompiledViewDescriptor> _buildPrecompiledIndex(
            ApplicationPartManager partManager)
        {
            var feature1 = new ViewsFeature();
            partManager.PopulateFeature(feature1);

            var dict1 = new Dictionary<string, CompiledViewDescriptor>(StringComparer.OrdinalIgnoreCase);
            foreach (var descriptor1 in feature1.ViewDescriptors)
            {
                var normalizedPath1 = _normalizePath(descriptor1.RelativePath);
                dict1[normalizedPath1] = descriptor1;
            }

            return dict1.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
        }


        private void _loadPrecompiledViews()
        {
            foreach (var (normalizedPath1, descriptor1) in _precompiledViews)
            {
                var physicalPath1 = Path.Combine(
                    _env.ContentRootPath,
                    normalizedPath1.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));

                if (File.Exists(physicalPath1))
                    continue;

                _attachExpirationTokens(descriptor1, normalizedPath1);
                _cache[normalizedPath1] = new _CachedViewEntry(
                    descriptor1,
                    [new _TrackedFileStamp(physicalPath1, DateTime.MinValue)],
                    isPrecompiled: true);
            }
        }


        private async Task<_CachedViewEntry> _compileInternalAsync(
            string normalizedPath)
        {
            var engine1 = _getOrCreateProjectEngine();
            var projectItem1 = engine1.FileSystem.GetItem(normalizedPath, fileKind: null);

            if (!projectItem1.Exists)
            {
                if (_precompiledViews.TryGetValue(normalizedPath, out var rclDescriptor1))
                {
                    _attachExpirationTokens(rclDescriptor1, normalizedPath);
                    var rclStamp1 = projectItem1.PhysicalPath is not null
                        ? [new _TrackedFileStamp(projectItem1.PhysicalPath, DateTime.MinValue)]
                        : ImmutableArray<_TrackedFileStamp>.Empty;

                    return new _CachedViewEntry(rclDescriptor1, rclStamp1, isPrecompiled: true);
                }

                var missingDescriptor1 = new CompiledViewDescriptor
                {
                    RelativePath = normalizedPath
                };
                _attachExpirationTokens(missingDescriptor1, normalizedPath);
                var missingStamp1 = projectItem1.PhysicalPath is not null
                    ? [new _TrackedFileStamp(projectItem1.PhysicalPath, DateTime.MinValue)]
                    : ImmutableArray<_TrackedFileStamp>.Empty;

                return new _CachedViewEntry(missingDescriptor1, missingStamp1, isPrecompiled: false);
            }

            var trackedFiles1 = _collectTrackedFiles(engine1, projectItem1);

            byte[] sourceBytes1;
            string sourceCode1;
            using (var stream1 = projectItem1.Read())
            using (var memoryStream1 = new MemoryStream())
            {
                await stream1.CopyToAsync(memoryStream1).ConfigureAwait(false);
                sourceBytes1 = memoryStream1.ToArray();
                sourceCode1 = Encoding.UTF8.GetString(sourceBytes1);
            }

            var (emitResult1, generatedCode1, peStream1) = await Task.Run<(EmitResult, string, MemoryStream)>(() =>
            {
                var codeDocument1 = engine1.Process(projectItem1);
                var csharpDocument1 = codeDocument1.GetCSharpDocument();

                if (csharpDocument1.Diagnostics.Count > 0)
                {
                    var razorErrors1 = csharpDocument1.Diagnostics
                        .Where(static x => x.Severity == RazorDiagnosticSeverity.Error)
                        .Select(x => new AnsCompilationError(
                            x.Span.FilePath ?? normalizedPath,
                            x.Span.LineIndex + 1,
                            x.Span.CharacterIndex + 1,
                            x.Id,
                            x.GetMessage()))
                        .ToArray();

                    if (razorErrors1.Length > 0)
                    {
                        var razorEx1 = new AnsRazorCompilationException(
                            normalizedPath,
                            razorErrors1,
                            csharpDocument1.GeneratedCode,
                            sourceCode1);
                        _log.CompilationFailed(_logger, razorEx1.Message);
                        throw razorEx1;
                    }
                }

                var assemblyName1 = $"AnsView_{Guid.NewGuid():N}";
                var targetPath1 = projectItem1.PhysicalPath ?? normalizedPath;
                var syntaxTree1 = CSharpSyntaxTree.ParseText(
                    csharpDocument1.GeneratedCode,
                    CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Latest),
                    path: $"{targetPath1}.g.cs",
                    encoding: Encoding.UTF8);

                var compilationOptions1 = new CSharpCompilationOptions(
                    OutputKind.DynamicallyLinkedLibrary,
                    optimizationLevel: OptimizationLevel.Debug,
                    nullableContextOptions: NullableContextOptions.Enable);

                var compilation1 = CSharpCompilation.Create(
                    assemblyName1,
                    [syntaxTree1],
                    _referenceProvider.GetBaseReferences(),
                    compilationOptions1);

                var emitOptions1 = new EmitOptions(
                    debugInformationFormat: DebugInformationFormat.Embedded);

                var embeddedTexts1 = projectItem1.PhysicalPath is not null
                    ? new[]
                    {
                        EmbeddedText.FromBytes(
                            projectItem1.PhysicalPath,
                            new ArraySegment<byte>(sourceBytes1),
                            SourceHashAlgorithm.Sha256)
                    }
                    : null;

                var stream1 = new MemoryStream();
                var result1 = compilation1.Emit(
                    stream1,
                    options: emitOptions1,
                    embeddedTexts: embeddedTexts1);
                return (result1, csharpDocument1.GeneratedCode, stream1);

            }).ConfigureAwait(false);

            using (peStream1)
            {
                if (!emitResult1.Success)
                {
                    var csharpErrors1 = emitResult1.Diagnostics
                        .Where(static x => x.IsWarningAsError || x.Severity == DiagnosticSeverity.Error)
                        .Select(x =>
                        {
                            var lineSpan1 = x.Location.GetMappedLineSpan();
                            return new AnsCompilationError(
                                string.IsNullOrEmpty(lineSpan1.Path)
                                    ? normalizedPath
                                    : lineSpan1.Path,
                                lineSpan1.StartLinePosition.Line + 1,
                                lineSpan1.StartLinePosition.Character + 1,
                                x.Id,
                                x.GetMessage());
                        })
                        .ToArray();

                    var csharpEx1 = new AnsRazorCompilationException(
                        normalizedPath,
                        csharpErrors1,
                        generatedCode1,
                        sourceCode1);
                    _log.CompilationFailed(_logger, csharpEx1.Message);
                    throw csharpEx1;
                }

                peStream1.Position = 0;
                AssemblyLoadContext loadContext1;
                lock (_engineLock)
                {
                    loadContext1 = _viewsLoadContext
                        ?? throw new ObjectDisposedException(nameof(AnsRazorViewCompiler));
                }

                var compiledAssembly1 = loadContext1.LoadFromStream(peStream1);
                var loader1 = new RazorCompiledItemLoader();
                var compiledItem1 = loader1.LoadItems(compiledAssembly1) is [var firstItem1, ..]
                    ? firstItem1
                    : throw new InvalidOperationException(
                        $"Не удалось извлечь RazorCompiledItem для представления '{normalizedPath}'.");

                var descriptor1 = new CompiledViewDescriptor(compiledItem1);
                _log.ViewCompiled(_logger, normalizedPath);

                _attachExpirationTokens(descriptor1, normalizedPath);

                return new _CachedViewEntry(descriptor1, trackedFiles1, isPrecompiled: false);
            }
        }


        private void _attachExpirationTokens(
            CompiledViewDescriptor descriptor,
            string normalizedPath)
        {
            var tokens1 = descriptor.ExpirationTokens ??= new List<IChangeToken>();
            tokens1.Clear();
            tokens1.Add(new CancellationChangeToken(_resetTokenSource.Token));
            tokens1.Add(_env.ContentRootFileProvider.Watch(normalizedPath));

            var dir1 = Path.GetDirectoryName(normalizedPath)?.Replace('\\', '/');
            while (!string.IsNullOrEmpty(dir1))
            {
                var importPath1 = dir1 == "/"
                    ? "/_ViewImports.cshtml"
                    : $"{dir1}/_ViewImports.cshtml";
                var startPath1 = dir1 == "/"
                    ? "/_ViewStart.cshtml"
                    : $"{dir1}/_ViewStart.cshtml";

                tokens1.Add(_env.ContentRootFileProvider.Watch(importPath1));
                tokens1.Add(_env.ContentRootFileProvider.Watch(startPath1));

                if (dir1 == "/")
                    break;
                var lastSlash1 = dir1.LastIndexOf('/');
                dir1 = lastSlash1 <= 0 ? "/" : dir1[..lastSlash1];
            }
        }


        private RazorProjectEngine _getOrCreateProjectEngine()
        {
            var engine1 = _projectEngine;
            if (engine1 is not null)
                return engine1;

            lock (_engineLock)
            {
                engine1 = _projectEngine;
                if (engine1 is not null)
                    return engine1;

                var fileSystem1 = RazorProjectFileSystem.Create(_env.ContentRootPath);
                var configuration1 = RazorConfiguration.Create(
                    RazorLanguageVersion.Latest,
                    "MVC-3.0",
                    extensions: []);

                var references1 = _referenceProvider.GetBaseReferences();
                var additionalUsings1 = _buildAdditionalUsings();
                var tagHelperImports1 = _buildTagHelperImports();

                engine1 = RazorProjectEngine.Create(configuration1, fileSystem1, builder =>
                {
                    RazorExtensions.Register(builder);

                    builder.SetCSharpLanguageVersion(LanguageVersion.Latest);

                    builder.Features.Add(new _MetadataReferenceFeature(references1));
                    builder.Features.Add(new CompilationTagHelperFeature());
                    builder.Features.Add(new DefaultTagHelperDescriptorProvider());

                    builder.AddDefaultImports($"""
                    @using System
                    @using System.Collections.Generic
                    @using System.IO
                    @using System.Linq
                    @using System.Net.Http
                    @using System.Threading
                    @using System.Threading.Tasks
                    @using Microsoft.AspNetCore.Html
                    @using Microsoft.AspNetCore.Http
                    @using Microsoft.AspNetCore.Mvc
                    @using Microsoft.AspNetCore.Mvc.Rendering
                    @using Microsoft.AspNetCore.Mvc.ViewFeatures
                    @using Ans.Net10.Common
                    @using Ans.Net10.Web
                    {additionalUsings1}
                    @inject Microsoft.AspNetCore.Mvc.Rendering.IHtmlHelper<TModel> Html
                    @inject Microsoft.AspNetCore.Mvc.IUrlHelper Url
                    @inject Microsoft.AspNetCore.Mvc.ViewFeatures.IModelExpressionProvider ModelExpressionProvider
                    @addTagHelper *, Microsoft.AspNetCore.Mvc.TagHelpers
                    {tagHelperImports1}
                    """);
                });

                _projectEngine = engine1;
                return engine1;
            }
        }


        private string _buildAdditionalUsings()
        {
            var usings1 = _options.DynamicCompilation?.AdditionalUsings;
            if (usings1 is not { Length: > 0 })
                return string.Empty;

            var sb1 = new StringBuilder();
            var added1 = new HashSet<string>(StringComparer.Ordinal);

            foreach (var item1 in usings1)
            {
                if (string.IsNullOrWhiteSpace(item1))
                    continue;

                var clean1 = item1.Trim();
                if (clean1.StartsWith("@using ", StringComparison.Ordinal))
                    clean1 = clean1[7..].Trim();
                else if (clean1.StartsWith("using ", StringComparison.Ordinal))
                    clean1 = clean1[6..].Trim();
                clean1 = clean1.TrimEnd(';');

                if (clean1.Length > 0 && added1.Add(clean1))
                    sb1.AppendLine($"@using {clean1}");
            }

            return sb1.ToString();
        }


        private string _buildTagHelperImports()
        {
            var sb1 = new StringBuilder();
            var added1 = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var part1 in _partManager.ApplicationParts)
            {
                var name1 = part1.Name;
                if (string.IsNullOrWhiteSpace(name1)
                    || name1.StartsWith("System.", StringComparison.OrdinalIgnoreCase)
                    || name1.StartsWith("Microsoft.", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (added1.Add(name1))
                    sb1.AppendLine($"@addTagHelper *, {name1}");
            }

            return sb1.ToString();
        }


        private static bool _isCacheValid(
            _CachedViewEntry entry)
        {
            if (entry.IsPrecompiled || entry.Descriptor.Item is null)
            {
                foreach (var file1 in entry.TrackedFiles)
                    if (File.Exists(file1.PhysicalPath))
                        return false;
                return true;
            }

            foreach (var file1 in entry.TrackedFiles)
            {
                if (!File.Exists(file1.PhysicalPath))
                    return false;
                if (File.GetLastWriteTimeUtc(file1.PhysicalPath) != file1.LastWriteUtc)
                    return false;
            }

            return true;
        }


        private static ImmutableArray<_TrackedFileStamp> _collectTrackedFiles(
            RazorProjectEngine engine,
            RazorProjectItem mainItem)
        {
            var stamps1 = new List<_TrackedFileStamp>();

            if (mainItem.PhysicalPath is not null
                && File.Exists(mainItem.PhysicalPath))
                stamps1.Add(new _TrackedFileStamp(
                    mainItem.PhysicalPath,
                    File.GetLastWriteTimeUtc(mainItem.PhysicalPath)));

            foreach (var importItem1 in engine.FileSystem.FindHierarchicalItems(mainItem.FilePath, "_ViewImports.cshtml"))
                if (importItem1.Exists
                    && importItem1.PhysicalPath is not null
                    && File.Exists(importItem1.PhysicalPath))
                    stamps1.Add(new _TrackedFileStamp(
                        importItem1.PhysicalPath,
                        File.GetLastWriteTimeUtc(importItem1.PhysicalPath)));

            return [.. stamps1];
        }


        private static string _normalizePath(
            string path)
        {
            var clean1 = path.Replace('\\', '/');
            return clean1.StartsWith('/')
                ? clean1
                : $"/{clean1}";
        }


        private void _clearMvcReflectionCaches()
        {
            var pageFactoryProvider1 = _services.GetService(typeof(Microsoft.AspNetCore.Mvc.Razor.IRazorPageFactoryProvider));
            if (pageFactoryProvider1 is not null)
            {
                var cacheField1 = pageFactoryProvider1.GetType().GetField(
                    "_cache",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                if (cacheField1?.GetValue(pageFactoryProvider1) is System.Collections.IDictionary dict1)
                    dict1.Clear();
            }

            var metadataProvider1 = _services.GetService(typeof(Microsoft.AspNetCore.Mvc.ModelBinding.IModelMetadataProvider));
            if (metadataProvider1 is not null)
            {
                var cacheField2 = metadataProvider1.GetType().GetField(
                    "_cache",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                if (cacheField2?.GetValue(metadataProvider1) is System.Collections.IDictionary dict2)
                    dict2.Clear();
            }
        }


        private static void _scanViewsDirectory(
            string contentRootPath,
            string folderName,
            List<string> targetList)
        {
            var fullDir1 = Path.Combine(contentRootPath, folderName);
            if (!Directory.Exists(fullDir1))
                return;

            foreach (var file1 in Directory.EnumerateFiles(fullDir1, "*.cshtml", SearchOption.AllDirectories))
            {
                var name1 = Path.GetFileName(file1);
                if (name1.StartsWith('_') || name1.Contains('~'))
                    continue;

                var relPath1 = Path.GetRelativePath(contentRootPath, file1).Replace('\\', '/');
                targetList.Add($"/{relPath1}");
            }
        }


        /* privates classes */


        private sealed record _TrackedFileStamp(
            string PhysicalPath,
            DateTime LastWriteUtc);


        private sealed class _CachedViewEntry(
            CompiledViewDescriptor descriptor,
            ImmutableArray<_TrackedFileStamp> trackedFiles,
            bool isPrecompiled)
        {
            public CompiledViewDescriptor Descriptor { get; } = descriptor;
            public ImmutableArray<_TrackedFileStamp> TrackedFiles { get; } = trackedFiles;
            public bool IsPrecompiled { get; } = isPrecompiled;
        }


        private sealed class _MetadataReferenceFeature(
            IReadOnlyList<MetadataReference> references)
            : IMetadataReferenceFeature
        {
            public RazorEngine Engine { get; set; } = default!;
            public IReadOnlyList<MetadataReference> References { get; } = references;
        }


        /* logs */


        private static partial class _log
        {
            [LoggerMessage(
                Level = LogLevel.Debug,
                Message = "Razor view '{ViewPath}' compiled at runtime.")]
            public static partial void ViewCompiled(
                ILogger logger, string viewPath);

            [LoggerMessage(
                Level = LogLevel.Error,
                Message = "{Details}")]
            public static partial void CompilationFailed(
                ILogger logger, string details);

            [LoggerMessage(
                Level = LogLevel.Information,
                Message = "Compiled Razor views cache has been reset.")]
            public static partial void CacheReset(
                ILogger logger);
        }

    }

}
