using Ans.Net10.Web;
using Ans.Net10.Web.Compilation;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Ans.Net10._Tests._PortalWebApp
{

    public sealed class AnsRazorViewCompiler_Tests
        : IDisposable
    {

        private readonly string _tempRoot;
        private readonly PhysicalFileProvider _fileProvider;
        private readonly ServiceProvider _services;


        public AnsRazorViewCompiler_Tests()
        {
            _tempRoot = Path.Combine(
                Path.GetTempPath(),
                $"AnsRazorTests_{Guid.NewGuid():N}");
            Directory.CreateDirectory(Path.Combine(_tempRoot, "Views", "Home"));

            _fileProvider = new PhysicalFileProvider(_tempRoot);

            var serviceCollection1 = new ServiceCollection();
            _services = serviceCollection1.BuildServiceProvider();
        }


        public void Dispose()
        {
            _fileProvider.Dispose();
            _services.Dispose();

            try
            {
                if (Directory.Exists(_tempRoot))
                    Directory.Delete(_tempRoot, recursive: true);
            }
            catch
            {
            }
        }


        [Fact]
        public async Task CompileAsync_AutoResetThreshold_DefragmentsNewViewsIntoBatchAssembly()
        {
            const int threshold1 = 3;
            using var compiler1 = _createCompiler(autoResetThreshold: threshold1);

            var singleAssemblies1 = new List<Assembly>();
            for (int i1 = 1; i1 <= threshold1; i1++)
            {
                var relPath1 = $"/Views/Home/Page{i1}.cshtml";
                await _writeViewAsync(relPath1, $"@{{ Layout = null; }}<h1>Page {i1}</h1>");

                var desc1 = await compiler1.CompileAsync(relPath1);
                Assert.NotNull(desc1.Type);
                singleAssemblies1.Add(desc1.Type!.Assembly);
            }

            // Ожидаем завершения фоновой горячей пересборки
            await _waitUntilAsync(
                () => singleAssemblies1.All(a => !compiler1.IsActiveAssembly(a)),
                timeoutMs: 10_000);

            var activeAssemblies1 = new HashSet<Assembly>();
            for (int i1 = 1; i1 <= threshold1; i1++)
            {
                var desc1 = await compiler1.CompileAsync($"/Views/Home/Page{i1}.cshtml");
                Assert.NotNull(desc1.Type);
                Assert.True(compiler1.IsActiveAssembly(desc1.Type!.Assembly));
                activeAssemblies1.Add(desc1.Type!.Assembly);
            }

            var singleAssembly1 = Assert.Single(activeAssemblies1);
            Assert.StartsWith("AnsViewsBatch_", singleAssembly1.GetName().Name);
        }


        [Fact]
        public async Task DefragmentAsync_AfterIdleThreshold_CompactsSingleAssemblies()
        {
            using var compiler1 = _createCompiler(autoResetThreshold: 0);

            await _writeViewAsync("/Views/Home/V1.cshtml", "@{ Layout = null; }<p>V1</p>");
            await _writeViewAsync("/Views/Home/V2.cshtml", "@{ Layout = null; }<p>V2</p>");

            var d1 = await compiler1.CompileAsync("/Views/Home/V1.cshtml");
            var d2 = await compiler1.CompileAsync("/Views/Home/V2.cshtml");
            Assert.NotSame(d1.Type!.Assembly, d2.Type!.Assembly);

            // Пока время простоя не прошло — дефрагментация не запускается
            var (earlyExecuted1, _, _, _) = await compiler1.DefragmentAsync(
                TimeSpan.FromMinutes(10),
                TestContext.Current.CancellationToken);
            Assert.False(earlyExecuted1);

            await Task.Delay(50, TestContext.Current.CancellationToken);

            // После истечения idleThreshold — все представления схлопываются в одну сборку
            var (executed1, succeeded1, failed1, _) = await compiler1.DefragmentAsync(
                TimeSpan.FromMilliseconds(10),
                TestContext.Current.CancellationToken);

            Assert.True(executed1);
            Assert.Equal(2, succeeded1);
            Assert.Equal(0, failed1);

            Assert.False(compiler1.IsActiveAssembly(d1.Type!.Assembly));
            Assert.False(compiler1.IsActiveAssembly(d2.Type!.Assembly));

            var d1After = await compiler1.CompileAsync("/Views/Home/V1.cshtml");
            var d2After = await compiler1.CompileAsync("/Views/Home/V2.cshtml");
            Assert.Same(d1After.Type!.Assembly, d2After.Type!.Assembly);
            Assert.StartsWith("AnsViewsBatch_", d1After.Type!.Assembly.GetName().Name);
        }


        [Fact]
        public async Task RebuildBatchAsync_ConcurrentWithCompileAsync_ProducesSingleActiveBatchAssembly()
        {
            using var compiler1 = _createCompiler(autoResetThreshold: 0);

            const int viewsCount1 = 12;
            var paths1 = new string[viewsCount1];
            for (int i1 = 0; i1 < viewsCount1; i1++)
            {
                paths1[i1] = $"/Views/Home/Concurrent{i1}.cshtml";
                await _writeViewAsync(paths1[i1], $"@{{ Layout = null; }}<div>Item {i1}</div>");
            }

            // Имитируем одновременный прогрев и параллельные запросы пользователей
            var warmupTask1 = compiler1.RebuildBatchAsync(TestContext.Current.CancellationToken);
            var requestTasks1 = paths1
                .Select(p => compiler1.CompileAsync(p))
                .ToArray();

            var (batchSucceeded1, batchFailed1, _) = await warmupTask1;
            var descriptors1 = await Task.WhenAll(requestTasks1);

            Assert.Equal(viewsCount1, batchSucceeded1);
            Assert.Equal(0, batchFailed1);

            Assert.All(descriptors1, d => Assert.NotNull(d.Type));

            var activeAssemblies1 = new HashSet<Assembly>();
            foreach (var path1 in paths1)
            {
                var desc1 = await compiler1.CompileAsync(path1);
                Assert.True(compiler1.IsActiveAssembly(desc1.Type!.Assembly));
                activeAssemblies1.Add(desc1.Type!.Assembly);
            }

            var item1 = Assert.Single(activeAssemblies1);
            Assert.StartsWith("AnsViewsBatch_", item1.GetName().Name);
        }


        [Fact]
        public async Task RebuildBatchAsync_UnloadsOldAssemblyLoadContext()
        {
            using var compiler1 = _createCompiler(autoResetThreshold: 0);
            await _writeViewAsync("/Views/Home/LeakCheck.cshtml", "@{ Layout = null; }<span>LeakCheck</span>");

            var weakRef1 = await _compileAndGetWeakAssemblyRefAsync(compiler1, "/Views/Home/LeakCheck.cshtml");
            Assert.True(weakRef1.IsAlive);

            var (SucceededCount, FailedCount, Errors) = await compiler1.RebuildBatchAsync(TestContext.Current.CancellationToken);
            Assert.Equal(1, SucceededCount);

            for (int i1 = 0; i1 < 10 && weakRef1.IsAlive; i1++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                await Task.Delay(20, TestContext.Current.CancellationToken);
            }

            Assert.False(weakRef1.IsAlive);
        }


        [Fact]
        public async Task CompileAsync_WithViewCodeChanges_RecompilesWithUpdatedModel()
        {
            using var compiler1 = _createCompiler(autoResetThreshold: 0);

            var codeDir1 = Path.Combine(_tempRoot, "Views", "_Code");
            Directory.CreateDirectory(codeDir1);

            var modelPath1 = Path.Combine(codeDir1, "TestPortalModel.cs");
            await File.WriteAllTextAsync(
                modelPath1,
                "namespace TestPortalModels { public class BannerModel { public string Title { get; set; } = \"V1\"; } }",
                TestContext.Current.CancellationToken);

            await _writeViewAsync(
                "/Views/Home/WithCode.cshtml",
                "@{ Layout = null; var m = new TestPortalModels.BannerModel(); }<h1>@m.Title</h1>");

            var desc1 = await compiler1.CompileAsync("/Views/Home/WithCode.cshtml");
            Assert.NotNull(desc1.Type);
            var asm1 = desc1.Type!.Assembly;

            // Обновляем модель в Views/_Code (меняем тип свойства и timestamp)
            await Task.Delay(30, TestContext.Current.CancellationToken);
            await File.WriteAllTextAsync(
                modelPath1,
                "namespace TestPortalModels { public class BannerModel { public int Count { get; set; } = 42; } }",
                TestContext.Current.CancellationToken);
            File.SetLastWriteTimeUtc(modelPath1, DateTime.UtcNow.AddSeconds(2));

            await _writeViewAsync(
                "/Views/Home/WithCode.cshtml",
                "@{ Layout = null; var m = new TestPortalModels.BannerModel(); }<h1>@m.Count</h1>");

            var desc2 = await compiler1.CompileAsync("/Views/Home/WithCode.cshtml");
            Assert.NotNull(desc2.Type);
            Assert.NotSame(asm1, desc2.Type!.Assembly);
            Assert.False(compiler1.IsActiveAssembly(asm1));
            Assert.True(compiler1.IsActiveAssembly(desc2.Type!.Assembly));
        }


        /* privates */


        [MethodImpl(MethodImplOptions.NoInlining)]
        private static async Task<WeakReference> _compileAndGetWeakAssemblyRefAsync(
            AnsRazorViewCompiler compiler,
            string relativePath)
        {
            var desc1 = await compiler.CompileAsync(relativePath);
            return new WeakReference(desc1.Type!.Assembly);
        }


        private AnsRazorViewCompiler _createCompiler(
            int autoResetThreshold)
        {
            var env1 = new _FakeWebHostEnvironment(_tempRoot, _fileProvider);
            var options1 = new LibWebOptions
            {
                DefaultCulture = "ru",
                UseDeveloperMode = false,
                DynamicCompilation = new DynamicCompilationOptions
                {
                    Enabled = true,
                    AutoResetThreshold = autoResetThreshold,
                    WarmupOnStartup = false,
                    IdleDefragmentMinutes = 5
                }
            };

            return new AnsRazorViewCompiler(
                env1,
                options1,
                new AnsMetadataReferenceProvider(),
                new ApplicationPartManager(),
                _services,
                NullLogger<AnsRazorViewCompiler>.Instance);
        }


        private async Task _writeViewAsync(
            string relativePath,
            string content)
        {
            var fullPath1 = Path.Combine(
                _tempRoot,
                relativePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath1)!);
            await File.WriteAllTextAsync(fullPath1, content, TestContext.Current.CancellationToken);
        }


        private static async Task _waitUntilAsync(
            Func<bool> condition,
            int timeoutMs)
        {
            var deadline1 = Environment.TickCount64 + timeoutMs;
            while (Environment.TickCount64 < deadline1)
            {
                if (condition())
                    return;
                await Task.Delay(25);
            }
            Assert.True(condition(), "Condition was not met within timeout.");
        }


        private sealed class _FakeWebHostEnvironment(
            string contentRootPath,
            IFileProvider contentRootFileProvider)
            : IWebHostEnvironment
        {
            public string ApplicationName { get; set; } = "Ans.Net10.Web.Tests";
            public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
            public string WebRootPath { get; set; } = contentRootPath;
            public string EnvironmentName { get; set; } = "Production";
            public string ContentRootPath { get; set; } = contentRootPath;
            public IFileProvider ContentRootFileProvider { get; set; } = contentRootFileProvider;
        }

    }

}
