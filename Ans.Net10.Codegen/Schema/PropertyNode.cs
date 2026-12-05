using Ans.Net10.Common;
using System.Xml.Linq;

namespace Ans.Net10.Codegen.Schema
{

    /// <summary>
    /// Представляет метаданные свойства (поля) сущности в графе схемы генерации.
    /// </summary>
    public sealed class PropertyNode
    {

        /* properties */


        /// <summary>
        /// Разрешенный узел целевой сущности в графе.
        /// </summary>
        public EntityNode? ReferenceEntity { get; set; }


        /// <summary>
        /// Функция инициализации значения по умолчанию в SQL.
        /// </summary>
        public string? FuncSql { get; set; }


        /* readonly properties */


        /// <summary>
        /// Программное имя свойства (с суффиксом <c>Ptr</c> для внешних ключей).
        /// </summary>
        public string Name { get; private set; } = string.Empty;


        /// <summary>
        /// Прикладной тип свойства из схемы.
        /// </summary>
        public SchemaPropertyType PropertyType { get; private set; }


        /// <summary>
        /// Режим обязательности и уникальности свойства.
        /// </summary>
        public SchemaPropertyMode Mode { get; private set; }


        /// <summary>
        /// Полный отображаемый заголовок поля.
        /// </summary>
        public string? Title { get; private set; }


        /// <summary>
        /// Краткий заголовок для колонок таблиц.
        /// </summary>
        public string? ShortTitle { get; private set; }


        /// <summary>
        /// Подробное описание или подсказка к полю.
        /// </summary>
        public string? Description { get; private set; }


        /// <summary>
        /// Пример заполнения поля.
        /// </summary>
        public string? Sample { get; private set; }


        /// <summary>
        /// Ссылка на справочный раздел.
        /// </summary>
        public string? HelpLink { get; private set; }


        /// <summary>
        /// Правило отображения подчиненных записей (<c>Таблица:Поле</c>).
        /// </summary>
        public string? ShowSlaves { get; private set; }


        /// <summary>
        /// Флаги скрытия поля на экранах (<c>l</c>, <c>a</c>, <c>e</c>, <c>d</c>).
        /// </summary>
        public string? Hide { get; private set; }


        /// <summary>
        /// Флаги запрета редактирования (<c>a</c>, <c>e</c>).
        /// </summary>
        public string? Readonly { get; private set; }


        /// <summary>
        /// Признак автоматической загрузки связанной сущности (<c>Include</c>).
        /// </summary>
        public bool IsRefIncluding { get; private set; }


        /// <summary>
        /// Выражение инициализации поля при открытии формы создания.
        /// </summary>
        public string? FuncInitAdd { get; private set; }


        /// <summary>
        /// Выражение вычисления значения перед созданием записи.
        /// </summary>
        public string? FuncAdd { get; private set; }


        /// <summary>
        /// Выражение вычисления значения перед обновлением записи.
        /// </summary>
        public string? FuncEdit { get; private set; }


        /// <summary>
        /// Функция нормализации значения после ввода пользователем.
        /// </summary>
        public string? FuncFix { get; private set; }


        /// <summary>
        /// Функция декодирования значения перед редактированием.
        /// </summary>
        public string? FuncDecodeEdit { get; private set; }


        /// <summary>
        /// Функция декодирования значения перед просмотром.
        /// </summary>
        public string? FuncDecodeView { get; private set; }


        /// <summary>
        /// Функция кодирования значения перед сохранением в БД.
        /// </summary>
        public string? FuncEncodeSave { get; private set; }


        /// <summary>
        /// Внутреннее примечание разработчика.
        /// </summary>
        public string? Remark { get; private set; }


        /// <summary>
        /// Признак системного (служебного) поля.
        /// </summary>
        public bool IsSystem { get; private set; }


        /// <summary>
        /// Базовый тип данных в C# без учета модификатора допуска <c>null</c>.
        /// </summary>
        public string BaseCSharpType { get; private set; } = "string";


        /// <summary>
        /// Признак того, что тип является значимым (<c>struct</c>).
        /// </summary>
        public bool IsValueType { get; private set; }


        /// <summary>
        /// Признак допуска значения <c>null</c> в C# и БД.
        /// </summary>
        public bool IsNullable { get; private set; }


        /// <summary>
        /// Признак обязательности заполнения поля.
        /// </summary>
        public bool IsRequired
            => Mode != SchemaPropertyMode.Normal;


        /// <summary>
        /// Признак уникальности значения поля.
        /// </summary>
        public bool IsUnique
            => Mode is SchemaPropertyMode.Unique or SchemaPropertyMode.AbsoluteUnique;


        /// <summary>
        /// Признак глобальной уникальности по всей таблице.
        /// </summary>
        public bool IsAbsoluteUnique
            => Mode == SchemaPropertyMode.AbsoluteUnique;


        /// <summary>
        /// Минимально допустимая длина строки.
        /// </summary>
        public int LengthMin { get; private set; }


        /// <summary>
        /// Максимально допустимая длина строки.
        /// </summary>
        public int LengthMax { get; private set; }


        /// <summary>
        /// Шаблон регулярного выражения для проверки формата.
        /// </summary>
        public string? RegexTemplate { get; private set; }


        /// <summary>
        /// Явный тип колонки в PostgreSQL (если отличается от стандартного).
        /// </summary>
        public string? PostgresColumnType { get; private set; }


        /// <summary>
        /// Признак многострочного текстового поля.
        /// </summary>
        public bool IsMultiline { get; private set; }


        /// <summary>
        /// Признак того, что свойство является перечислением.
        /// </summary>
        public bool IsEnum
            => PropertyType == SchemaPropertyType.Enum;


        /// <summary>
        /// Признак ссылки на глобальное перечисление схемы.
        /// </summary>
        public bool IsEnumGlobal { get; private set; }


        /// <summary>
        /// Имя типа перечисления.
        /// </summary>
        public string? EnumTypeName { get; private set; }


        /// <summary>
        /// Словарь элементов перечисления (<c>код -> имя</c>).
        /// </summary>
        public DictInt? EnumData { get; private set; }


        /// <summary>
        /// Словарь локализованных подписей перечисления (<c>код -> перевод</c>).
        /// </summary>
        public DictInt? EnumLocalization { get; private set; }


        /// <summary>
        /// Признак внешнего ключа на другую сущность.
        /// </summary>
        public bool IsReference
            => PropertyType == SchemaPropertyType.Reference;


        /// <summary>
        /// Программное имя целевой сущности (без суффикса <c>Ptr</c>).
        /// </summary>
        public string? ReferenceTarget { get; private set; }


        /// <summary>
        /// Имя вычисляемого текстового поля для <c>ListItemDto</c> (например, <c>UPDepClassTitle</c>).
        /// </summary>
        public string? ReferenceDisplayName { get; private set; }


        /// <summary>
        /// Скрывать поле в табличном списке.
        /// </summary>
        public bool HideOnList
            => Hide?.Contains('l') ?? false;


        /// <summary>
        /// Скрывать поле на форме создания.
        /// </summary>
        public bool HideOnAdd
            => Hide?.Contains('a') ?? false;


        /// <summary>
        /// Скрывать поле на форме редактирования.
        /// </summary>
        public bool HideOnEdit
            => Hide?.Contains('e') ?? false;


        /// <summary>
        /// Скрывать поле на форме просмотра и удаления.
        /// </summary>
        public bool HideOnDetails
            => Hide?.Contains('d') ?? false;


        /// <summary>
        /// Поле только для чтения при создании.
        /// </summary>
        public bool ReadonlyOnAdd
            => Readonly?.Contains('a') ?? false;


        /// <summary>
        /// Поле только для чтения при редактировании.
        /// </summary>
        public bool ReadonlyOnEdit
            => Readonly?.Contains('e') ?? false;


        /// <summary>
        /// Признак включения свойства в <c>ListItemDto</c>.
        /// </summary>
        public bool IsIncludedInListDto
            => !IsSystem && !HideOnList;


        /// <summary>
        /// Признак включения свойства в <c>EditDto</c>.
        /// </summary>
        public bool IsIncludedInEditDto
            => !IsSystem && !(HideOnAdd && HideOnEdit && !IsRequired);


        /// <summary>
        /// Полное объявление типа в C# с учетом модификатора допуска <c>null</c>.
        /// </summary>
        public string CSharpTypeDeclaration
            => IsNullable
                ? $"{BaseCSharpType}?"
                : BaseCSharpType;


        /// <summary>
        /// Инициализатор по умолчанию для обязательных строковых свойств в C#.
        /// </summary>
        public string CSharpDefaultInitializer
            => (!IsNullable && BaseCSharpType == "string")
                ? " = string.Empty;"
                : string.Empty;


        /* functions */


        /// <summary>
        /// Создает узел свойства на основе XML-элемента <c>&lt;property&gt;</c> и унаследованных метаданных <see cref="FaceNode"/>.
        /// </summary>
        /// <param name="el">XML-элемент свойства.</param>
        /// <param name="rawName">Исходное имя свойства из атрибута <c>name</c>.</param>
        /// <param name="commonFace">Глобальные метаданные отображения (если найдены по имени).</param>
        /// <returns>Инициализированный экземпляр <see cref="PropertyNode"/>.</returns>
        public static PropertyNode FromXml(
            XElement el,
            string rawName,
            FaceNode? commonFace)
        {
            var type1 = Enum.Parse<SchemaPropertyType>((string)el.Attribute("type")!);
            var mode1 = Enum.TryParse<SchemaPropertyMode>((string?)el.Attribute("mode"), out var m1)
                ? m1
                : SchemaPropertyMode.Normal;
            var prop1 = new PropertyNode
            {
                PropertyType = type1,
                Mode = mode1,
                Title = (string?)el.Attribute("title") ?? commonFace?.Title,
                ShortTitle = (string?)el.Attribute("short") ?? commonFace?.ShortTitle,
                Description = (string?)el.Attribute("description") ?? commonFace?.Description,
                Sample = (string?)el.Attribute("sample") ?? commonFace?.Sample,
                HelpLink = (string?)el.Attribute("link") ?? commonFace?.HelpLink,
                ShowSlaves = (string?)el.Attribute("show-slaves"),
                Hide = (string?)el.Attribute("hide"),
                Readonly = (string?)el.Attribute("readonly"),
                IsRefIncluding = (bool?)el.Attribute("ref-including") ?? true,
                FuncSql = (string?)el.Attribute("func-sql"),
                FuncInitAdd = (string?)el.Attribute("func-init-add") ?? (string?)el.Attribute("func-add"),
                FuncAdd = (string?)el.Attribute("func-add"),
                FuncEdit = (string?)el.Attribute("func-edit"),
                FuncFix = (string?)el.Attribute("func-fix"),
                FuncDecodeEdit = (string?)el.Attribute("func-decode-edit"),
                FuncDecodeView = (string?)el.Attribute("func-decode-view"),
                FuncEncodeSave = (string?)el.Attribute("func-encode-save"),
                Remark = (string?)el.Attribute("rem"),
                IsSystem = false
            };
            prop1._initialize(
                rawName,
                (int?)el.Attribute("length-min") ?? 0,
                (int?)el.Attribute("length-max") ?? 0,
                (string?)el.Attribute("regex"),
                (string?)el.Attribute("enum-data"),
                (string?)el.Attribute("enum-localization"),
                (bool?)el.Attribute("nullable"));
            return prop1;
        }


        /// <summary>
        /// Создает системное свойство внешнего ключа (<c>MasterPtr</c>, <c>ParentPtr</c> или целевой ключ <c>ManyRef</c>).
        /// </summary>
        public static PropertyNode CreateSystemReference(
            string rawName,
            string targetEntityName,
            bool isRequired)
        {
            var prop1 = new PropertyNode
            {
                PropertyType = SchemaPropertyType.Reference,
                Mode = isRequired ? SchemaPropertyMode.Required : SchemaPropertyMode.Normal,
                Hide = "laed",
                Readonly = "ae",
                IsRefIncluding = true,
                IsSystem = true
            };
            prop1._initialize(rawName, 0, 0, null, null, null, !isRequired);
            prop1.ReferenceTarget = targetEntityName;
            return prop1;
        }


        /// <summary>
        /// Создает системное целочисленное свойство (например, <c>Order</c>).
        /// </summary>
        public static PropertyNode CreateSystemInt(
            string name)
        {
            var prop1 = new PropertyNode
            {
                PropertyType = SchemaPropertyType.Int,
                Hide = "laed",
                FuncSql = "0",
                IsSystem = true
            };
            prop1._initialize(name, 0, 0, null, null, null, false);
            return prop1;
        }


        /// <summary>
        /// Создает системное поле даты и времени аудита в формате UTC.
        /// </summary>
        public static PropertyNode CreateSystemAuditDateTime(
            string name)
        {
            var prop1 = new PropertyNode
            {
                PropertyType = SchemaPropertyType.DateTimeUtc,
                Mode = SchemaPropertyMode.Required,
                Hide = "laed",
                Readonly = "ae",
                IsSystem = true
            };
            prop1._initialize(name, 0, 0, null, null, null, false);
            return prop1;
        }


        /// <summary>
        /// Создает системное строковое поле идентификатора пользователя аудита.
        /// </summary>
        public static PropertyNode CreateSystemAuditUser(
            string name,
            bool isRequired)
        {
            var prop1 = new PropertyNode
            {
                PropertyType = SchemaPropertyType.Text50,
                Mode = isRequired ? SchemaPropertyMode.Required : SchemaPropertyMode.Normal,
                Hide = "laed",
                Readonly = "ae",
                IsSystem = true
            };
            prop1._initialize(name, 0, 50, null, null, null, !isRequired);
            return prop1;
        }


        /* privates */


        private void _initialize(
            string rawName,
            int lengthMin,
            int lengthMax,
            string? regex,
            string? enumData,
            string? enumLoc,
            bool? explicitNullable)
        {
            if (PropertyType == SchemaPropertyType.Reference)
            {
                ReferenceTarget = rawName;
                Name = $"{rawName}Ptr";
                ReferenceDisplayName = $"{rawName}Title";
            }
            else
            {
                Name = rawName;
            }

            LengthMin = lengthMin;
            LengthMax = lengthMax;
            RegexTemplate = regex;

            switch (PropertyType)
            {
                case SchemaPropertyType.Text50:
                    BaseCSharpType = "string";
                    if (LengthMax == 0)
                        LengthMax = 50;
                    break;

                case SchemaPropertyType.Text100:
                    BaseCSharpType = "string";
                    if (LengthMax == 0)
                        LengthMax = 100;
                    break;

                case SchemaPropertyType.Text250:
                    BaseCSharpType = "string";
                    if (LengthMax == 0)
                        LengthMax = 250;
                    break;

                case SchemaPropertyType.Text400:
                    BaseCSharpType = "string";
                    if (LengthMax == 0)
                        LengthMax = 400;
                    break;

                case
                    SchemaPropertyType.Text or
                    SchemaPropertyType.Set:
                    BaseCSharpType = "string";
                    break;

                case SchemaPropertyType.Memo:
                    BaseCSharpType = "string";
                    IsMultiline = true;
                    break;

                case SchemaPropertyType.Json:
                    BaseCSharpType = "string";
                    PostgresColumnType = "jsonb";
                    break;

                case SchemaPropertyType.Name:
                    BaseCSharpType = "string";
                    if (LengthMax == 0)
                        LengthMax = 50;
                    RegexTemplate ??= _Consts.REGEX_NAME;
                    break;

                case SchemaPropertyType.Varname:
                    BaseCSharpType = "string";
                    if (LengthMax == 0)
                        LengthMax = 50;
                    RegexTemplate ??= _Consts.REGEX_VARNAME;
                    break;

                case SchemaPropertyType.Email:
                    BaseCSharpType = "string";
                    if (LengthMax == 0)
                        LengthMax = 50;
                    RegexTemplate ??= _Consts.REGEX_EMAIL;
                    break;

                case
                    SchemaPropertyType.Int or
                    SchemaPropertyType.Reference:
                    BaseCSharpType = "int";
                    IsValueType = true;
                    break;

                case SchemaPropertyType.Long:
                    BaseCSharpType = "long";
                    IsValueType = true;
                    break;

                case SchemaPropertyType.Float:
                    BaseCSharpType = "float";
                    IsValueType = true;
                    break;

                case SchemaPropertyType.Double:
                    BaseCSharpType = "double";
                    IsValueType = true;
                    break;

                case SchemaPropertyType.Decimal:
                    BaseCSharpType = "decimal";
                    IsValueType = true;
                    break;

                case SchemaPropertyType.Bool:
                    BaseCSharpType = "bool";
                    IsValueType = true;
                    break;

                case SchemaPropertyType.DateTimeLocal:
                    BaseCSharpType = "DateTime";
                    IsValueType = true;
                    PostgresColumnType = "timestamp without time zone";
                    break;

                case SchemaPropertyType.DateTimeUtc:
                    BaseCSharpType = "DateTime";
                    IsValueType = true;
                    break;

                case SchemaPropertyType.DateOnly:
                    BaseCSharpType = "DateOnly";
                    IsValueType = true;
                    break;

                case SchemaPropertyType.TimeOnly:
                    BaseCSharpType = "TimeOnly";
                    IsValueType = true;
                    break;

                case SchemaPropertyType.Guid:
                    BaseCSharpType = "Guid";
                    IsValueType = true;
                    break;

                case SchemaPropertyType.Enum:
                    BaseCSharpType = "int";
                    IsValueType = true;
                    if (!string.IsNullOrEmpty(enumData))
                    {
                        if (enumData.Contains('='))
                        {
                            EnumData = new DictInt(enumData);
                            EnumLocalization = new DictInt(enumLoc);
                        }
                        else
                        {
                            EnumTypeName = enumData;
                            IsEnumGlobal = true;
                        }
                    }
                    break;
            }

            IsNullable = !IsRequired && (explicitNullable ?? (BaseCSharpType == "string" || PropertyType
                is SchemaPropertyType.Reference
                or SchemaPropertyType.DateTimeLocal
                or SchemaPropertyType.DateTimeUtc
                or SchemaPropertyType.DateOnly
                or SchemaPropertyType.TimeOnly
                or SchemaPropertyType.Guid));
        }

    }

}
