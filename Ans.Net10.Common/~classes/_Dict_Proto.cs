// rev 2026-12-25

using System.Text;

namespace Ans.Net10.Common
{

    /// <summary>
    /// Абстрактный прототип класса для словарей, поддерживающих кастомную текстовую сериализацию
    /// с автоматическим экранированием разделителей ключей (<c>=</c>) и пар (<c>;</c>).
    /// </summary>
    /// <typeparam name="TKey">Тип уникального ключа словаря. Не должен быть равен <see langword="null"/>.</typeparam>
    /// <typeparam name="TValue">Тип значения, ассоциированного с ключом в словаре.</typeparam>
    public abstract class _Dict_Proto<TKey, TValue>
        : Dictionary<TKey, TValue>, IDictionary<TKey, TValue>
        where TKey : notnull
    {

        /* abstracts */


        /// <summary>
        /// Преобразует строковое представление ключа в целевой тип <typeparamref name="TKey"/>.
        /// </summary>
        /// <param name="key">Строковое представление ключа, извлеченное при десериализации.</param>
        /// <returns>Экземпляр типа <typeparamref name="TKey"/>, представляющий ключ.</returns>
        public abstract TKey StringToKey(string key);


        /// <summary>
        /// Преобразует строковое представление значения в целевой тип <typeparamref name="TValue"/>.
        /// </summary>
        /// <param name="value">Строковое представление значения, извлеченное при десериализации.</param>
        /// <returns>Экземпляр типа <typeparamref name="TValue"/>, представляющий значение.</returns>
        public abstract TValue StringToValue(string value);


        /// <summary>
        /// Преобразует ключ типа <typeparamref name="TKey"/> в строковое представление для последующей сериализации.
        /// </summary>
        /// <param name="key">Экземпляр ключа типа <typeparamref name="TKey"/>.</param>
        /// <returns>Строковое представление переданного ключа.</returns>
        public abstract string KeyToString(TKey key);


        /// <summary>
        /// Преобразует значение типа <typeparamref name="TValue"/> в строковое представление для последующей сериализации.
        /// </summary>
        /// <param name="value">Экземпляр значения типа <typeparamref name="TValue"/>.</param>
        /// <returns>Строковое представление переданного значения.</returns>
        public abstract string ValueToString(TValue value);


        /* ctors */


        /// <summary>
        /// Инициализирует новый пустой экземпляр словаря с параметрами по умолчанию.
        /// </summary>
        protected _Dict_Proto()
            : base()
        {
        }


        /// <summary>
        /// Инициализирует новый экземпляр словаря на основе коллекции сериализованных строк пар вида <c>"ключ=значение"</c>.
        /// </summary>
        /// <param name="serialization">Коллекция сериализованных строк. Если коллекция равна <see langword="null"/> или пуста, словарь останется пустым.</param>
        protected _Dict_Proto(
            IEnumerable<string>? serialization)
            : this()
        {
            if (serialization is not null && serialization.Any())
                AddItems(serialization);
        }


        /// <summary>
        /// Инициализирует новый экземпляр словаря, десериализуя его из единой текстовой строки.
        /// </summary>
        /// <remarks>
        /// Пример строки: <c>"k1=v1;k2=v2;k3=v3"</c>. Поддерживается обработка экранированных разделителей пар (<c>\;</c>).
        /// </remarks>
        /// <param name="serialization">Общая строка сериализованных данных. Если строка равна <see langword="null"/> или пуста, инициализируется пустой словарь.</param>
        protected _Dict_Proto(
            string? serialization)
            : this()
        {
            if (string.IsNullOrEmpty(serialization))
                return;
            foreach (var item1 in _splitUnescaped(serialization, ';'))
                Add(item1);
        }


        /* methods */


        /// <summary>
        /// Добавляет в словарь пару ключ-значение, разбирая одну сериализованную строку вида <c>"ключ=значение"</c>.
        /// </summary>
        /// <remarks>
        /// Метод автоматически выполняет обратное преобразование (деэкранирование) для последовательностей <c>\=</c> и <c>\;</c> в оригинальные символы.
        /// Если строка пуста или не содержит разделителя <c>=</c>, добавление не производится.
        /// </remarks>
        /// <param name="serialization">Сериализованная строка одной пары данных.</param>
        public void Add(
            string serialization)
        {
            if (string.IsNullOrEmpty(serialization))
                return;
            var pair1 = _splitUnescaped(serialization, '=', 2);
            if (pair1.Count < 2)
                return;
            var rawKey1 = _unescape(pair1[0]);
            var rawValue1 = _unescape(pair1[1]);
            this[StringToKey(rawKey1)] = StringToValue(rawValue1);
        }


        /// <summary>
        /// Массово десериализует и добавляет элементы в текущий словарь из коллекции строк.
        /// </summary>
        /// <param name="serialization">Последовательность сериализованных строк, каждая из которых имеет формат <c>"ключ=значение"</c>.</param>
        public void AddItems(
            IEnumerable<string> serialization)
        {
            foreach (var item1 in serialization)
                Add(item1);
        }


        /* functions */


        /// <summary>
        /// Сериализует текущий словарь в единую текстовую строку, разделяя пары символом <c>;</c>, а ключи и значения — символом <c>=</c>.
        /// </summary>
        /// <remarks>
        /// При сборки строки все входящие служебные символы <c>=</c> и <c>;</c> внутри ключей и значений принудительно экранируются символом обратного слэша (<c>\</c>).
        /// </remarks>
        /// <returns>Результирующая строка сериализованного словаря. Если словарь не содержит элементов, возвращается <see cref="string.Empty"/>.</returns>
        public override string ToString()
        {
            if (Count == 0)
                return string.Empty;
            var sb1 = new StringBuilder();
            foreach (var key1 in Keys)
            {
                sb1
                    .Append(_escape(KeyToString(key1)))
                    .Append('=')
                    .Append(_escape(ValueToString(this[key1])))
                    .Append(';');
            }
            return sb1.ToString()[..^1];
        }


        /// <summary>
        /// Безопасно возвращает значение по ключу. Если указанный ключ отсутствует в словаре, 
        /// пытается преобразовать строковое имя ключа в тип значения.
        /// </summary>
        /// <param name="key">Искомый ключ типа <typeparamref name="TKey"/>.</param>
        /// <returns>
        /// Найденное значение типа <typeparamref name="TValue"/>, либо результат применения метода <see cref="StringToValue"/> к строковому представлению ключа. 
        /// Если переданный ключ равен <see langword="null"/>, возвращается значение по умолчанию <see langword="default"/> для типа <typeparamref name="TValue"/>.
        /// </returns>
        public TValue? GetValueOrKey(
            TKey key)
        {
            if (key is null)
                return default;
            return TryGetValue(key, out var value1)
                ? value1 : StringToValue(KeyToString(key));
        }


        /* privates */


        private static string _escape(
            string value)
        {
            return value
                .Replace("\\", "\\\\")
                .Replace("=", "\\=")
                .Replace(";", "\\;");
        }


        private static string _unescape(
            string value)
        {
            var sb1 = new StringBuilder(value.Length);
            bool escape1 = false;
            foreach (char ch1 in value)
            {
                if (escape1)
                {
                    sb1.Append(ch1);
                    escape1 = false;
                }
                else if (ch1 == '\\')
                    escape1 = true;
                else
                    sb1.Append(ch1);
            }
            if (escape1)
                sb1.Append('\\');
            return sb1.ToString();
        }


        private static List<string> _splitUnescaped(
            string source,
            char separator,
            int maxParts = int.MaxValue)
        {
            var list1 = new List<string>();
            var sb1 = new StringBuilder();
            bool escape1 = false;
            foreach (char ch1 in source)
            {
                if (list1.Count + 1 >= maxParts)
                {
                    sb1.Append(ch1);
                    continue;
                }
                if (escape1)
                {
                    sb1.Append('\\').Append(ch1);
                    escape1 = false;
                }
                else if (ch1 == '\\')
                    escape1 = true;
                else if (ch1 == separator)
                {
                    list1.Add(sb1.ToString());
                    sb1.Clear();
                }
                else
                    sb1.Append(ch1);
            }
            if (escape1)
                sb1.Append('\\');
            list1.Add(sb1.ToString());
            return list1;
        }

    }

}
