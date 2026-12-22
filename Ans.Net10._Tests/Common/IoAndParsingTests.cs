// rev 2026-12-22

using Ans.Net10.Common;

namespace Ans.Net10._Tests.Common
{

    public class IoAndParsingTests
    {

        [Fact]
        public void SuppIO_Windows1251Encoding_WorksOutOfTheBox()
        {
            var enc1 = SuppIO.GetEncoding(EncodingsEnum.WINDOWS1251);
            var bytes1 = enc1.GetBytes("Привет");

            Assert.Equal(6, bytes1.Length);
            Assert.Equal("Привет", enc1.GetString(bytes1));
        }


        [Fact]
        public void SuppIO_SafeFilename_ProtectsReservedNamesAndLongNames()
        {
            Assert.Equal("_con_.txt", SuppIO.GetSafeFilename("CON.txt"));

            var longName1 = new string('a', 120) + ".jpeg";
            var safe1 = SuppIO.GetSafeFilename(longName1);

            Assert.EndsWith(".jpg", safe1);
            Assert.Equal(84, safe1.Length); // 16 префикс + 64 SHA256 + 4 ".jpg"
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


        [Fact]
        public void RegistryList_RoundTripSerialization_PreservesEscapedDelimiters()
        {
            var list1 = new RegistryList();
            list1.Add("k1", "Значение; с разделителем = и меткой", level: 1, isLabel: false);
            list1.Add("k2", "Обычное значение", level: 0, isLabel: false);

            var serialized1 = list1.ToString();
            var restored1 = new RegistryList(serialized1);

            Assert.Equal("Значение; с разделителем = и меткой", restored1.GetValue("k1"));
            Assert.Equal(1, restored1.GetLevel("k1"));
            Assert.Equal("Обычное значение", restored1.GetValue("k2"));
        }


        [Fact]
        public void CrudFace_ParsesPipeDelimitedDefinitionWithFallbacks()
        {
            var face1 = new CrudFace("UserEmail", "Эл. почта||Укажите рабочий адрес|user@example.com|");

            Assert.Equal("UserEmail", face1.Name);
            Assert.Equal("Эл. почта", face1.Title);
            Assert.Equal("Эл. почта", face1.ShortTitle);
            Assert.Equal("Укажите рабочий адрес", face1.Description);
            Assert.Equal("user@example.com", face1.Sample);
            Assert.False(face1.HasHelpLink);
        }

    }

}
