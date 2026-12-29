// rev 2026-12-29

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
    /// и общих моделей (<c>Views/_Code/*.cs</c>) на базе <see cref="RazorProjectEngine"/> и Roslyn (<see cref="CSharpCompilation"/>).
    /// </summary>
    public sealed partial class AnsRazorViewCompiler
        : IViewCompiler,
        IDisposable
    {

        private const int _MAX_BATCH_SOURCE_BYTES = 2 * 1024 * 1024;
        private const int _MAX_BATCH_VIEWS_COUNT = 200;

        private static readonly EmitOptions _emitOptions = new(
            debugInformationFormat: DebugInformationFormat.Embedded);

        private static readonly CSharpParseOptions _parseOptions = CSharpParseOptions.Default
            .WithLanguageVersion(LanguageVersion.CSharp14);

        private readonly CSharpCompilationOptions _compilationOptions;
        private readonly IWebHostEnvironment _env;
        private readonly LibWebOptions _options;
        private readonly AnsMetadataReferenceProvider _referenceProvider;
        private readonly ApplicationPartManager _partManager;
        private readonly IServiceProvider _services;
        private readonly ILogger<AnsRazorViewCompiler> _logger;

        private readonly ConcurrentDictionary<string, _CachedViewEntry> _cache = new(StringComparer.OrdinalIgnoreCase);
        private readonly ConcurrentDictionary<string, SemaphoreSlim> _compileLocks = new(StringComparer.OrdinalIgnoreCase);
        private readonly SemaphoreSlim _codeCompileLock = new(1, 1);
        private readonly SemaphoreSlim _batchLock = new(1, 1);
        private readonly Lock _engineLock = new();
        private readonly FrozenDictionary<string, CompiledViewDescriptor> _precompiledViews;
        private readonly IDisposable? _codeWatcherRegistration;

        private RazorProjectEngine? _projectEngine;
        private AssemblyLoadContext? _viewsLoadContext;
        private CancellationTokenSource _resetTokenSource = new();
        private _CompiledCodeState? _codeState;
        private int _deltaCompiledCount;
        private int _backgroundDefragmentScheduled;
        private long _lastCompileTicks;
        private long _lastCodeCheckTicks;
        private bool _disposed;


        /* ctor */


        /// <summary>
        /// Инициализирует новый экземпляр класса <see cref="AnsRazorViewCompiler"/>.
        /// </summary>
        /// <param name="env">Среда выполнения веб-приложения.</param>
        /// <param name="options">Конфигурация веб-библиотеки.</param>
        /// <param name="referenceProvider">Провайдер базовых ссылок на метаданные сборок Roslyn.</param>
        /// <param name="partManager">Менеджер прикладных частей MVC (для индексации предкомпилированных представлений и TagHelper).</param>
        /// <param name="services">Провайдер служб приложения.</param>
        /// <param name="logger">Экземпляр логгера.</param>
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

            _compilationOptions = new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                optimizationLevel: _options.UseDeveloperMode
                    ? OptimizationLevel.Debug
                    : OptimizationLevel.Release,
                nullableContextOptions: NullableContextOptions.Enable);

            _viewsLoadContext = new AssemblyLoadContext($"AnsViews_{Guid.NewGuid():N}", isCollectible: true);
            _precompiledViews = _buildPrecompiledIndex(_partManager);
            _loadPrecompiledViews();
            _codeWatcherRegistration = ChangeToken.OnChange(
                () => _env.ContentRootFileProvider.Watch("/Views/_Code/**/*.cs"),
                () => Volatile.Write(ref _lastCodeCheckTicks, 0));
        }


        /* readonly properties */


        /// <summary>
        /// Возвращает количество точечных компиляций представлений, накопленных с момента последней пакетной сборки или сброса кэша.
        /// </summary>
        public int DeltaCompiledCount
            => Volatile.Read(ref _deltaCompiledCount);


        /* methods */


        /// <summary>
        /// Асинхронно компилирует или извлекает из кэша дескриптор Razor-представления по его виртуальному пути.
        /// </summary>
        /// <param name="relativePath">Виртуальный путь к представлению (например, <c>"/Views/Home/Index.cshtml"</c>).</param>
        /// <returns>Скомпилированный дескриптор представления <see cref="CompiledViewDescriptor"/>.</returns>
        public async Task<CompiledViewDescriptor> CompileAsync(
            string relativePath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);
            ObjectDisposedException.ThrowIf(_disposed, this);

            var normalizedPath1 = _normalizePath(relativePath);
            _ensureCodeUpToDate();

            if (_cache.TryGetValue(normalizedPath1, out var cached1) && _isCacheValid(cached1))
                return cached1.Descriptor;

            var pathLock1 = _compileLocks.GetOrAdd(normalizedPath1, static _ => new SemaphoreSlim(1, 1));
            await pathLock1.WaitAsync().ConfigureAwait(false);
            try
            {
                if (_cache.TryGetValue(normalizedPath1, out cached1) && cached1 is not null && _isCacheValid(cached1))
                    return cached1.Descriptor;

                var resetToken1 = _getCurrentResetToken();
                var entry1 = await _compileInternalAsync(normalizedPath1).ConfigureAwait(false);

                if (!resetToken1.IsCancellationRequested)
                    _cache[normalizedPath1] = entry1;

                if (!entry1.IsPrecompiled)
                {
                    Volatile.Write(ref _lastCompileTicks, Environment.TickCount64);
                    var threshold1 = _options.DynamicCompilation?.AutoResetThreshold ?? 100;
                    var currentCount1 = Interlocked.Increment(ref _deltaCompiledCount);
                    if (threshold1 > 0 && currentCount1 >= threshold1)
                        _scheduleBackgroundDefragment();
                }

                return entry1.Descriptor;
            }
            finally
            {
                pathLock1.Release();
            }
        }


        /// <summary>
        /// Принудительно очищает кэш скомпилированных представлений, моделей и выгружает динамический контекст сборок.
        /// </summary>
        public void ResetCache()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            CancellationTokenSource oldCts1;
            AssemblyLoadContext? oldContext1;

            lock (_engineLock)
            {
                if (_disposed)
                    return;

                _cache.Clear();
                _compileLocks.Clear();
                _codeState = null;
                Volatile.Write(ref _lastCodeCheckTicks, 0);
                Interlocked.Exchange(ref _deltaCompiledCount, 0);
                _loadPrecompiledViews();

                oldCts1 = _resetTokenSource;
                _resetTokenSource = new CancellationTokenSource();

                oldContext1 = _viewsLoadContext;
                _viewsLoadContext = new AssemblyLoadContext($"AnsViews_{Guid.NewGuid():N}", isCollectible: true);
            }

            _unloadAndClearContext(oldCts1, oldContext1);
            _log.CacheReset(_logger);
        }


        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
                return;

            CancellationTokenSource oldCts1;
            AssemblyLoadContext? oldContext1;

            lock (_engineLock)
            {
                if (_disposed)
                    return;

                _disposed = true;
                oldCts1 = _resetTokenSource;
                oldContext1 = _viewsLoadContext;
                _viewsLoadContext = null;
            }

            _codeWatcherRegistration?.Dispose();
            _cache.Clear();

            foreach (var semaphore1 in _compileLocks.Values)
                semaphore1.Dispose();
            _compileLocks.Clear();
            _codeCompileLock.Dispose();
            _batchLock.Dispose();

            oldCts1.Dispose();
            oldContext1?.Unload();
        }


        /// <summary>
        /// Выполняет пакетную компиляцию набора Razor-представлений в единую общую сборку.
        /// </summary>
        /// <param name="relativePaths">Коллекция виртуальных путей к компилируемым представлениям.</param>
        /// <param name="cancellationToken">Токен отмены операции.</param>
        /// <returns>Кортеж с количеством успешно скомпилированных файлов, количеством ошибок и списком диагностик.</returns>
        public async
            Task<(int SucceededCount, int FailedCount, IReadOnlyList<AnsCompilationError> Errors)>
            CompileBatchAsync(
                IEnumerable<string> relativePaths,
                CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(relativePaths);
            ObjectDisposedException.ThrowIf(_disposed, this);

            await _batchLock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                var resetToken1 = _getCurrentResetToken();
                using var linkedCts1 = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, resetToken1);
                var ct1 = linkedCts1.Token;

                _ensureCodeUpToDate();
                var codeState1 = await _getOrCompileViewCodeAsync(ct1).ConfigureAwait(false);
                if (codeState1 is { Errors.Count: > 0 })
                    return (0, codeState1.Errors.Count, codeState1.Errors);

                var targetContext1 = _getCurrentLoadContext();
                return await _compileBatchCoreAsync(
                    relativePaths,
                    targetContext1,
                    codeState1,
                    skipValidCache: true,
                    targetCache: _cache,
                    resetToken: resetToken1,
                    cancellationToken: ct1).ConfigureAwait(false);
            }
            finally
            {
                _batchLock.Release();
            }
        }


        /// <summary>
        /// Собирает отсортированный список виртуальных путей ко всем компилируемым Razor-представлениям
        /// в каталогах <c>Views</c> и <c>Pages</c> приложения.
        /// </summary>
        /// <returns>Отсортированный список виртуальных путей.</returns>
        public IReadOnlyList<string> CollectApplicationViewPaths()
        {
            var result1 = new List<string>();
            _scanViewsDirectory(_env.ContentRootPath, "Views", result1);
            _scanViewsDirectory(_env.ContentRootPath, "Pages", result1);
            result1.Sort(StringComparer.OrdinalIgnoreCase);
            return result1;
        }


        /// <summary>
        /// Проверяет наличие фрагментированных точечных сборок и пересобирает все представления приложения в единую пакетную сборку в простое.
        /// </summary>
        /// <param name="idleThreshold">Минимальная длительность простоя с момента последней точечной компиляции.</param>
        /// <param name="cancellationToken">Токен отмены операции.</param>
        /// <returns>Кортеж с признаком запуска дефрагментации, числом успешных/ошибочных представлений и списком ошибок.</returns>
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

            var (succeeded1, failed1, errors1) = await _rebuildBatchIntoNewContextAsync(cancellationToken)
                .ConfigureAwait(false);

            return (true, succeeded1, failed1, errors1);
        }


        /// <summary>
        /// Выполняет горячую пакетную пересборку всех Razor-представлений приложения в новый контекст сборок
        /// с атомарной подменой кэша и выгрузкой устаревшего контекста.
        /// </summary>
        /// <param name="cancellationToken">Токен отмены операции.</param>
        /// <returns>Кортеж с количеством успешно скомпилированных файлов, количеством ошибок и списком диагностик.</returns>
        public
            Task<(int SucceededCount, int FailedCount, IReadOnlyList<AnsCompilationError> Errors)>
            RebuildBatchAsync(
                CancellationToken cancellationToken = default)
        {
            return _rebuildBatchIntoNewContextAsync(cancellationToken);
        }


        /* functions */


        /// <summary>
        /// Определяет, принадлежит ли указанная сборка текущему активному контексту скомпилированных представлений.
        /// </summary>
        /// <param name="assembly">Проверяемая сборка.</param>
        /// <returns><see langword="true"/>, если сборка загружена в актуальный контекст компилятора; иначе — <see langword="false"/>.</returns>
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


        private async
            Task<(int SucceededCount, int FailedCount, IReadOnlyList<AnsCompilationError> Errors)>
            _rebuildBatchIntoNewContextAsync(
                CancellationToken cancellationToken)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            await _batchLock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                ObjectDisposedException.ThrowIf(_disposed, this);

                var paths1 = CollectApplicationViewPaths();
                var newContext1 = new AssemblyLoadContext($"AnsViews_{Guid.NewGuid():N}", isCollectible: true);
                var newCache1 = new ConcurrentDictionary<string, _CachedViewEntry>(StringComparer.OrdinalIgnoreCase);

                try
                {
                    _ensureCodeUpToDate();
                    var codeState1 = await _compileViewCodeToContextAsync(newContext1, cancellationToken)
                        .ConfigureAwait(false);
                    if (codeState1 is { Errors.Count: > 0 })
                    {
                        newContext1.Unload();
                        return (0, codeState1.Errors.Count, codeState1.Errors);
                    }

                    _loadPrecompiledViewsTo(newCache1);

                    int succeeded1 = 0;
                    int failed1 = 0;
                    IReadOnlyList<AnsCompilationError> errors1 = [];

                    if (paths1.Count > 0)
                    {
                        (succeeded1, failed1, errors1) = await _compileBatchCoreAsync(
                            paths1,
                            newContext1,
                            codeState1,
                            skipValidCache: false,
                            targetCache: newCache1,
                            resetToken: CancellationToken.None,
                            cancellationToken: cancellationToken).ConfigureAwait(false);
                    }

                    CancellationTokenSource oldCts1;
                    AssemblyLoadContext? oldContext1;

                    lock (_engineLock)
                    {
                        if (_disposed)
                        {
                            newContext1.Unload();
                            return (0, 0, []);
                        }

                        _cache.Clear();
                        foreach (var kv1 in newCache1)
                            _cache[kv1.Key] = kv1.Value;

                        _codeState = codeState1;
                        Volatile.Write(ref _lastCodeCheckTicks, Environment.TickCount64);
                        Interlocked.Exchange(ref _deltaCompiledCount, 0);

                        oldCts1 = _resetTokenSource;
                        _resetTokenSource = new CancellationTokenSource();

                        oldContext1 = _viewsLoadContext;
                        _viewsLoadContext = newContext1;
                    }

                    _unloadAndClearContext(oldCts1, oldContext1);
                    return (succeeded1, failed1, errors1);
                }
                catch
                {
                    newContext1.Unload();
                    throw;
                }
            }
            finally
            {
                _batchLock.Release();
            }
        }


        private async
            Task<(int SucceededCount, int FailedCount, IReadOnlyList<AnsCompilationError> Errors)>
            _compileBatchCoreAsync(
                IEnumerable<string> relativePaths,
                AssemblyLoadContext targetContext,
                _CompiledCodeState codeState,
                bool skipValidCache,
                ConcurrentDictionary<string, _CachedViewEntry> targetCache,
                CancellationToken resetToken,
                CancellationToken cancellationToken)
        {
            var engine1 = _getOrCreateProjectEngine();
            var toCompile1 = new List<_BatchSourceItem>();
            var errors1 = new List<AnsCompilationError>();
            int succeeded1 = 0;
            int failed1 = 0;

            foreach (var rawPath1 in relativePaths)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var normalizedPath1 = _normalizePath(rawPath1);

                if (skipValidCache
                    && targetCache.TryGetValue(normalizedPath1, out var cached1)
                    && _isCacheValid(cached1))
                {
                    succeeded1++;
                    continue;
                }

                var projectItem1 = engine1.FileSystem.GetItem(normalizedPath1, fileKind: null);
                if (!projectItem1.Exists)
                {
                    if (_tryCreatePrecompiledEntry(normalizedPath1, projectItem1.PhysicalPath, out var precompiledEntry1))
                    {
                        targetCache[normalizedPath1] = precompiledEntry1;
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
                var bytes1 = await _readProjectItemBytesAsync(projectItem1, cancellationToken).ConfigureAwait(false);
                toCompile1.Add(new _BatchSourceItem(normalizedPath1, projectItem1, stamps1, bytes1));
            }

            if (toCompile1.Count == 0)
                return (succeeded1, failed1, errors1);

            var batches1 = _splitIntoBatches(toCompile1);

            await Task.Run(() =>
            {
                foreach (var batch1 in batches1)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var (batchSucceeded1, batchFailed1) = _emitSingleBatch(
                        engine1,
                        batch1,
                        targetContext,
                        codeState,
                        targetCache,
                        errors1,
                        resetToken,
                        cancellationToken);
                    succeeded1 += batchSucceeded1;
                    failed1 += batchFailed1;
                }
            }, cancellationToken).ConfigureAwait(false);

            return (succeeded1, failed1, errors1);
        }


        private void _unloadAndClearContext(
            CancellationTokenSource oldCts,
            AssemblyLoadContext? oldContext)
        {
            oldCts.Cancel();
            oldCts.Dispose();

            _clearMvcReflectionCaches();

            if (oldContext is not null)
            {
                foreach (var asm1 in oldContext.Assemblies)
                    System.ComponentModel.TypeDescriptor.Refresh(asm1);
                oldContext.Unload();
            }

            GC.Collect(GC.MaxGeneration, GCCollectionMode.Optimized, blocking: false);
        }


        private void _scheduleBackgroundDefragment()
        {
            if (Interlocked.CompareExchange(ref _backgroundDefragmentScheduled, 1, 0) != 0)
                return;

            _ = Task.Run(async () =>
            {
                try
                {
                    if (!_disposed)
                        await _rebuildBatchIntoNewContextAsync(CancellationToken.None).ConfigureAwait(false);
                }
                catch (ObjectDisposedException)
                {
                }
                catch (OperationCanceledException)
                {
                }
                finally
                {
                    Interlocked.Exchange(ref _backgroundDefragmentScheduled, 0);
                }
            });
        }


        private void _ensureCodeUpToDate()
        {
            var now1 = Environment.TickCount64;
            var lastCheck1 = Volatile.Read(ref _lastCodeCheckTicks);
            if (lastCheck1 != 0 && now1 - lastCheck1 < 500)
                return;

            Volatile.Write(ref _lastCodeCheckTicks, now1);

            _CompiledCodeState? current1;
            lock (_engineLock)
            {
                current1 = _codeState;
            }

            if (current1 is not null && !_isCodeStateValid(current1))
                ResetCache();
        }


        private void _loadPrecompiledViews()
        {
            _loadPrecompiledViewsTo(_cache);
        }


        private void _loadPrecompiledViewsTo(
            ConcurrentDictionary<string, _CachedViewEntry> targetCache)
        {
            foreach (var (normalizedPath1, template1) in _precompiledViews)
            {
                var physicalPath1 = Path.Combine(
                    _env.ContentRootPath,
                    normalizedPath1.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));

                if (File.Exists(physicalPath1))
                    continue;

                var descriptor1 = _clonePrecompiledDescriptor(template1, normalizedPath1);
                _attachExpirationTokens(descriptor1, normalizedPath1);
                targetCache[normalizedPath1] = new _CachedViewEntry(
                    descriptor1,
                    [new _TrackedFileStamp(physicalPath1, DateTime.MinValue)],
                    isPrecompiled: true);
            }
        }


        private bool _tryCreatePrecompiledEntry(
            string normalizedPath,
            string? physicalPath,
            out _CachedViewEntry entry)
        {
            if (_precompiledViews.TryGetValue(normalizedPath, out var rclTemplate1))
            {
                var descriptor1 = _clonePrecompiledDescriptor(rclTemplate1, normalizedPath);
                _attachExpirationTokens(descriptor1, normalizedPath);
                entry = new _CachedViewEntry(descriptor1, _makeMissingStamp(physicalPath), isPrecompiled: true);
                return true;
            }
            entry = null!;
            return false;
        }


        private CancellationToken _getCurrentResetToken()
        {
            lock (_engineLock)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                return _resetTokenSource.Token;
            }
        }


        private AssemblyLoadContext _getCurrentLoadContext()
        {
            lock (_engineLock)
            {
                return _viewsLoadContext
                    ?? throw new ObjectDisposedException(nameof(AnsRazorViewCompiler));
            }
        }


        private void _attachExpirationTokens(
            CompiledViewDescriptor descriptor,
            string normalizedPath)
        {
            var tokens1 = new List<IChangeToken>
            {
                new CancellationChangeToken(_getCurrentResetToken()),
                _env.ContentRootFileProvider.Watch(normalizedPath),
                _env.ContentRootFileProvider.Watch("/Views/_Code/**/*.cs")
            };

            var dir1 = Path.GetDirectoryName(normalizedPath)?.Replace('\\', '/');
            while (!string.IsNullOrEmpty(dir1))
            {
                var prefix1 = dir1 == "/" ? string.Empty : dir1;
                tokens1.Add(_env.ContentRootFileProvider.Watch($"{prefix1}/_ViewImports.cshtml"));
                tokens1.Add(_env.ContentRootFileProvider.Watch($"{prefix1}/_ViewStart.cshtml"));

                if (dir1 == "/")
                    break;
                var lastSlash1 = dir1.LastIndexOf('/');
                dir1 = lastSlash1 <= 0 ? "/" : dir1[..lastSlash1];
            }

            descriptor.ExpirationTokens = tokens1;
        }


        private void _clearMvcReflectionCaches()
        {
            try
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

                var viewEngine1 = _services.GetService(typeof(Microsoft.AspNetCore.Mvc.Razor.IRazorViewEngine));
                if (viewEngine1 is not null)
                {
                    var lookupField1 = viewEngine1.GetType().GetField(
                        "_pageLookupCache",
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                    var lookupCache1 = lookupField1?.GetValue(viewEngine1);
                    if (lookupCache1 is System.Collections.IDictionary dict2)
                        dict2.Clear();
                    else if (lookupCache1 is Microsoft.Extensions.Caching.Memory.MemoryCache memCache1)
                        memCache1.Compact(1.0);
                }

                var metadataProvider1 = _services.GetService(typeof(Microsoft.AspNetCore.Mvc.ModelBinding.IModelMetadataProvider));
                if (metadataProvider1 is not null)
                {
                    var cacheField2 = metadataProvider1.GetType().GetField(
                        "_cache",
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                    if (cacheField2?.GetValue(metadataProvider1) is System.Collections.IDictionary dict3)
                        dict3.Clear();
                }
            }
            catch (Exception ex1)
            {
                _log.ReflectionCacheClearFailed(_logger, ex1.Message);
            }
        }


        private static CompiledViewDescriptor _clonePrecompiledDescriptor(
            CompiledViewDescriptor template,
            string normalizedPath)
        {
            return template.Item is not null
                ? new CompiledViewDescriptor(template.Item)
                : new CompiledViewDescriptor { RelativePath = normalizedPath };
        }


        private async Task<_CachedViewEntry> _compileInternalAsync(
            string normalizedPath)
        {
            var engine1 = _getOrCreateProjectEngine();
            var projectItem1 = engine1.FileSystem.GetItem(normalizedPath, fileKind: null);

            if (!projectItem1.Exists)
            {
                if (_tryCreatePrecompiledEntry(normalizedPath, projectItem1.PhysicalPath, out var precompiledEntry1))
                    return precompiledEntry1;

                var missingDescriptor1 = new CompiledViewDescriptor { RelativePath = normalizedPath };
                _attachExpirationTokens(missingDescriptor1, normalizedPath);
                return new _CachedViewEntry(missingDescriptor1, _makeMissingStamp(projectItem1.PhysicalPath), isPrecompiled: false);
            }

            var codeState1 = await _getOrCompileViewCodeAsync(CancellationToken.None).ConfigureAwait(false);
            var trackedFiles1 = _collectTrackedFiles(engine1, projectItem1);
            var sourceBytes1 = await _readProjectItemBytesAsync(projectItem1, CancellationToken.None).ConfigureAwait(false);
            var sourceCode1 = Encoding.UTF8.GetString(sourceBytes1);

            if (codeState1 is { Errors.Count: > 0 })
            {
                var codeEx1 = new AnsRazorCompilationException(normalizedPath, codeState1.Errors, string.Empty, sourceCode1);
                _log.CompilationFailed(_logger, codeEx1.Message);
                throw codeEx1;
            }

            var (emitResult1, generatedCode1, peStream1) = await Task.Run<(EmitResult, string, MemoryStream)>(() =>
            {
                var csharpDocument1 = engine1.Process(projectItem1).GetCSharpDocument();
                var razorErrors1 = _extractRazorErrors(csharpDocument1, normalizedPath);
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

                var targetPath1 = projectItem1.PhysicalPath ?? normalizedPath;
                var syntaxTree1 = CSharpSyntaxTree.ParseText(
                    csharpDocument1.GeneratedCode,
                    _parseOptions,
                    path: $"{targetPath1}.g.cs",
                    encoding: Encoding.UTF8);

                var compilation1 = CSharpCompilation.Create(
                    $"AnsView_{Guid.NewGuid():N}",
                    [syntaxTree1],
                    _getAllReferences(codeState1),
                    _compilationOptions);

                var embeddedTexts1 = projectItem1.PhysicalPath is not null
                    ? new[] { EmbeddedText.FromBytes(projectItem1.PhysicalPath, new ArraySegment<byte>(sourceBytes1), SourceHashAlgorithm.Sha256) }
                    : null;

                var stream1 = new MemoryStream();
                try
                {
                    var result1 = compilation1.Emit(stream1, options: _emitOptions, embeddedTexts: embeddedTexts1);
                    return (result1, csharpDocument1.GeneratedCode, stream1);
                }
                catch
                {
                    stream1.Dispose();
                    throw;
                }

            }).ConfigureAwait(false);

            using (peStream1)
            {
                if (!emitResult1.Success)
                {
                    var csharpErrors1 = _extractCSharpErrors(emitResult1.Diagnostics, normalizedPath);
                    var csharpEx1 = new AnsRazorCompilationException(normalizedPath, csharpErrors1, generatedCode1, sourceCode1);
                    _log.CompilationFailed(_logger, csharpEx1.Message);
                    throw csharpEx1;
                }

                var compiledAssembly1 = _loadAssemblyFromStream(peStream1);
                var compiledItem1 = new RazorCompiledItemLoader().LoadItems(compiledAssembly1) is [var firstItem1, ..]
                    ? firstItem1
                    : throw new InvalidOperationException(
                        $"Compiled Razor item was not found for view '{normalizedPath}'.");

                var descriptor1 = new CompiledViewDescriptor(compiledItem1);
                _log.ViewCompiled(_logger, normalizedPath);
                _attachExpirationTokens(descriptor1, normalizedPath);

                return new _CachedViewEntry(descriptor1, trackedFiles1, isPrecompiled: false);
            }
        }


        private async ValueTask<_CompiledCodeState> _getOrCompileViewCodeAsync(
            CancellationToken cancellationToken)
        {
            lock (_engineLock)
            {
                if (_codeState is not null && _isCodeStateValid(_codeState))
                    return _codeState;
            }

            await _codeCompileLock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                lock (_engineLock)
                {
                    if (_codeState is not null && _isCodeStateValid(_codeState))
                        return _codeState;
                }

                var targetContext1 = _getCurrentLoadContext();
                var state1 = await _compileViewCodeToContextAsync(targetContext1, cancellationToken)
                    .ConfigureAwait(false);

                lock (_engineLock)
                {
                    _codeState = state1;
                }
                return state1;
            }
            finally
            {
                _codeCompileLock.Release();
            }
        }


        private async Task<_CompiledCodeState> _compileViewCodeToContextAsync(
            AssemblyLoadContext targetContext,
            CancellationToken cancellationToken)
        {
            var codeDir1 = Path.Combine(_env.ContentRootPath, "Views", "_Code");
            if (!Directory.Exists(codeDir1))
                return new _CompiledCodeState(null, [], [], codeDirExists: false);

            var csFiles1 = _enumerateCodeFiles(codeDir1);
            if (csFiles1.Length == 0)
                return new _CompiledCodeState(null, [], [], codeDirExists: true);

            var stamps1 = new List<_TrackedFileStamp>(csFiles1.Length);
            var trees1 = new List<SyntaxTree>(csFiles1.Length);
            var embedded1 = new List<EmbeddedText>(csFiles1.Length);

            foreach (var file1 in csFiles1)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var bytes1 = await File.ReadAllBytesAsync(file1, cancellationToken).ConfigureAwait(false);
                stamps1.Add(new _TrackedFileStamp(file1, File.GetLastWriteTimeUtc(file1)));
                trees1.Add(CSharpSyntaxTree.ParseText(
                    Encoding.UTF8.GetString(bytes1),
                    _parseOptions,
                    path: file1,
                    encoding: Encoding.UTF8,
                    cancellationToken: cancellationToken));
                embedded1.Add(
                    EmbeddedText.FromBytes(
                        file1, new ArraySegment<byte>(bytes1), SourceHashAlgorithm.Sha256));
            }

            var compilation1 = CSharpCompilation.Create(
                $"AnsViewCode_{Guid.NewGuid():N}",
                trees1,
                _referenceProvider.GetBaseReferences(),
                _compilationOptions);

            using var peStream1 = new MemoryStream();
            var emitResult1 = compilation1.Emit(
                peStream1,
                options: _emitOptions,
                embeddedTexts: embedded1,
                cancellationToken: cancellationToken);

            if (!emitResult1.Success)
            {
                var errors1 = _extractCSharpErrors(emitResult1.Diagnostics, "/Views/_Code");
                return new _CompiledCodeState(null, [.. stamps1], errors1, codeDirExists: true);
            }

            var peBytes1 = peStream1.ToArray();
            peStream1.Position = 0;
            targetContext.LoadFromStream(peStream1);

            return new _CompiledCodeState(
                MetadataReference.CreateFromImage(peBytes1),
                [.. stamps1],
                [],
                codeDirExists: true);
        }


        private static FrozenDictionary<string, CompiledViewDescriptor> _buildPrecompiledIndex(
            ApplicationPartManager partManager)
        {
            var feature1 = new ViewsFeature();
            partManager.PopulateFeature(feature1);

            return feature1.ViewDescriptors
                .ToDictionary(x => _normalizePath(x.RelativePath), x => x, StringComparer.OrdinalIgnoreCase)
                .ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
        }


        private System.Reflection.Assembly _loadAssemblyFromStream(
            MemoryStream peStream)
        {
            peStream.Position = 0;
            var loadContext1 = _getCurrentLoadContext();
            return loadContext1.LoadFromStream(peStream);
        }


        private ImmutableArray<MetadataReference> _getAllReferences(
            _CompiledCodeState? codeState)
        {
            var baseRefs1 = _referenceProvider.GetBaseReferences();
            return codeState?.Reference is { } codeRef1
                ? [.. baseRefs1, codeRef1]
                : baseRefs1;
        }


        private AnsCompilationError[] _extractRazorErrors(
            RazorCSharpDocument csharpDoc,
            string fallbackPath)
        {
            return [.. csharpDoc.Diagnostics
                .Where(static x => x.Severity == RazorDiagnosticSeverity.Error)
                .Select(x => new AnsCompilationError(
                    _toRelativeErrorPath(x.Span.FilePath, fallbackPath),
                    x.Span.LineIndex + 1,
                    x.Span.CharacterIndex + 1,
                    x.Id,
                    x.GetMessage()))];
        }


        private AnsCompilationError[] _extractCSharpErrors(
            IEnumerable<Diagnostic> diagnostics,
            string fallbackPath)
        {
            return [.. diagnostics
                .Where(static x => x.IsWarningAsError || x.Severity == DiagnosticSeverity.Error)
                .Select(x => _toCompilationError(x, fallbackPath))];
        }


        private AnsCompilationError _toCompilationError(
            Diagnostic diag,
            string fallbackPath)
        {
            var lineSpan1 = diag.Location.GetMappedLineSpan();
            return new AnsCompilationError(
                _toRelativeErrorPath(lineSpan1.Path, fallbackPath),
                lineSpan1.StartLinePosition.Line + 1,
                lineSpan1.StartLinePosition.Character + 1,
                diag.Id,
                diag.GetMessage());
        }


        private static async Task<byte[]> _readProjectItemBytesAsync(
            RazorProjectItem item,
            CancellationToken cancellationToken)
        {
            using var stream1 = item.Read();
            using var ms1 = new MemoryStream();
            await stream1.CopyToAsync(ms1, cancellationToken).ConfigureAwait(false);
            return ms1.ToArray();
        }


        private static ImmutableArray<_TrackedFileStamp> _makeMissingStamp(
            string? physicalPath)
        {
            return physicalPath is not null
                ? [new _TrackedFileStamp(physicalPath, DateTime.MinValue)]
                : [];
        }


        private RazorProjectEngine _getOrCreateProjectEngine()
        {
            if (_projectEngine is { } existing1)
                return existing1;

            lock (_engineLock)
            {
                if (_projectEngine is { } existing2)
                    return existing2;

                var fileSystem1 = RazorProjectFileSystem.Create(_env.ContentRootPath);
                var configuration1 = RazorConfiguration.Create(RazorLanguageVersion.Latest, "MVC-3.0", extensions: []);
                var references1 = _referenceProvider.GetBaseReferences();
                var additionalUsings1 = _buildAdditionalUsings();
                var tagHelperImports1 = _buildTagHelperImports();

                _projectEngine = RazorProjectEngine.Create(configuration1, fileSystem1, builder =>
                {
                    RazorExtensions.Register(builder);
                    builder.SetCSharpLanguageVersion(LanguageVersion.CSharp14);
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

                return _projectEngine;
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


        private bool _isCodeStateValid(
            _CompiledCodeState state)
        {
            var codeDir1 = Path.Combine(_env.ContentRootPath, "Views", "_Code");
            if (!Directory.Exists(codeDir1))
                return !state.CodeDirExists;

            var currentFiles1 = _enumerateCodeFiles(codeDir1);
            if (currentFiles1.Length != state.Files.Length)
                return false;

            for (int i1 = 0; i1 < currentFiles1.Length; i1++)
            {
                var tracked1 = state.Files[i1];
                if (!string.Equals(currentFiles1[i1], tracked1.PhysicalPath, StringComparison.OrdinalIgnoreCase))
                    return false;
                if (File.GetLastWriteTimeUtc(currentFiles1[i1]) != tracked1.LastWriteUtc)
                    return false;
            }

            return true;
        }


        private static string[] _enumerateCodeFiles(
            string codeDir)
        {
            return [.. Directory.EnumerateFiles(codeDir, "*.cs", SearchOption.AllDirectories)
                .Where(f => !Path.GetRelativePath(codeDir, f).Contains('~'))
                .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)];
        }


        private static ImmutableArray<_TrackedFileStamp> _collectTrackedFiles(
            RazorProjectEngine engine,
            RazorProjectItem mainItem)
        {
            var stamps1 = new List<_TrackedFileStamp>();

            if (mainItem.PhysicalPath is not null && File.Exists(mainItem.PhysicalPath))
                stamps1.Add(new _TrackedFileStamp(mainItem.PhysicalPath, File.GetLastWriteTimeUtc(mainItem.PhysicalPath)));

            foreach (var importItem1 in engine.FileSystem.FindHierarchicalItems(mainItem.FilePath, "_ViewImports.cshtml"))
                if (importItem1.Exists && importItem1.PhysicalPath is not null && File.Exists(importItem1.PhysicalPath))
                    stamps1.Add(new _TrackedFileStamp(importItem1.PhysicalPath, File.GetLastWriteTimeUtc(importItem1.PhysicalPath)));

            foreach (var startItem1 in engine.FileSystem.FindHierarchicalItems(mainItem.FilePath, "_ViewStart.cshtml"))
                if (startItem1.Exists && startItem1.PhysicalPath is not null && File.Exists(startItem1.PhysicalPath))
                    stamps1.Add(new _TrackedFileStamp(startItem1.PhysicalPath, File.GetLastWriteTimeUtc(startItem1.PhysicalPath)));

            return [.. stamps1];
        }


        private static string _normalizePath(
            string path)
        {
            var clean1 = path.Replace('\\', '/');
            return clean1.StartsWith('/') ? clean1 : $"/{clean1}";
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
                if (name1.Contains('~') || name1.Equals("_ViewImports.cshtml", StringComparison.OrdinalIgnoreCase))
                    continue;

                var relPath1 = Path.GetRelativePath(contentRootPath, file1).Replace('\\', '/');
                targetList.Add($"/{relPath1}");
            }
        }


        private string _toRelativeErrorPath(
            string? path,
            string fallbackPath)
        {
            if (string.IsNullOrEmpty(path))
                return fallbackPath;

            var normalized1 = path.Replace('\\', '/');
            if (normalized1.EndsWith(".g.cs", StringComparison.OrdinalIgnoreCase))
                normalized1 = normalized1[..^5];

            var root1 = _env.ContentRootPath.Replace('\\', '/').TrimEnd('/');
            if (normalized1.StartsWith(root1, StringComparison.OrdinalIgnoreCase))
                normalized1 = normalized1[root1.Length..];

            return _normalizePath(normalized1);
        }


        private static List<List<_BatchSourceItem>> _splitIntoBatches(
            List<_BatchSourceItem> items)
        {
            var batches1 = new List<List<_BatchSourceItem>>();
            var currentBatch1 = new List<_BatchSourceItem>();
            int currentBytes1 = 0;

            foreach (var item1 in items)
            {
                int itemSize1 = item1.SourceBytes.Length;
                if (currentBatch1.Count > 0
                    && (currentBatch1.Count >= _MAX_BATCH_VIEWS_COUNT
                        || currentBytes1 + itemSize1 > _MAX_BATCH_SOURCE_BYTES))
                {
                    batches1.Add(currentBatch1);
                    currentBatch1 = [];
                    currentBytes1 = 0;
                }

                currentBatch1.Add(item1);
                currentBytes1 += itemSize1;
            }

            if (currentBatch1.Count > 0)
                batches1.Add(currentBatch1);

            return batches1;
        }


        private (int SucceededCount, int FailedCount) _emitSingleBatch(
            RazorProjectEngine engine,
            List<_BatchSourceItem> batchItems,
            AssemblyLoadContext targetContext,
            _CompiledCodeState codeState,
            ConcurrentDictionary<string, _CachedViewEntry> targetCache,
            List<AnsCompilationError> errors,
            CancellationToken resetToken,
            CancellationToken cancellationToken)
        {
            int succeeded1 = 0;
            int failed1 = 0;
            var syntaxTrees1 = new List<SyntaxTree>(batchItems.Count);
            var treeToItem1 = new Dictionary<SyntaxTree, _BatchSourceItem>(batchItems.Count);
            var embeddedTexts1 = new List<EmbeddedText>(batchItems.Count);

            foreach (var entry1 in batchItems)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var csharpDoc1 = engine.Process(entry1.Item).GetCSharpDocument();
                var razorErrors1 = _extractRazorErrors(csharpDoc1, entry1.NormalizedPath);

                if (razorErrors1.Length > 0)
                {
                    failed1++;
                    errors.AddRange(razorErrors1);
                    continue;
                }

                var targetPath1 = entry1.Item.PhysicalPath ?? entry1.NormalizedPath;
                var tree1 = CSharpSyntaxTree.ParseText(
                    csharpDoc1.GeneratedCode,
                    _parseOptions,
                    path: $"{targetPath1}.g.cs",
                    encoding: Encoding.UTF8,
                    cancellationToken: cancellationToken);

                syntaxTrees1.Add(tree1);
                treeToItem1[tree1] = entry1;

                if (entry1.Item.PhysicalPath is not null)
                    embeddedTexts1.Add(EmbeddedText.FromBytes(
                        entry1.Item.PhysicalPath,
                        new ArraySegment<byte>(entry1.SourceBytes),
                        SourceHashAlgorithm.Sha256));
            }

            if (syntaxTrees1.Count == 0)
                return (succeeded1, failed1);

            var compilation1 = CSharpCompilation.Create(
                $"AnsViewsBatch_{Guid.NewGuid():N}",
                syntaxTrees1,
                _getAllReferences(codeState),
                _compilationOptions);

            var brokenTrees1 = new HashSet<SyntaxTree>();
            foreach (var diag1 in compilation1.GetDiagnostics(cancellationToken))
            {
                if (!diag1.IsWarningAsError && diag1.Severity != DiagnosticSeverity.Error)
                    continue;

                if (diag1.Location.SourceTree is { } badTree1 && treeToItem1.TryGetValue(badTree1, out var badEntry1))
                {
                    brokenTrees1.Add(badTree1);
                    errors.Add(_toCompilationError(diag1, badEntry1.NormalizedPath));
                }
                else
                    errors.Add(_toCompilationError(diag1, string.Empty));
            }

            if (brokenTrees1.Count > 0)
            {
                failed1 += brokenTrees1.Count;
                compilation1 = compilation1.RemoveSyntaxTrees(brokenTrees1);
            }

            if (compilation1.SyntaxTrees.IsEmpty)
                return (succeeded1, failed1);

            var validEmbedded1 = embeddedTexts1
                .Where(et => !brokenTrees1.Any(bt => string.Equals(bt.FilePath, $"{et.FilePath}.g.cs", StringComparison.OrdinalIgnoreCase)))
                .ToArray();

            using var peStream1 = new MemoryStream();
            var emitResult1 = compilation1.Emit(
                peStream1,
                options: _emitOptions,
                embeddedTexts: validEmbedded1,
                cancellationToken: cancellationToken);

            if (!emitResult1.Success)
            {
                errors.AddRange(_extractCSharpErrors(emitResult1.Diagnostics, string.Empty));
                failed1 += compilation1.SyntaxTrees.Length;
                return (succeeded1, failed1);
            }

            cancellationToken.ThrowIfCancellationRequested();

            peStream1.Position = 0;
            var batchAssembly1 = targetContext.LoadFromStream(peStream1);
            var itemsByPath1 = new RazorCompiledItemLoader().LoadItems(batchAssembly1)
                .ToDictionary(x => _normalizePath(x.Identifier), StringComparer.OrdinalIgnoreCase);

            foreach (var (tree1, entry1) in treeToItem1)
            {
                if (brokenTrees1.Contains(tree1))
                    continue;

                if (itemsByPath1.TryGetValue(entry1.NormalizedPath, out var compiledItem1))
                {
                    var descriptor1 = new CompiledViewDescriptor(compiledItem1);
                    _attachExpirationTokens(descriptor1, entry1.NormalizedPath);
                    if (!resetToken.IsCancellationRequested)
                        targetCache[entry1.NormalizedPath] = new _CachedViewEntry(descriptor1, entry1.Stamps, isPrecompiled: false);
                    succeeded1++;
                }
                else
                {
                    failed1++;
                    errors.Add(new AnsCompilationError(entry1.NormalizedPath, 0, 0, "ERR", "Compiled Razor item was not found in batch assembly."));
                }
            }

            return (succeeded1, failed1);
        }


        /* privates classes */


        private sealed record _TrackedFileStamp(
            string PhysicalPath,
            DateTime LastWriteUtc);


        private sealed record _BatchSourceItem(
            string NormalizedPath,
            RazorProjectItem Item,
            ImmutableArray<_TrackedFileStamp> Stamps,
            byte[] SourceBytes);


        private sealed class _CachedViewEntry(
            CompiledViewDescriptor descriptor,
            ImmutableArray<_TrackedFileStamp> trackedFiles,
            bool isPrecompiled)
        {
            public CompiledViewDescriptor Descriptor { get; } = descriptor;
            public ImmutableArray<_TrackedFileStamp> TrackedFiles { get; } = trackedFiles;
            public bool IsPrecompiled { get; } = isPrecompiled;
        }


        private sealed class _CompiledCodeState(
            MetadataReference? reference,
            ImmutableArray<_TrackedFileStamp> files,
            IReadOnlyList<AnsCompilationError> errors,
            bool codeDirExists)
        {
            public MetadataReference? Reference { get; } = reference;
            public ImmutableArray<_TrackedFileStamp> Files { get; } = files;
            public IReadOnlyList<AnsCompilationError> Errors { get; } = errors;
            public bool CodeDirExists { get; } = codeDirExists;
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
                Level = LogLevel.Warning,
                Message = "Failed to clear internal MVC reflection caches during view compiler reset: {Reason}")]
            public static partial void ReflectionCacheClearFailed(
                ILogger logger, string reason);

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

