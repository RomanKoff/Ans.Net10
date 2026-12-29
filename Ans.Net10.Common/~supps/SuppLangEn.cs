// rev 2026-12-29

using System.Collections.Frozen;
using System.Text;

namespace Ans.Net10.Common
{

    /// <summary>
    /// Вспомогательный класс для работы с английским языком и правилами грамматической плюрализации.
    /// </summary>
    public static class SuppLangEn
    {

        /// <summary>
        /// Возвращает грамматически корректную форму английского существительного в зависимости от числового значения.
        /// </summary>
        /// <param name="count">Количество элементов для анализа.</param>
        /// <param name="form1">Форма слова для единственного числа (например, <c>"apple"</c>).</param>
        /// <param name="formOther">Опциональная кастомная форма множественного числа. Если передано значение <see langword="null"/>, к форме <paramref name="form1"/> автоматически добавляется суффикс <c>"s"</c>.</param>
        /// <returns>Строка, содержащая корректную форму слова в зависимости от значения <paramref name="count"/>.</returns>
        public static string GetPlural(
            int count,
            string form1,
            string? formOther = null)
        {
            ArgumentNullException.ThrowIfNull(form1);
            return count == 1
                ? form1
                : formOther ?? $"{form1}s";
        }


        /// <summary>
        /// Возвращает грамматически корректную форму английского существительного, подставленную в указанный строковый шаблон.
        /// </summary>
        /// <param name="template">Шаблон форматирования (например, <c>"Found {0} {1}"</c>), где параметр <c>{0}</c> — число, а <c>{1}</c> — обработанное слово. Допускает значение <see langword="null"/>.</param>
        /// <param name="count">Количество элементов.</param>
        /// <param name="form1">Форма слова для единственного числа.</param>
        /// <param name="formOther">Опциональная форма множественного числа.</param>
        /// <returns>Форматированная по шаблону строка, либо <see cref="string.Empty"/>, если параметр <paramref name="template"/> пуст или равен <see langword="null"/>.</returns>
        public static string GetPlural(
            string? template,
            int count,
            string form1,
            string? formOther = null)
        {
            if (string.IsNullOrEmpty(template))
                return string.Empty;
            var s1 = GetPlural(count, form1, formOther);
            return string.Format(template, count, s1);
        }


        /// <summary>
        /// Переводит английское слово из единственного числа во множественное на основе комплексного анализа суффиксов, окончаний, исключений и заимствований
        /// (https://engblog.ru/app/uploads/2009/12/Plurals-in-English-table.pdf).
        /// </summary>
        /// <remarks>
        /// Метод учитывает неисчисляемые существительные, чередование гласных, суффиксы сложных слов через дефис, 
        /// а также специфические греческие и латинские формы (например, <c>"criterion"</c> в <c>"criteria"</c>, <c>"crisis"</c> в <c>"crises"</c>).
        /// </remarks>
        /// <param name="word">Исходное слово в единственном числе.</param>
        /// <returns>Слово во множественном числе с гарантированным сохранением исходного стиля регистра символов (нижний регистр, TitleCase или UPPERCASE).</returns>
        public static string ToPlural(
            string word)
        {
            if (string.IsNullOrWhiteSpace(word))
                return word;

            // Обработка сложных слов через дефис
            if (word.Contains('-'))
                return _getPluralizeHyphenatedWord(word);

            var lowerWord1 = word.ToLowerInvariant();

            // 1. Неисчисляемые и совпадающие формы
            if (_UNCOUNTABLE_AND_MATCHING.Contains(lowerWord1))
                return _getMatchCase(word, word);

            // 2. Стандартные исключения (существительные, изменяющиеся не по правилам)
            if (_IRREGULARS.TryGetValue(lowerWord1, out var irregular1))
                return _getMatchCase(word, irregular1);

            // 3. Исключения на -о и -f/-fe из таблицы
            if (_SPECIAL_O_EXCEPTIONS.TryGetValue(lowerWord1, out var oException1))
                return _getMatchCase(word, oException1);

            if (_SPECIAL_F_EXCEPTIONS.TryGetValue(lowerWord1, out var fException1))
                return _getMatchCase(word, fException1);

            // 4. Латинские и греческие заимствования
            if (_LATIN_US_TO_I.TryGetValue(lowerWord1, out var latinUs1))
                return _getMatchCase(word, latinUs1);

            if (_LATIN_A_TO_AE.TryGetValue(lowerWord1, out var latinA1))
                return _getMatchCase(word, latinA1);

            if (_LATIN_UM_TO_A.TryGetValue(lowerWord1, out var latinUm1))
                return _getMatchCase(word, latinUm1);

            if (_LATIN_EXIX_TO_CES.TryGetValue(lowerWord1, out var latinExIx1))
                return _getMatchCase(word, latinExIx1);

            if (_GREEK_IS_TO_ES.TryGetValue(lowerWord1, out var greekIs1))
                return _getMatchCase(word, greekIs1);

            if (_GREEK_ON_TO_A.TryGetValue(lowerWord1, out var greekOn1))
                return _getMatchCase(word, greekOn1);

            // 5. Правила суффиксов на основе окончаний (используем высокоэффективный Span)
            var span1 = lowerWord1.AsSpan();

            if (span1.EndsWith("ss")
                || span1.EndsWith("sh")
                || span1.EndsWith("ch")
                || span1.EndsWith("tch")
                || span1.EndsWith("x")
                || span1.EndsWith("z")
                || span1.EndsWith("s"))
                return _getMatchCase(word, $"{word}es");

            if (span1.EndsWith("y"))
            {
                if (span1.EndsWith("ay")
                    || span1.EndsWith("ey")
                    || span1.EndsWith("oy")
                    || span1.EndsWith("uy"))
                    return _getMatchCase(word, $"{word}s");
                return _getMatchCase(word, $"{word.AsSpan(0, word.Length - 1)}ies");
            }

            if (span1.EndsWith("o"))
                return _getMatchCase(word, $"{word}es");

            if (span1.EndsWith("fe"))
                return _getMatchCase(word, $"{word.AsSpan(0, word.Length - 2)}ves");

            if (span1.EndsWith("f"))
                return _getMatchCase(word, $"{word.AsSpan(0, word.Length - 1)}ves");

            return _getMatchCase(word, $"{word}s");
        }


        /// <summary>
        /// Переводит английское идентификаторное слово из единственного числа во множественное по строгому
        /// программистскому стандарту кодогенерации (без лингвистических исключений для <c>-f/-fe</c>,
        /// латинских/греческих заимствований и неисчисляемых форм: <c>"Ref"</c> в <c>"Refs"</c>,
        /// <c>"Media"</c> в <c>"Medias"</c>, <c>"Index"</c> в <c>"Indexes"</c>).
        /// </summary>
        /// <param name="word">Исходное слово в единственном числе.</param>
        /// <returns>Слово во множественном числе с сохранением регистра символов.</returns>
        public static string ToPluralStrict(
            string word)
        {
            if (string.IsNullOrWhiteSpace(word))
                return word;

            if (word.Contains('-'))
            {
                var parts1 = word.Split('-');
                parts1[^1] = ToPluralStrict(parts1[^1]);
                return string.Join("-", parts1);
            }

            return _applyRegularPluralSuffix(word, word.ToLowerInvariant());
        }


        /* naming styles */


        /// <summary>
        /// Преобразует идентификатор из любого стиля (<c>snake_case</c>, <c>kebab-case</c>, <c>camelCase</c>, <c>PascalCase</c>) в <c>PascalCase</c>.
        /// </summary>
        /// <param name="value">Исходный идентификатор.</param>
        /// <returns>Строка в стиле <c>PascalCase</c>.</returns>
        public static string ToPascalCase(
            string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return value;

            var tokens1 = _splitIdentifierTokens(value);
            if (tokens1.Count == 0)
                return string.Empty;

            var sb1 = new StringBuilder(value.Length);
            foreach (var token1 in tokens1)
            {
                sb1.Append(char.ToUpperInvariant(token1[0]));
                if (token1.Length > 1)
                    sb1.Append(token1[1..].ToLowerInvariant());
            }
            return sb1.ToString();
        }


        /// <summary>
        /// Преобразует идентификатор из любого стиля (<c>PascalCase</c>, <c>snake_case</c>, <c>kebab-case</c>) в <c>camelCase</c>.
        /// </summary>
        /// <param name="value">Исходный идентификатор.</param>
        /// <returns>Строка в стиле <c>camelCase</c>.</returns>
        public static string ToCamelCase(
            string value)
        {
            var pascal1 = ToPascalCase(value);
            if (string.IsNullOrEmpty(pascal1))
                return pascal1;

            return string.Create(pascal1.Length, pascal1, static (span1, state1) =>
            {
                state1.AsSpan().CopyTo(span1);
                span1[0] = char.ToLowerInvariant(span1[0]);
            });
        }


        /// <summary>
        /// Преобразует идентификатор из любого стиля (<c>PascalCase</c>, <c>camelCase</c>, <c>kebab-case</c>) в <c>snake_case</c>.
        /// </summary>
        /// <param name="value">Исходный идентификатор.</param>
        /// <returns>Строка в стиле <c>snake_case</c>.</returns>
        public static string ToSnakeCase(
            string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return value;

            var tokens1 = _splitIdentifierTokens(value);
            return string.Join("_", tokens1.Select(x => x.ToLowerInvariant()));
        }


        /// <summary>
        /// Преобразует идентификатор из любого стиля в <c>UPPER_SNAKE_CASE</c> (формат констант).
        /// </summary>
        /// <param name="value">Исходный идентификатор.</param>
        /// <returns>Строка в стиле <c>UPPER_SNAKE_CASE</c>.</returns>
        public static string ToUpperSnakeCase(
            string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return value;

            var tokens1 = _splitIdentifierTokens(value);
            return string.Join("_", tokens1.Select(x => x.ToUpperInvariant()));
        }


        /// <summary>
        /// Преобразует идентификатор из любого стиля (<c>PascalCase</c>, <c>camelCase</c>, <c>snake_case</c>) в <c>kebab-case</c>.
        /// </summary>
        /// <param name="value">Исходный идентификатор.</param>
        /// <returns>Строка в стиле <c>kebab-case</c>.</returns>
        public static string ToKebabCase(
            string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return value;

            var tokens1 = _splitIdentifierTokens(value);
            return string.Join("-", tokens1.Select(x => x.ToLowerInvariant()));
        }


        /* privates */


        private static string _getPluralizeHyphenatedWord(
            string word)
        {
            var a1 = word.Split('-');
            if (a1.Length == 0)
                return word;
            var s1 = a1[0].ToLowerInvariant();
            if (s1 == "man" || s1 == "woman")
            {
                a1[0] = ToPlural(a1[0]);
                a1[^1] = ToPlural(a1[^1]);
                return string.Join("-", a1);
            }
            if (a1.Length > 1
                && (a1[1].Equals("in", StringComparison.OrdinalIgnoreCase)
                || a1[1].Equals("by", StringComparison.OrdinalIgnoreCase)))
            {
                a1[0] = ToPlural(a1[0]);
                return string.Join("-", a1);
            }
            a1[^1] = ToPlural(a1[^1]);
            return string.Join("-", a1);
        }


        private static string _getMatchCase(
            string original,
            string result)
        {
            if (string.IsNullOrEmpty(original) || string.IsNullOrEmpty(result))
                return result;
            var isAllUpper1 = true;
            for (int i1 = 0; i1 < original.Length; i1++)
                if (char.IsLetter(original[i1]) && !char.IsUpper(original[i1]))
                {
                    isAllUpper1 = false;
                    break;
                }
            if (isAllUpper1)
                return result.ToUpperInvariant();
            if (char.IsUpper(original[0]))
                return string.Create(result.Length, result, static (span1, state1) =>
                {
                    state1.AsSpan().CopyTo(span1);
                    span1[0] = char.ToUpperInvariant(span1[0]);
                });
            return result;
        }


        private static string _applyRegularPluralSuffix(
            string word,
            string lowerWord)
        {
            var span1 = lowerWord.AsSpan();
            if (span1.EndsWith("ss")
                || span1.EndsWith("sh")
                || span1.EndsWith("ch")
                || span1.EndsWith("tch")
                || span1.EndsWith("x")
                || span1.EndsWith("z")
                || span1.EndsWith("s"))
                return _getMatchCase(word, $"{word}es");

            if (span1.EndsWith("y")
                && !span1.EndsWith("ay")
                && !span1.EndsWith("ey")
                && !span1.EndsWith("oy")
                && !span1.EndsWith("uy"))
                return _getMatchCase(word, $"{word.AsSpan(0, word.Length - 1)}ies");

            return _getMatchCase(word, $"{word}s");
        }


        private static List<string> _splitIdentifierTokens(
            string value)
        {
            List<string> tokens1 = [];
            var sb1 = new StringBuilder();

            for (int i1 = 0; i1 < value.Length; i1++)
            {
                var ch1 = value[i1];
                if (ch1 is '_' or '-' or ' ' or '.')
                {
                    if (sb1.Length > 0)
                    {
                        tokens1.Add(sb1.ToString());
                        sb1.Clear();
                    }
                    continue;
                }

                if (char.IsUpper(ch1) && sb1.Length > 0)
                {
                    var prev1 = value[i1 - 1];
                    var nextIsLower1 = i1 + 1 < value.Length && char.IsLower(value[i1 + 1]);
                    if (char.IsLower(prev1) || char.IsDigit(prev1) || (char.IsUpper(prev1) && nextIsLower1))
                    {
                        tokens1.Add(sb1.ToString());
                        sb1.Clear();
                    }
                }

                sb1.Append(ch1);
            }

            if (sb1.Length > 0)
                tokens1.Add(sb1.ToString());

            return tokens1;
        }


        /* privates data */


        private static readonly FrozenSet<string> _UNCOUNTABLE_AND_MATCHING = new string[]
        {
            "fish", "deer", "sheep", "trout", "swine", "aircraft", "means",
            "advice", "education", "hair", "information", "knowledge", "luck",
            "luggage", "money", "music", "news", "progress", "seaside", "shopping",
            "traffic", "trouble", "weather", "work"
        }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);


        private static readonly FrozenDictionary<string, string> _IRREGULARS = new Dictionary<string, string>
        {
            { "man", "men" },
            { "woman", "women" },
            { "child", "children" },
            { "ox", "oxen" },
            { "foot", "feet" },
            { "tooth", "teeth" },
            { "goose", "geese" },
            { "mouse", "mice" },
            { "louse", "lice" },
            { "brother", "brethren" }
        }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);


        private static readonly FrozenDictionary<string, string> _SPECIAL_O_EXCEPTIONS = new Dictionary<string, string>
        {
            { "piano", "pianos" },
            { "kilo", "kilos" },
            { "photo", "photos" },
            { "video", "videos" },
            { "flamingo", "flamingos" },
            { "volcano", "volcanos" }
        }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);


        private static readonly FrozenDictionary<string, string> _SPECIAL_F_EXCEPTIONS = new Dictionary<string, string>
        {
            { "chief", "chiefs" },
            { "roof", "roofs" },
            { "safe", "safes" },
            { "cliff", "cliffs" },
            { "belief", "beliefs" },
            { "scarf", "scarfs" },
            { "wharf", "wharfs" },
            { "dwarf", "dwarfs" },
            { "hoof", "hoofs" }
        }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);


        private static readonly FrozenDictionary<string, string> _LATIN_US_TO_I = new Dictionary<string, string>
        {
            { "stimulus", "stimuli" },
            { "genius", "genii" },
            { "syllabus", "syllabi" },
            { "radius", "radii" },
            { "cactus", "cacti" },
            { "nucleus", "nuclei" }
        }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);


        private static readonly FrozenDictionary<string, string> _LATIN_A_TO_AE = new Dictionary<string, string>
        {
            { "larva", "larvae" },
            { "alumna", "alumnae" },
            { "formula", "formulae" }
        }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);


        private static readonly FrozenDictionary<string, string> _LATIN_UM_TO_A = new Dictionary<string, string>
        {
            { "datum", "data" },
            { "curriculum", "curricula" },
            { "bacterium", "bacteria" },
            { "symposium", "symposia" },
            { "memorandum", "memoranda" },
            { "medium", "media" }
        }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);


        private static readonly FrozenDictionary<string, string> _LATIN_EXIX_TO_CES = new Dictionary<string, string>
        {
            { "index", "indices" },
            { "appendix", "appendices" },
            { "codex", "codices" }
        }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);


        private static readonly FrozenDictionary<string, string> _GREEK_IS_TO_ES = new Dictionary<string, string>
        {
            { "thesis", "theses" },
            { "crisis", "crises" },
            { "analysis", "analyses" }
        }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);


        private static readonly FrozenDictionary<string, string> _GREEK_ON_TO_A = new Dictionary<string, string>
        {
            { "criterion", "criteria" },
            { "phenomenon", "phenomena" }
        }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    }

}
