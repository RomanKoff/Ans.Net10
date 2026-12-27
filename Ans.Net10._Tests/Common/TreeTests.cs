// rev 2026-12-27

using Ans.Net10.Common;

namespace Ans.Net10._Tests.Common
{

    public class TreeTests
    {

        [Fact]
        public void TreeEntityHelper_BuildsHierarchyAndCalculatesLevels()
        {
            var items1 = new TestTreeEntity[]
            {
                new(1, null, 1, "Root"),
                new(2, 1, 1, "Child"),
                new(3, 2, 1, "GrandChild")
            };

            var helper1 = new TreeEntityHelper<TestTreeEntity>(
                items1,
                currentId: null,
                x => x.OrderBy(i => i.Order));

            var root1 = Assert.Single(helper1.TopItems);
            Assert.Equal(0, root1.Level);
            Assert.Equal(3, helper1.AllItems.Count());
            Assert.Equal(2, helper1.AllItems.Last().Level);
        }


        [Fact]
        public void TreeItemBase_AppendChild_PreventsCyclicReferences()
        {
            var root1 = new TestTreeNode("Root");
            var child1 = new TestTreeNode("Child");
            root1.AppendChild(child1);

            Assert.Throws<ArgumentException>(() => root1.AppendChild(root1));
            Assert.Throws<InvalidOperationException>(() => child1.AppendChild(root1));
        }


        [Fact]
        public void TreeItem_ReattachToAnotherParent_ShouldDetachFromOldParent()
        {
            var root1 = new TestTreeNode("Root1");
            var root2 = new TestTreeNode("Root2");
            var child1 = new TestTreeNode("Child");

            root1.AppendChild(child1);
            root2.AppendChild(child1);

            Assert.False(root1.HasChildren);
            Assert.Single(root2.Children);
            Assert.Same(root2, child1.Parent);
        }


        [Fact]
        public void TreeItem_CycleDetection_ShouldThrowInvalidOperationException()
        {
            var a1 = new TestTreeNode("A");
            var b1 = new TestTreeNode("B");
            a1.AppendChild(b1);

            Assert.Throws<InvalidOperationException>(() => b1.AppendChild(a1));
        }


        [Fact]
        public void TreeEntityHelper_BuildTreeWithCycleAndExclusion_ShouldNotOverflow()
        {
            var source1 = new[]
            {
                new TestTreeEntity(1, null, 2, "Second"),
                new TestTreeEntity(2, null, 1, "First"),
                new TestTreeEntity(3, 2, 1, "ChildOfFirst"),
                new TestTreeEntity(4, 1, 1, "Excluded"),
                new TestTreeEntity(5, 6, 1, "CycleA"),
                new TestTreeEntity(6, 5, 1, "CycleB")
            };

            var helper1 = new TreeEntityHelper<TestTreeEntity>(
                source1, currentId: 4, items => items.OrderBy(x => x.Order));

            var top1 = helper1.TopItems.ToList();
            Assert.Equal(2, top1.Count);
            Assert.NotNull(top1[0].Value);
            Assert.Equal("First", top1[0].Value!.Title);
            Assert.Single(top1[0].Children!);
            Assert.Equal(3, helper1.AllItems.Count());
        }


        /* private classes */


        private sealed class TestTreeEntity(
            int id,
            int? parentPtr,
            int order,
            string title)
            : ITreeEntity
        {
            public int Id { get; set; } = id;
            public int? ParentPtr { get; set; } = parentPtr;
            public int Order { get; set; } = order;
            public string Title { get; set; } = title;
        }


        private sealed class TestTreeNode(
            string name)
            : _TreeItem_Base
        {
            public string Name { get; } = name;
        }

    }

}
