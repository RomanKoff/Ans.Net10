namespace Ans.Net10.Codegen.Schema
{

    /// <summary>
    /// Содержит системные константы и базовые регулярные выражения для разбора схемы генерации.
    /// </summary>
    public static class _Consts
    {
        /// <summary>
        /// Целевое пространство имен XML-схемы.
        /// </summary>
        public const string TARGET_NAMESPACE = "urn:ans:net10:codegen:schema";

        /// <summary>
        /// Регулярное выражение для проверки стандартных имен.
        /// </summary>
        public const string REGEX_NAME = @"^([a-zA-Zа-яА-ЯёЁ0-9_\-\.]+)$";

        /// <summary>
        /// Регулярное выражение для проверки программных идентификаторов в PascalCase.
        /// </summary>
        public const string REGEX_VARNAME = @"^([A-Z_][0-9a-zA-Z_]+)$";

        /// <summary>
        /// Регулярное выражение для проверки адресов электронной почты.
        /// </summary>
        public const string REGEX_EMAIL = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";
    }



    /// <summary>
    /// Определяет структурный тип сущности в схеме данных.
    /// </summary>
    public enum SchemaEntityType
    {
        /// <summary>
        /// Обычная плоская таблица.
        /// </summary>
        Normal,

        /// <summary>
        /// Иерархическая древовидная таблица с самоссылкой.
        /// </summary>
        Tree,

        /// <summary>
        /// Таблица с явным порядком сортировки элементов.
        /// </summary>
        Ordered
    }



    /// <summary>
    /// Определяет действие перехода после успешного создания записи.
    /// </summary>
    public enum SchemaAfterAddAction
    {
        /// <summary>
        /// Переход к списку записей.
        /// </summary>
        List,

        /// <summary>
        /// Переход к редактированию созданной записи.
        /// </summary>
        Edit
    }



    /// <summary>
    /// Определяет поддерживаемые прикладные типы свойств сущности.
    /// </summary>
    public enum SchemaPropertyType
    {
        /// <summary>
        /// Строка до 50 символов.
        /// </summary>
        Text50,

        /// <summary>
        /// Строка до 100 символов.
        /// </summary>
        Text100,

        /// <summary>
        /// Строка до 250 символов.
        /// </summary>
        Text250,

        /// <summary>
        /// Строка до 400 символов.
        /// </summary>
        Text400,

        /// <summary>
        /// Многострочный текст.
        /// </summary>
        Memo,

        /// <summary>
        /// Наименование или заголовок.
        /// </summary>
        Name,

        /// <summary>
        /// Системный идентификатор.
        /// </summary>
        Varname,

        /// <summary>
        /// Адрес электронной почты.
        /// </summary>
        Email,

        /// <summary>
        /// Целое 32-битное число.
        /// </summary>
        Int,

        /// <summary>
        /// Целое 64-битное число.
        /// </summary>
        Long,

        /// <summary>
        /// Число с плавающей точкой одинарной точности.
        /// </summary>
        Float,

        /// <summary>
        /// Число с плавающей точкой двойной точности.
        /// </summary>
        Double,

        /// <summary>
        /// Десятичное число фиксированной точности.
        /// </summary>
        Decimal,

        /// <summary>
        /// Дата и время без часового пояса (timestamp without time zone).
        /// </summary>
        DateTimeLocal,

        /// <summary>
        /// Дата и время в формате UTC (timestamp with time zone).
        /// </summary>
        DateTimeUtc,

        /// <summary>
        /// Календарная дата без времени.
        /// </summary>
        DateOnly,

        /// <summary>
        /// Время суток без даты.
        /// </summary>
        TimeOnly,

        /// <summary>
        /// Логическое значение.
        /// </summary>
        Bool,

        /// <summary>
        /// Перечисление (целочисленный код).
        /// </summary>
        Enum,

        /// <summary>
        /// Набор строковых ключей с разделителем.
        /// </summary>
        Set,

        /// <summary>
        /// Внешний ключ на другую сущность.
        /// </summary>
        Reference,

        /// <summary>
        /// Глобальный уникальный идентификатор (UUID).
        /// </summary>
        Guid,

        /// <summary>
        /// Структурированные данные JSON (jsonb).
        /// </summary>
        Json,

        /// <summary>
        /// Текст неограниченной длины.
        /// </summary>
        Text
    }



    /// <summary>
    /// Определяет режим обязательности и уникальности свойства сущности.
    /// </summary>
    public enum SchemaPropertyMode
    {
        /// <summary>
        /// Обычное необязательное поле.
        /// </summary>
        Normal,

        /// <summary>
        /// Обязательное для заполнения поле.
        /// </summary>
        Required,

        /// <summary>
        /// Уникальное значение в пределах владельца (или всей таблицы для главной сущности).
        /// </summary>
        Unique,

        /// <summary>
        /// Абсолютно уникальное значение по всей таблице.
        /// </summary>
        AbsoluteUnique
    }



    /// <summary>
    /// Определяет режим визуального отображения реестра в интерфейсе.
    /// </summary>
    public enum SchemaRegistryMode
    {
        /// <summary>
        /// Автоматический выбор компонента.
        /// </summary>
        Auto,

        /// <summary>
        /// Группа переключателей или флажков.
        /// </summary>
        Inputs,

        /// <summary>
        /// Выпадающий список выбора.
        /// </summary>
        Select
    }

}
