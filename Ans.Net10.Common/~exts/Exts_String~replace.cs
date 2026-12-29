// rev 2026-12-28

using System.Collections.Frozen;
using System.Text;
using System.Text.RegularExpressions;

namespace Ans.Net10.Common
{

    public static partial class Exts_String
    {

        [GeneratedRegex(@"#([\w\d]+)")]
        private static partial Regex _DEFAULT_HASHTAG_REGEX();


        /* functions */


        /// <summary>
        /// Производит замену одной подстроки на другую рекурсивно до тех пор, пока заменяемая подстрока полностью не исчезнет из текста.
        /// </summary>
        /// <param name="instance">Исходная строка для обработки. Допускает значение <see langword="null"/>.</param>
        /// <param name="oldValue">Подстрока, которую необходимо найти и заменить.</param>
        /// <param name="newValue">Подстрока, на которую производится замена.</param>
        /// <returns>Результирующая строка после выполнения всех этапов рекурсивных замен.</returns>
        public static string GetReplaceRecursively(
            this string? instance,
            string oldValue,
            string newValue)
        {
            if (string.IsNullOrEmpty(instance) || string.IsNullOrEmpty(oldValue))
                return instance ?? string.Empty;
            if (newValue is not null && newValue.Contains(oldValue))
                return instance.Replace(oldValue, newValue);
            var sb1 = new StringBuilder(instance);
            int len1;
            do
            {
                len1 = sb1.Length;
                sb1.Replace(oldValue, newValue);
            }
            while (sb1.Length != len1);
            return sb1.ToString();
        }


        /// <summary>
        /// Производит массовую замену подстрок на основе переданного словаря соответствий только для чтения.
        /// </summary>
        /// <param name="instance">Исходная строка для обработки.</param>
        /// <param name="dict">Словарь соответствий, где ключом является заменяемый фрагмент, а значением — новая подстрока. Допускает значение <see langword="null"/>.</param>
        /// <returns>Строка со всеми выполненными пакетными заменами.</returns>
        public static string ReplaceFromDict(
            this string instance,
            IReadOnlyDictionary<string, string>? dict)
        {
            if (string.IsNullOrEmpty(instance) || dict is null || dict.Count == 0)
                return instance;
            var sb1 = new StringBuilder(instance);
            foreach (var (key1, value1) in dict)
                if (!string.IsNullOrEmpty(key1))
                    sb1.Replace(key1, value1);
            return sb1.ToString();
        }


        /// <summary>
        /// Производит массовую замену подстрок на основе переданного словаря соответствий.
        /// </summary>
        /// <param name="instance">Исходная строка для обработки.</param>
        /// <param name="dict">Словарь соответствий, где ключом является заменяемый фрагмент, а значением — новая подстрока.</param>
        /// <returns>Строка со всеми выполненными пакетными заменами.</returns>
        public static string ReplaceFromDict(
            this string instance,
            Dictionary<string, string>? dict)
            => instance.ReplaceFromDict((IReadOnlyDictionary<string, string>?)dict);


        /// <summary>
        /// Производит высокопроизводительную массовую замену подстрок на основе переданного замороженного словаря соответствий.
        /// </summary>
        /// <remarks>
        /// Рекомендуется использовать в критичных к производительности участках кода (например, в типографике) 
        /// совместно со статическими реестрами <see cref="FrozenDictionary{TKey, TValue}"/>.
        /// </remarks>
        /// <param name="instance">Исходная строка для обработки. Допускает значение <see langword="null"/>.</param>
        /// <param name="dict">Замороженный словарь соответствий, оптимизированный компилятором для быстрого поиска ключей.</param>
        /// <returns>
        /// Строка со всеми выполненными пакетными заменами. Если исходная строка пуста или словарь равен <see langword="null"/>, 
        /// возвращается исходное значение.
        /// </returns>
        public static string ReplaceFromDict(
            this string instance,
            FrozenDictionary<string, string>? dict)
            => instance.ReplaceFromDict((IReadOnlyDictionary<string, string>?)dict);


        /// <summary>
        /// Возвращает альтернативную строку, если исходная строка полностью эквивалентна сравниваемой. В противном случае возвращает оригинал.
        /// </summary>
        /// <param name="instance">Исходная строка для проверки.</param>
        /// <param name="compared">Строка, с которой производится проверка на точное равенство.</param>
        /// <param name="newest">Новая строка, возвращаемая в случае успешного совпадения.</param>
        /// <returns>Результат условной эквивалентной замены строки.</returns>
        public static string ReplaceIfEqual(
            this string instance,
            string compared,
            string newest)
        {
            return instance == compared
                ? newest : instance;
        }


        /// <summary>
        /// Заменяет символы, соответствующие заданному символьному паттерну (с поддержкой диапазонов <c>a-z</c>, <c>0-9</c> и отрицания <c>^...</c>), заданной строкой-маской.
        /// </summary>
        /// <param name="instance">Исходная строка для сканирования символов.</param>
        /// <param name="mask">Строка-маска, вставляемая вместо каждого обнаруженного целевого символа.</param>
        /// <param name="charsPattern">Символьный паттерн (например, <c>"123"</c>, <c>"0-9"</c> или <c>"^0-9a-z"</c>).</param>
        /// <returns>Строка, в которой все целевые символы заменены на маску.</returns>
        public static string ReplaceByChars(
            this string instance,
            string mask,
            string? charsPattern)
        {
            if (string.IsNullOrEmpty(instance) || string.IsNullOrEmpty(charsPattern))
                return instance;
            var patternSpan1 = charsPattern.AsSpan();
            bool negate1 = patternSpan1[0] == '^';
            if (negate1)
                patternSpan1 = patternSpan1[1..];
            if (patternSpan1.IsEmpty)
                return instance;
            var sb1 = new StringBuilder(instance.Length);
            foreach (var c1 in instance)
            {
                bool matched1 = _matchesCharPattern(c1, patternSpan1);
                if (negate1 ? !matched1 : matched1)
                    sb1.Append(mask);
                else
                    sb1.Append(c1);
            }
            return sb1.ToString();
        }


        /// <summary>
        /// Заменяет любые символы из указанного диапазона заданной строкой-маской. Высокопроизводительная перегрузка без аллокаций.
        /// </summary>
        /// <param name="instance">Исходная строка для сканирования символов.</param>
        /// <param name="mask">Строка-маска, вставляемая вместо каждого обнаруженного целевого символа.</param>
        /// <param name="chars">Диапазон памяти <see cref="ReadOnlySpan{Char}"/> заменяемых символов.</param>
        /// <returns>Строка, в которой целевые символы из диапазона заменены маской.</returns>
        public static string ReplaceByChars(
            this string instance,
            string mask,
            params ReadOnlySpan<char> chars)
        {
            if (string.IsNullOrEmpty(instance) || chars.IsEmpty)
                return instance;
            return _replaceByChars(instance, mask, chars);
        }


        /// <summary>
        /// Производит замену хэштегов в строке на основе переданного словаря соответствий имен и их подстановок.
        /// </summary>
        /// <param name="instance">Исходная строка, содержащая хэштеги.</param>
        /// <param name="dictionary">Словарь соответствия чистых имен хэштегов (без знака префикса) и их полных текстовых замен.</param>
        /// <param name="marker">Символ-префикс разметки хэштега. По умолчанию равен <c>'#'</c>.</param>
        /// <returns>Строка с выполненными заменами найденных хэштегов.</returns>
        public static string ReplaceHashtagsFromDict(
            this string instance,
            IReadOnlyDictionary<string, string>? dictionary,
            char marker = '#')
        {
            if (string.IsNullOrEmpty(instance) || dictionary is null || dictionary.Count == 0)
                return instance;
            if (marker == '#')
            {
                return _DEFAULT_HASHTAG_REGEX().Replace(instance, x =>
                {
                    var hash1 = x.Groups[1].Value;
                    return dictionary.TryGetValue(hash1, out var replacement1)
                        ? replacement1 : x.Value;
                });
            }
            string marker1 = Regex.Escape(marker.ToString());
            return Regex.Replace(
                instance,
                $"{marker1}([\\w\\d]+)",
                x =>
                {
                    var hash1 = x.Groups[1].Value;
                    return dictionary.TryGetValue(hash1, out var replacement1)
                        ? replacement1 : x.Value;
                },
                RegexOptions.None,
                TimeSpan.FromMilliseconds(250));
        }


        /// <summary>
        /// Находит непрерывно повторяющуюся строку-маску в НАЧАЛЕ строки и заменяет все её вхождения указанной альтернативной подстрокой.
        /// </summary>
        /// <param name="instance">Исходная строка для анализа.</param>
        /// <param name="mask">Повторяющаяся подстрока-маска, непрерывную цепочку которой нужно локализовать в самом начале.</param>
        /// <param name="replacement">Опциональная строка, на которую заменяется каждое изолированное вхождение маски.</param>
        /// <returns>Результирующая строка с заменой серии масок в начале текста.</returns>
        public static string ReplaceStart(
            this string instance,
            string mask,
            string? replacement = null)
        {
            if (string.IsNullOrEmpty(instance) || string.IsNullOrEmpty(mask))
                return instance;
            int sourceLen1 = instance.Length;
            int maskLen1 = mask.Length;
            int curr1 = 0;
            var sourceSpan1 = instance.AsSpan();
            var maskSpan1 = mask.AsSpan();
            while (curr1 + maskLen1 <= sourceLen1
                && sourceSpan1.Slice(curr1, maskLen1).SequenceEqual(maskSpan1))
                curr1 += maskLen1;
            if (curr1 == 0)
                return instance;
            int repeats1 = curr1 / maskLen1;
            var sb1 = new StringBuilder(sourceLen1 + (repeats1 * (replacement?.Length ?? 0)));
            if (!string.IsNullOrEmpty(replacement))
                for (int i1 = 0; i1 < repeats1; i1++)
                    sb1.Append(replacement);
            sb1.Append(sourceSpan1[curr1..]);
            return sb1.ToString();
        }


        /// <summary>
        /// Находит непрерывно повторяющуюся строку-маску в КОНЦЕ строки и заменяет все её вхождения указанной альтернативной подстрокой.
        /// </summary>
        /// <param name="instance">Исходная строка для анализа.</param>
        /// <param name="mask">Повторяющаяся подстрока-маска, непрерывную цепочку которой нужно локализовать в самом конце.</param>
        /// <param name="replacement">Опциональная строка, на которую заменяется каждое изолированное вхождение маски.</param>
        /// <returns>Результирующая строка с заменой серии масок в конце текста.</returns>
        public static string ReplaceEnd(
            this string instance,
            string mask,
            string? replacement = null)
        {
            if (string.IsNullOrEmpty(instance) || string.IsNullOrEmpty(mask))
                return instance;
            int sourceLen1 = instance.Length;
            int maskLen1 = mask.Length;
            int curr1 = sourceLen1;
            var sourceSpan1 = instance.AsSpan();
            var maskSpan1 = mask.AsSpan();
            while (curr1 - maskLen1 >= 0
                && sourceSpan1.Slice(curr1 - maskLen1, maskLen1).SequenceEqual(maskSpan1))
                curr1 -= maskLen1;
            if (curr1 == sourceLen1)
                return instance;
            int repeats1 = (sourceLen1 - curr1) / maskLen1;
            var sb1 = new StringBuilder(curr1 + (repeats1 * (replacement?.Length ?? 0)));
            sb1.Append(sourceSpan1[..curr1]);
            if (!string.IsNullOrEmpty(replacement))
                for (int i1 = 0; i1 < repeats1; i1++)
                    sb1.Append(replacement);
            return sb1.ToString();
        }


        /* privates */


        private static string _replaceByChars(
            string instance,
            string mask,
            ReadOnlySpan<char> chars)
        {
            var sb1 = new StringBuilder(instance.Length);
            foreach (var c1 in instance)
                if (chars.Contains(c1))
                    sb1.Append(mask);
                else
                    sb1.Append(c1);
            return sb1.ToString();
        }


        private static bool _matchesCharPattern(
            char ch,
            ReadOnlySpan<char> pattern)
        {
            int i1 = 0;
            while (i1 < pattern.Length)
            {
                if (i1 + 2 < pattern.Length && pattern[i1 + 1] == '-')
                {
                    char start1 = pattern[i1];
                    char end1 = pattern[i1 + 2];
                    if (start1 <= end1 ? (ch >= start1 && ch <= end1) : (ch >= end1 && ch <= start1))
                        return true;
                    i1 += 3;
                }
                else
                {
                    if (ch == pattern[i1])
                        return true;
                    i1++;
                }
            }
            return false;
        }

    }

}
