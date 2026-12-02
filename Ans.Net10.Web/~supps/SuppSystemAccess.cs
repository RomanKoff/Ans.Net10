// rev 2026-12-02

using Ans.Net10.Common;

namespace Ans.Net10.Web
{

    /// <summary>
    /// Предоставляет криптографические методы генерации и проверки персональных ключей системного доступа (PBKDF2-SHA256).
    /// </summary>
    public static class SuppSystemAccess
    {

        /// <summary>
        /// Генерирует криптостойкий случайный персональный ключ доступа в формате URL-safe Base64.
        /// </summary>
        /// <param name="byteLength">Длина случайной последовательности в байтах (по умолчанию <c>24</c>).</param>
        /// <returns>Строка сгенерированного ключа доступа.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Вызывается, если <paramref name="byteLength"/> меньше 16.</exception>
        public static string GenerateKey(
            int byteLength = 24)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(byteLength, 16);
            return SuppCrypto.GenerateApiToken(byteLength);
        }


        /// <summary>
        /// Вычисляет необратимый криптографический хэш PBKDF2-SHA256 для указанного ключа доступа.
        /// </summary>
        /// <param name="key">Исходный ключ доступа.</param>
        /// <returns>Строка хэша в формате <c>&lt;salt&gt;.&lt;hash&gt;</c>.</returns>
        /// <exception cref="ArgumentException">Вызывается, если ключ пустой или состоит из пробелов.</exception>
        public static string HashKey(
            string key)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(key);
            return SuppCrypto.HashPassword(key);
        }


        /// <summary>
        /// Выполняет безопасную проверку соответствия введенного ключа сохраненному хэшу PBKDF2-SHA256.
        /// </summary>
        /// <param name="key">Проверяемый ключ доступа.</param>
        /// <param name="storedHash">Сохраненная строка хэша из конфигурации.</param>
        /// <returns><see langword="true"/>, если ключ соответствует хэшу; иначе — <see langword="false"/>.</returns>
        public static bool VerifyKey(
            string? key,
            string? storedHash)
        {
            if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(storedHash))
                return false;

            return SuppCrypto.VerifyPassword(key, storedHash);
        }

    }

}
