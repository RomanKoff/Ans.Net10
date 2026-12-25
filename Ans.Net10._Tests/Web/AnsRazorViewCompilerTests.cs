using Ans.Net10.Web;
using Ans.Net10.Web.Compilation;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;
using System.Runtime.Loader;

namespace Ans.Net10._Tests.Web
{

    public class AnsRazorViewCompilerTests
        : IDisposable
    {

        private readonly string _tempRoot;
        private readonly PhysicalFileProvider _fileProvider;
        private readonly AnsRazorViewCompiler _compiler;


        public AnsRazorViewCompilerTests()
        {
            _tempRoot = Path.Combine(Path.GetTempPath(), $"ans_razor_test_{Guid.NewGuid():N}");
            Directory.CreateDirectory(Path.Combine(_tempRoot, "Views", "_Code"));
            Directory.CreateDirectory(Path.Combine(_tempRoot, "Views", "Home"));

            _fileProvider = new PhysicalFileProvider(_tempRoot);
            var env1 = new TestWebHostEnvironment(_tempRoot, _fileProvider);
            var options1 = new LibWebOptions
            {
                DefaultCulture = "ru",
                UseDeveloperMode = true,
                DynamicCompilation = new DynamicCompilationOptions
                {
                    Enabled = true
                }
            };

            var services1 = new ServiceCollection().BuildServiceProvider();
            _compiler = new AnsRazorViewCompiler(
                env1,
                options1,
                new AnsMetadataReferenceProvider(),
                new ApplicationPartManager(),
                services1,
                NullLogger<AnsRazorViewCompiler>.Instance);
        }


        public void Dispose()
        {
            _compiler.Dispose();
            _fileProvider.Dispose();
            if (Directory.Exists(_tempRoot))
                Directory.Delete(_tempRoot, recursive: true);
            GC.SuppressFinalize(this);
        }


        [Fact]
        public async Task CompileAsync_WithViewCodeModel_CompilesSingleCodeAssemblyUnderConcurrency()
        {
            _writeFile("Views/_Code/GreetingModel.cs", """
                namespace TestModels;
                public sealed record GreetingModel(string Title);
                """);

            _writeFile("Views/Home/Index.cshtml", """
                @model TestModels.GreetingModel
                <h1>@Model.Title</h1>
                """);

            var tasks1 = Enumerable.Range(0, 6)
                .Select(_ => _compiler.CompileAsync("/Views/Home/Index.cshtml"))
                .ToArray();

            var descriptors1 = await Task.WhenAll(tasks1);

            Assert.All(descriptors1, d => Assert.NotNull(d.Item));
            var viewAssembly1 = descriptors1[0].Item!.Type.Assembly;
            Assert.True(_compiler.IsActiveAssembly(viewAssembly1));

            var loadContext1 = AssemblyLoadContext.GetLoadContext(viewAssembly1)!;
            var codeAssembliesCount1 = loadContext1.Assemblies
                .Count(a => a.GetName().Name?.StartsWith("AnsViewCode_", StringComparison.Ordinal) == true);

            Assert.Equal(1, codeAssembliesCount1);
        }


        [Fact]
        public async Task CompileAsync_WhenViewStartChanges_RecompilesViewWithNewLayout()
        {
            _writeFile("Views/_ViewStart.cshtml", """
                @{ Layout = "_LayoutV1"; }
                """);
            _writeFile("Views/Home/Page.cshtml", """
                <div>Hello</div>
                """);

            var desc1 = await _compiler.CompileAsync("/Views/Home/Page.cshtml");
            var type1 = desc1.Item!.Type;

            await Task.Delay(50, TestContext.Current.CancellationToken);
            _writeFile("Views/_ViewStart.cshtml", """
                @{ Layout = "_LayoutV2"; }
                """);
            File.SetLastWriteTimeUtc(
                Path.Combine(_tempRoot, "Views", "_ViewStart.cshtml"),
                DateTime.UtcNow.AddSeconds(5));

            var desc2 = await _compiler.CompileAsync("/Views/Home/Page.cshtml");
            var type2 = desc2.Item!.Type;

            Assert.NotSame(type1, type2);
        }


        [Fact]
        public async Task CompileBatchAsync_IsolatesBrokenViews_AndResetCacheDeactivatesOldAssembly()
        {
            _writeFile("Views/Home/Valid.cshtml", """
                <p>Valid view</p>
                """);
            _writeFile("Views/Home/Broken.cshtml", """
                <p>@UnknownSymbol123</p>
                """);

            var paths1 = _compiler.CollectApplicationViewPaths();
            var (succeeded1, failed1, errors1) = await _compiler.CompileBatchAsync(
                paths1,
                TestContext.Current.CancellationToken);

            Assert.Equal(1, succeeded1);
            Assert.Equal(1, failed1);
            Assert.Contains(errors1, e => e.FilePath.EndsWith("/Views/Home/Broken.cshtml", StringComparison.OrdinalIgnoreCase));

            var validDesc1 = await _compiler.CompileAsync("/Views/Home/Valid.cshtml");
            var oldAssembly1 = validDesc1.Item!.Type.Assembly;
            Assert.True(_compiler.IsActiveAssembly(oldAssembly1));

            _compiler.ResetCache();
            Assert.False(_compiler.IsActiveAssembly(oldAssembly1));
        }


        /* privates */


        private void _writeFile(
            string relativePath,
            string content)
        {
            var fullPath1 = Path.Combine(_tempRoot, relativePath.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath1)!);
            File.WriteAllText(fullPath1, content);
        }


        /* private classes */


        private sealed class TestWebHostEnvironment(
            string contentRootPath,
            IFileProvider contentRootFileProvider)
            : IWebHostEnvironment
        {
            public string ApplicationName { get; set; } = "TestApp";
            public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
            public string WebRootPath { get; set; } = contentRootPath;
            public string EnvironmentName { get; set; } = "Development";
            public string ContentRootPath { get; set; } = contentRootPath;
            public IFileProvider ContentRootFileProvider { get; set; } = contentRootFileProvider;
        }

    }

}
