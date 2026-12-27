// rev 2026-12-27

namespace Ans.Net10.Common
{

    /// <summary>
    /// Специализированный строковый словарь (строковые ключи и строковые значения),
    /// поддерживающий текстовую сериализацию и десериализацию пар данных.
    /// </summary>
    public class StringDict
        : _Dict_Proto<string, string>
    {

        /* ctors */


        /// <summary>
        /// Инициализирует новый пустой экземпляр класса <see cref="StringDict"/> с параметрами емкости по умолчанию.
        /// </summary>
        public StringDict()
            : base()
        {
        }


        /// <summary>
        /// Инициализирует новый экземпляр класса <see cref="StringDict"/>, десериализуя данные из перечисления строк формата <c>"ключ=значение"</c>.
        /// </summary>
        /// <param name="serialization">Последовательность сериализованных строк. Если коллекция равна <see langword="null"/>, словарь останется пустым.</param>
        public StringDict(
            IEnumerable<string>? serialization)
            : base(serialization)
        {
        }


        /// <summary>
        /// Инициализирует новый экземпляр класса <see cref="StringDict"/>, десериализуя данные из переданного списка аргументов (массива строк).
        /// </summary>
        /// <param name="serialization">Массив строк, каждая из которых должна соответствовать формату <c>"ключ=значение"</c>.</param>
        public StringDict(
            params string[]? serialization)
            : base(serialization)
        {
        }


        /// <summary>
        /// Инициализирует новый экземпляр класса <see cref="StringDict"/>, десериализуя его из единой текстовой строки с разделителями пар.
        /// </summary>
        /// <remarks>
        /// Пример входной строки: <c>"k1=v1;k2=v2;k3=v3"</c>.
        /// </remarks>
        /// <param name="serialization">Единая строка сериализованных данных. Если строка пуста или равна <see langword="null"/>, инициализируется пустой словарь.</param>
        public StringDict(
            string? serialization)
            : base(serialization)
        {
        }


        /* overrides */


        /// <inheritdoc />
        public override string StringToKey(
            string key)
        {
            return key;
        }


        /// <inheritdoc />
        public override string StringToValue(
            string value)
        {
            return value;
        }


        /// <inheritdoc />
        public override string KeyToString(
            string key)
        {
            return key;
        }


        /// <inheritdoc />
        public override string ValueToString(
            string value)
        {
            return value;
        }

    }

}
