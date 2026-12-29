using Ans.Net10.Common.Crud;
using Ans.Net10.Web.Crud;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace Ans.Net10._Tests.Web
{

    public class CrudControllersTests
    {

        [Fact]
        public async Task EditPost_MismatchedRouteAndModelId_ReturnsBadRequest()
        {
            var repo1 = new StubMasterRepository();
            var controller1 = new TestMasterController(repo1);

            var result1 = await controller1.EditPost(10, new TestMasterEntity { Id = 99, Title = "Hack" });

            Assert.IsType<BadRequestResult>(result1);
            Assert.False(repo1.UpdateCalled);
        }


        [Fact]
        public async Task EditPost_ZeroModelId_SetsRouteIdAndUpdates()
        {
            var repo1 = new StubMasterRepository();
            var controller1 = new TestMasterController(repo1);

            var entity1 = new TestMasterEntity { Id = 0, Title = "Valid" };
            var result1 = await controller1.EditPost(42, entity1);

            Assert.IsType<RedirectToActionResult>(result1);
            Assert.Equal(42, entity1.Id);
            Assert.True(repo1.UpdateCalled);
        }


        [Fact]
        public async Task DeletePost_WhenSaveThrows_DecodesModelBeforeReturningView()
        {
            var repo1 = new StubMasterRepository
            {
                ExistingItem = new TestMasterEntity { Id = 7, Title = "encoded_value" },
                ThrowOnSave = true
            };
            var controller1 = new TestMasterController(repo1);

            var result1 = await controller1.DeletePost(7);

            var viewResult1 = Assert.IsType<ViewResult>(result1);
            var model1 = Assert.IsType<TestMasterEntity>(viewResult1.Model);
            Assert.Equal("decoded:encoded_value", model1.Title);
            Assert.False(controller1.ModelState.IsValid);
        }


        [Fact]
        public void GetListView_UnwrapsViewResultAndCallsPrepareForList()
        {
            var repo1 = new StubMasterRepository();
            var controller1 = new TestMasterController(repo1);

            var items1 = new List<TestMasterEntity>
            {
                new() { Id = 1, Title = "raw_1" },
                new() { Id = 2, Title = "raw_2" }
            };
            var innerView1 = new ViewResult { ViewData = controller1.ViewData };
            innerView1.ViewData.Model = items1;

            var result1 = controller1.GetListView(innerView1);

            var viewResult1 = Assert.IsType<ViewResult>(result1);
            var listModel1 = Assert.IsType<IEnumerable<TestMasterEntity>>(viewResult1.Model, exactMatch: false);
            Assert.Equal(["decoded:raw_1", "decoded:raw_2"], listModel1.Select(x => x.Title));
        }


        /* private classes */


        private sealed class TestMasterEntity
            : IMasterEntity
        {
            public int Id { get; set; }
            public string Title { get; set; } = string.Empty;
        }


        private sealed class TestMasterController(
            ICrudMasterRepository<TestMasterEntity> repository)
            : _CrudMasterController_Proto<TestMasterEntity>(repository)
        {
            public override void DecodeModelBeforeView(TestMasterEntity model)
            {
                model.Title = $"decoded:{model.Title}";
            }
        }


        private sealed class StubMasterRepository
            : ICrudMasterRepository<TestMasterEntity>
        {
            public TestMasterEntity? ExistingItem { get; set; }
            public bool ThrowOnSave { get; set; }
            public bool UpdateCalled { get; private set; }

            public DbContext DbContext { get; } = new ThrowingOrNoopDbContext();
            public DbSet<TestMasterEntity> DbSet => throw new NotImplementedException();

            public TestMasterEntity GetNew() => new();

            public void Add(TestMasterEntity entity) { }

            public void UpdateEvery(TestMasterEntity entity)
            {
                UpdateCalled = true;
            }

            public void UpdateSelective(TestMasterEntity entity, IEnumerable<string> properties)
            {
                UpdateCalled = true;
            }

            public void Remove(TestMasterEntity entity) { }

            public Task<TestMasterEntity?> GetItemAsync(
                int id,
                CancellationToken cancellationToken = default)
                => Task.FromResult(ExistingItem);

            public Task<TestMasterEntity?> GetItemAsync(
                Expression<Func<TestMasterEntity, bool>> filter,
                CancellationToken cancellationToken = default)
                => Task.FromResult(ExistingItem);

            public Task<int> GetItemsCountAsync(CancellationToken cancellationToken = default)
                => Task.FromResult(0);

            public Task<int> GetItemsCountAsync(Expression<Func<TestMasterEntity, bool>>? filter, CancellationToken cancellationToken = default)
                => Task.FromResult(0);

            public Task RemoveAsync(
                int id,
                CancellationToken cancellationToken = default)
            {
                if (ThrowOnSave)
                    throw new InvalidOperationException("FK constraint violation");
                return Task.CompletedTask;
            }

            public IQueryable<TestMasterEntity> GetItemsAsQueryable(Expression<Func<TestMasterEntity, bool>>? filter = null)
                => Array.Empty<TestMasterEntity>().AsQueryable();

            public Task AddManyrefsAsync(int id, IEnumerable<int> refIds, CancellationToken cancellationToken = default)
                => Task.CompletedTask;

            public Task RemoveManyrefsAsync(int id, IEnumerable<int> refIds, CancellationToken cancellationToken = default)
                => Task.CompletedTask;

            public Task ManyrefUpdateAsync(int id, IEnumerable<int> oldRefIds, IEnumerable<int> newRefIds, CancellationToken cancellationToken = default)
                => Task.CompletedTask;
        }


        private sealed class ThrowingOrNoopDbContext
            : DbContext
        {
            public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
                => Task.FromResult(1);
        }

    }

}
