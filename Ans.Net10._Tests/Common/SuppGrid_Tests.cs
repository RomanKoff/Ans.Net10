using Ans.Net10.Common;
using System.Text;

namespace Ans.Net10._Tests.Common
{

    public class SuppGrid_Tests
    {

        [Fact]
        public async Task SuppGrid_GetItems_FiltersCommentsAndStreamsAsync()
        {
            const string gridData1 = """
                // комментарий
                -- ещё комментарий
                == заголовок

                Alpha | 10
                Beta | 20
                """;

            var syncItems1 = SuppGrid.GetItemsFromString(
                gridData1,
                row => $"{row.GetText(0)}:{row.GetInt(1)}")
                .ToList();

            Assert.Equal(["Alpha:10", "Beta:20"], syncItems1);

            using var ms1 = new MemoryStream(Encoding.UTF8.GetBytes(gridData1));
            var asyncItems1 = new List<string>();
            await foreach (var item1 in SuppGrid.GetItemsFromStreamAsync(
                ms1,
                row => $"{row.GetText(0)}:{row.GetInt(1)}",
                cancellationToken: TestContext.Current.CancellationToken))
            {
                asyncItems1.Add(item1);
            }

            Assert.Equal(syncItems1, asyncItems1);
        }


        [Fact]
        public void SuppGrid_GetItemsFromString_ParsesRowsAndSkipsComments()
        {
            const string gridData1 = """
                // Заголовок комментария
                -- Еще один комментарий
                10 | Первый элемент | 12.5 | true
                == Разделитель
                20 | Второй элемент | 0 | false
                """;

            var rows1 = SuppGrid.GetItemsFromString(
                gridData1,
                row => (row.GetInt(0), row.GetText(1), row.GetReal(2), row.GetBool(3)))
                .ToList();

            Assert.Equal(2, rows1.Count);
            Assert.Equal((10, "Первый элемент", 12.5, true), rows1[0]);
            Assert.Equal((20, "Второй элемент", 0.0, false), rows1[1]);
        }

    }

}
