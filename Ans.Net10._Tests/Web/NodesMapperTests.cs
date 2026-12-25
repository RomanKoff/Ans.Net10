using Ans.Net10.Web;
using Microsoft.Extensions.Logging.Abstractions;

namespace Ans.Net10._Tests.Web
{

    public class NodesMapperTests
        : IDisposable
    {

        private readonly string _tempRoot;
        private readonly string _nodesRoot;


        public NodesMapperTests()
        {
            _tempRoot = Path.Combine(Path.GetTempPath(), $"ans_nodes_test_{Guid.NewGuid():N}");
            _nodesRoot = Path.Combine(_tempRoot, "Views", "Nodes");
            Directory.CreateDirectory(_nodesRoot);
        }


        public void Dispose()
        {
            if (Directory.Exists(_tempRoot))
                Directory.Delete(_tempRoot, recursive: true);
            GC.SuppressFinalize(this);
        }


        [Fact]
        public async Task InitializeAsync_MapsMainAndRegularNodes_AndIgnoresDrafts()
        {
            _createView("_main/start.cshtml");
            _createView("_main/about.cshtml");
            _createView("_main/_Partial.cshtml");
            _createView("news/start.cshtml");
            _createView("news/archive.cshtml");
            _createView("news/~draft.cshtml");
            _createView("~hidden/page.cshtml");

            var mapper1 = new NodesMapper(new StubWebHostEnvironment(_tempRoot), NullLogger<NodesMapper>.Instance);
            var ok1 = await mapper1.InitializeAsync(TestContext.Current.CancellationToken);

            Assert.True(ok1);
            Assert.Equal(4, mapper1.Map.Count);

            Assert.True(mapper1.TryGetView("", out var homeView1));
            Assert.Equal("/Views/Nodes/_main/start.cshtml", homeView1);

            Assert.True(mapper1.TryGetView("/about/", out var aboutView1));
            Assert.Equal("/Views/Nodes/_main/about.cshtml", aboutView1);

            Assert.True(mapper1.TryGetView("news", out var newsIndex1));
            Assert.Equal("/Views/Nodes/news/start.cshtml", newsIndex1);

            Assert.True(mapper1.TryGetView("news/archive", out var newsArchive1));
            Assert.Equal("/Views/Nodes/news/archive.cshtml", newsArchive1);

            Assert.False(mapper1.TryGetView("_Partial", out _));
            Assert.False(mapper1.TryGetView("news/~draft", out _));
            Assert.False(mapper1.TryGetView("~hidden/page", out _));
        }


        [Fact]
        public async Task InitializeAsync_MainNodeTakesPrecedence_OnRouteCollision()
        {
            _createView("_main/contacts.cshtml");
            _createView("contacts/start.cshtml");

            var mapper1 = new NodesMapper(new StubWebHostEnvironment(_tempRoot), NullLogger<NodesMapper>.Instance);
            await mapper1.InitializeAsync(TestContext.Current.CancellationToken);

            Assert.True(mapper1.TryGetView("contacts", out var viewPath1));
            Assert.Equal("/Views/Nodes/_main/contacts.cshtml", viewPath1);
        }


        /* privates */


        private void _createView(
            string relativePath)
        {
            var fullPath1 = Path.Combine(_nodesRoot, relativePath.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath1)!);
            File.WriteAllText(fullPath1, "@* test view *@");
        }

    }

}
