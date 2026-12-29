// rev 2026-12-28

using Microsoft.Extensions.Caching.Memory;

namespace Ans.Net10.Common
{

    /// <summary>
    /// Предоставляет потокобезопасные методы для учета попыток и ограничения частоты операций
    /// с фиксированным временным окном на базе <see cref="IMemoryCache"/>.
    /// </summary>
    /// <remarks>
    /// В отличие от скользящего кэширования, время жизни окна (<c>windowDuration</c>) фиксируется 
    /// один раз при первой попытке и не продлевается при последующих обращениях до истечения окна.
    /// </remarks>
    public static class SuppRateLimit
    {

        private const int STRIPE_COUNT = 32;
        private static readonly Lock[] _stripes = _createStripes();


        /* functions */


        /// <summary>
        /// Возвращает текущее количество зафиксированных попыток по указанному ключу.
        /// </summary>
        /// <param name="cache">Экземпляр кэша в памяти <see cref="IMemoryCache"/>.</param>
        /// <param name="cacheKey">Уникальный ключ счетчика попыток.</param>
        /// <returns>Количество попыток в текущем активном окне либо <c>0</c>, если записей нет или окно истекло.</returns>
        /// <exception cref="ArgumentNullException">Вызывается, если <paramref name="cache"/> равен <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">Вызывается, если <paramref name="cacheKey"/> пуст или состоит из пробелов.</exception>
        public static int GetCount(
            IMemoryCache cache,
            string cacheKey)
        {
            ArgumentNullException.ThrowIfNull(cache);
            ArgumentException.ThrowIfNullOrWhiteSpace(cacheKey);

            using (_getStripe(cacheKey).EnterScope())
            {
                return cache.TryGetValue<CounterBox>(cacheKey, out var box1) && box1 is not null
                    ? box1.Count
                    : 0;
            }
        }


        /// <summary>
        /// Атомарно увеличивает счетчик попыток на 1 и возвращает новое значение.
        /// </summary>
        /// <param name="cache">Экземпляр кэша в памяти <see cref="IMemoryCache"/>.</param>
        /// <param name="cacheKey">Уникальный ключ счетчика попыток.</param>
        /// <param name="windowDuration">Длительность фиксированного временного окна.</param>
        /// <returns>Актуальное количество попыток после увеличения.</returns>
        /// <exception cref="ArgumentNullException">Вызывается, если <paramref name="cache"/> равен <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">Вызывается, если <paramref name="cacheKey"/> пуст или состоит из пробелов.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Вызывается, если <paramref name="windowDuration"/> меньше или равен нулю.</exception>
        public static int Increment(
            IMemoryCache cache,
            string cacheKey,
            TimeSpan windowDuration)
        {
            ArgumentNullException.ThrowIfNull(cache);
            ArgumentException.ThrowIfNullOrWhiteSpace(cacheKey);
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(windowDuration, TimeSpan.Zero);

            using (_getStripe(cacheKey).EnterScope())
            {
                if (!cache.TryGetValue<CounterBox>(cacheKey, out var box1) || box1 is null)
                {
                    box1 = new CounterBox();
                    cache.Set(cacheKey, box1, new MemoryCacheEntryOptions
                    {
                        AbsoluteExpirationRelativeToNow = windowDuration
                    });
                }

                return ++box1.Count;
            }
        }


        /// <summary>
        /// Атомарно проверяет лимит попыток и, если лимит еще не достигнут, увеличивает счетчик на 1.
        /// </summary>
        /// <param name="cache">Экземпляр кэша в памяти <see cref="IMemoryCache"/>.</param>
        /// <param name="cacheKey">Уникальный ключ счетчика попыток.</param>
        /// <param name="maxAttempts">Максимально допустимое количество попыток в пределах одного окна (минимум <c>1</c>).</param>
        /// <param name="windowDuration">Длительность фиксированного временного окна.</param>
        /// <returns>
        /// <see langword="true"/>, если лимит уже исчерпан (операция должна быть отклонена); 
        /// иначе — <see langword="false"/> (попытка засчитана).
        /// </returns>
        /// <exception cref="ArgumentNullException">Вызывается, если <paramref name="cache"/> равен <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">Вызывается, если <paramref name="cacheKey"/> пуст или состоит из пробелов.</exception>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Вызывается, если <paramref name="maxAttempts"/> меньше <c>1</c> или <paramref name="windowDuration"/> меньше или равен нулю.
        /// </exception>
        public static bool IsExceededAndIncrement(
            IMemoryCache cache,
            string cacheKey,
            int maxAttempts,
            TimeSpan windowDuration)
        {
            ArgumentNullException.ThrowIfNull(cache);
            ArgumentException.ThrowIfNullOrWhiteSpace(cacheKey);
            ArgumentOutOfRangeException.ThrowIfLessThan(maxAttempts, 1);
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(windowDuration, TimeSpan.Zero);

            using (_getStripe(cacheKey).EnterScope())
            {
                if (cache.TryGetValue<CounterBox>(cacheKey, out var box1) && box1 is not null)
                {
                    if (box1.Count >= maxAttempts)
                        return true;

                    box1.Count++;
                    return false;
                }

                var newBox1 = new CounterBox { Count = 1 };
                cache.Set(cacheKey, newBox1, new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = windowDuration
                });
                return false;
            }
        }


        /* methods */


        /// <summary>
        /// Сбрасывает счетчик попыток по указанному ключу (например, после успешной аутентификации).
        /// </summary>
        /// <param name="cache">Экземпляр кэша в памяти <see cref="IMemoryCache"/>.</param>
        /// <param name="cacheKey">Уникальный ключ счетчика попыток.</param>
        /// <exception cref="ArgumentNullException">Вызывается, если <paramref name="cache"/> равен <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">Вызывается, если <paramref name="cacheKey"/> пуст или состоит из пробелов.</exception>
        public static void Reset(
            IMemoryCache cache,
            string cacheKey)
        {
            ArgumentNullException.ThrowIfNull(cache);
            ArgumentException.ThrowIfNullOrWhiteSpace(cacheKey);

            using (_getStripe(cacheKey).EnterScope())
            {
                cache.Remove(cacheKey);
            }
        }


        /* privates */


        private static Lock[] _createStripes()
        {
            var stripes1 = new Lock[STRIPE_COUNT];
            for (int i = 0; i < STRIPE_COUNT; i++)
                stripes1[i] = new Lock();
            return stripes1;
        }


        private static Lock _getStripe(
            string cacheKey)
        {
            var idx1 = (uint)cacheKey.GetHashCode(StringComparison.Ordinal) % STRIPE_COUNT;
            return _stripes[idx1];
        }


        /* private classes */


        private sealed class CounterBox
        {
            public int Count;
        }

    }

}
