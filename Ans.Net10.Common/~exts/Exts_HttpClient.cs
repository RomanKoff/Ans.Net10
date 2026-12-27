// rev 2026-12-27

using Microsoft.Extensions.Caching.Hybrid;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Ans.Net10.Common
{

    /// <summary>
    /// Методы расширения для <see cref="HttpClient"/>, обеспечивающие асинхронное получение 
    /// и автоматическую десериализацию данных в форматах JSON, XML и GRID с поддержкой гибридного кэширования .NET 10.
    /// </summary>
    public static partial class Exts_HttpClient
    {

        /// <summary>
        /// Выполняет асинхронный GET-запрос с поддержкой современного гибридного кэширования <see cref="HybridCache"/> 
        /// и десериализует JSON-ответ в объект типа T. Безопасно обрабатывает сетевые сбои и ошибки парсинга.
        /// </summary>
        /// <typeparam name="T">Тип модели данных, в которую десериализуется ответ.</typeparam>
        /// <param name="client">Экземпляр HTTP-клиента, выполняющий запрос.</param>
        /// <param name="requestUri">Относительный или абсолютный URI целевого ресурса.</param>
        /// <param name="cache">Служба гибридного кэширования платформы .NET 10.</param>
        /// <param name="jsonOptions">Опциональные параметры конфигурации десериализации JSON.</param>
        /// <param name="cacheOptions">Опциональные параметры времени жизни и ограничений записи гибридного кэша.</param>
        /// <param name="encoding">Кастомная кодировка текста. Если <see langword="null"/> — используется стандартный UTF-8.</param>
        /// <param name="configureRequest">Опциональный делегат для кастомизации объекта <see cref="HttpRequestMessage"/> перед отправкой.</param>
        /// <param name="cancellationToken">Токен отмены асинхронной операции.</param>
        /// <returns>Объект ответа <see cref="WebApiResult{T}"/> с десериализованными данными из кэша или напрямую от API.</returns>
        /// <exception cref="ArgumentNullException">Вызывается, если <paramref name="client"/>, <paramref name="requestUri"/> или <paramref name="cache"/> равны <see langword="null"/>.</exception>
        public static Task<WebApiResult<T>> FetchJsonResultAsync<T>(
            this HttpClient client,
            string requestUri,
            HybridCache cache,
            JsonSerializerOptions? jsonOptions = null,
            HybridCacheEntryOptions? cacheOptions = null,
            Encoding? encoding = null,
            Action<HttpRequestMessage>? configureRequest = null,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(client);
            ArgumentNullException.ThrowIfNull(requestUri);
            ArgumentNullException.ThrowIfNull(cache);

            return _fetchCachedResultAsync(
                client,
                "json",
                requestUri,
                cache,
                encoding,
                cacheOptions,
                configureRequest,
                (bytes, _) => ValueTask.FromResult(
                    encoding is null || encoding.Equals(Encoding.UTF8)
                        ? SuppJson.GetObjectFromJsonSpan<T>(bytes, jsonOptions)
                        : SuppJson.GetObjectFromJsonString<T>(encoding.GetString(bytes), jsonOptions)),
                ex => ex is JsonException,
                cancellationToken);
        }


        /// <summary>
        /// (Source Gen) Выполняет асинхронный GET-запрос с поддержкой современного гибридного кэширования <see cref="HybridCache"/> 
        /// и десериализует JSON-ответ в объект типа <typeparamref name="T"/> без использования рантайм-рефлексии на основе сгенерированных метаданных. 
        /// Безопасно обрабатывает сетевые сбои и ошибки парсинга.
        /// </summary>
        /// <typeparam name="T">Тип модели данных, в которую десериализуется ответ.</typeparam>
        /// <param name="client">Экземпляр HTTP-клиента, выполняющий запрос.</param>
        /// <param name="requestUri">Относительный или абсолютный URI целевого ресурса.</param>
        /// <param name="cache">Служба гибридного кэширования платформы .NET 10.</param>
        /// <param name="jsonTypeInfo">Инфраструктурные метаданные типа со сценарием Source Generation, сгенерированные компилятором на этапе сборки.</param>
        /// <param name="cacheOptions">Опциональные параметры времени жизни и ограничений записи гибридного кэша.</param>
        /// <param name="encoding">Кастомная кодировка текста. Если <see langword="null"/> — используется стандартный UTF-8.</param>
        /// <param name="configureRequest">Опциональный делегат для кастомизации объекта <see cref="HttpRequestMessage"/> перед отправкой.</param>
        /// <param name="cancellationToken">Токен отмены асинхронной операции.</param>
        /// <returns>Задача, результатом которой является объект ответа <see cref="WebApiResult{T}"/> с десериализованными данными из кэша или напрямую от API.</returns>
        /// <exception cref="ArgumentNullException">Вызывается, если параметр <paramref name="client"/>, <paramref name="requestUri"/>, <paramref name="cache"/> или <paramref name="jsonTypeInfo"/> равен <see langword="null"/>.</exception>
        public static Task<WebApiResult<T>> FetchJsonGenResultAsync<T>(
            this HttpClient client,
            string requestUri,
            HybridCache cache,
            JsonTypeInfo<T> jsonTypeInfo,
            HybridCacheEntryOptions? cacheOptions = null,
            Encoding? encoding = null,
            Action<HttpRequestMessage>? configureRequest = null,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(client);
            ArgumentNullException.ThrowIfNull(requestUri);
            ArgumentNullException.ThrowIfNull(cache);
            ArgumentNullException.ThrowIfNull(jsonTypeInfo);

            return _fetchCachedResultAsync(
                client,
                "jsongen",
                requestUri,
                cache,
                encoding,
                cacheOptions,
                configureRequest,
                (bytes, _) => ValueTask.FromResult(
                    encoding is null || encoding.Equals(Encoding.UTF8)
                        ? SuppJson.GetObjectFromJsonSpanGen(bytes, jsonTypeInfo)
                        : SuppJson.GetObjectFromJsonStringGen(encoding.GetString(bytes), jsonTypeInfo)),
                ex => ex is JsonException,
                cancellationToken);
        }


        /// <summary>
        /// Выполняет асинхронный GET-запрос с поддержкой современного гибридного кэширования <see cref="HybridCache"/> 
        /// и десериализует XML-ответ в объект типа <typeparamref name="T"/>. Безопасно перехватывает ошибки валидации схемы.
        /// </summary>
        /// <typeparam name="T">Тип модели данных, в которую десериализуется XML-ответ.</typeparam>
        /// <param name="client">Экземпляр HTTP-клиента, выполняющий запрос.</param>
        /// <param name="requestUri">Относительный или абсолютный URI целевого ресурса.</param>
        /// <param name="cache">Служба гибридного кэширования платформы .NET 10.</param>
        /// <param name="defaultNamespace">Опциональное пространство имен XML, применяемое при разборе схемы документа.</param>
        /// <param name="cacheOptions">Опциональные параметры времени жизни и ограничений записи гибридного кэша.</param>
        /// <param name="encoding">Кастомная кодировка текста. Если <see langword="null"/> — используется кодировка, определенная XML-десериализатором автоматически.</param>
        /// <param name="configureRequest">Опциональный делегат для кастомизации объекта <see cref="HttpRequestMessage"/> перед отправкой.</param>
        /// <param name="cancellationToken">Токен отмены асинхронной операции.</param>
        /// <returns>Задача, результатом которой является объект ответа <see cref="WebApiResult{T}"/> с десериализованными XML-данными из кэша или напрямую от API.</returns>
        /// <exception cref="ArgumentNullException">Вызывается, если параметр <paramref name="client"/>, <paramref name="requestUri"/> или <paramref name="cache"/> равен <see langword="null"/>.</exception>
        public static Task<WebApiResult<T>> FetchXmlResultAsync<T>(
            this HttpClient client,
            string requestUri,
            HybridCache cache,
            string? defaultNamespace = null,
            HybridCacheEntryOptions? cacheOptions = null,
            Encoding? encoding = null,
            Action<HttpRequestMessage>? configureRequest = null,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(client);
            ArgumentNullException.ThrowIfNull(requestUri);
            ArgumentNullException.ThrowIfNull(cache);

            return _fetchCachedResultAsync(
                client,
                "xml",
                requestUri,
                cache,
                encoding,
                cacheOptions,
                configureRequest,
                (bytes, _) =>
                {
                    if (encoding is null)
                    {
                        using var stream1 = new MemoryStream(bytes, writable: false);
                        return ValueTask.FromResult(SuppXml.GetObjectFromXmlStream<T>(stream1, defaultNamespace));
                    }
                    return ValueTask.FromResult(
                        SuppXml.GetObjectFromXmlString<T>(encoding.GetString(bytes), defaultNamespace));
                },
                ex => ex is InvalidOperationException,
                cancellationToken);
        }


        /// <summary>
        /// Выполняет асинхронный GET-запрос с поддержкой гибридного кэширования <see cref="HybridCache"/>, 
        /// безопасно и неблокирующе парсит построчные текстовые данные в формате GRID из HTTP-потока 
        /// и проецирует их в материализованную коллекцию объектов.
        /// </summary>
        /// <typeparam name="T">Тип результирующего объекта маппинга.</typeparam>
        /// <param name="client">Экземпляр HTTP-клиента, выполняющий запрос.</param>
        /// <param name="requestUri">Относительный или абсолютный URI целевого ресурса.</param>
        /// <param name="cache">Служба гибридного кэширования платформы .NET 10.</param>
        /// <param name="selector">Функция-предикат (лямбда) для маппинга полей строки в объект типа T.</param>
        /// <param name="provider">Опциональный провайдер культуры для парсинга полей внутри строки.</param>
        /// <param name="encoding">Опциональная кодировка текста. Если равен <see langword="null"/> — используется UTF-8 без BOM.</param>
        /// <param name="cacheOptions">Опциональные параметры времени жизни и ограничений записи гибридного кэша.</param>
        /// <param name="configureRequest">Опциональный делегат для кастомизации объекта <see cref="HttpRequestMessage"/> перед отправкой.</param>
        /// <param name="cancellationToken">Токен отмены асинхронной операции.</param>
        /// <returns>Объект ответа <see cref="WebApiResult{T}"/> с материализованной коллекцией данных из кэша или напрямую от API.</returns>
        /// <exception cref="ArgumentNullException">Вызывается, если <paramref name="client"/>, <paramref name="requestUri"/>, <paramref name="cache"/> или <paramref name="selector"/> равны <see langword="null"/>.</exception>
        public static Task<WebApiResult<IEnumerable<T>>> FetchGridResultAsync<T>(
            this HttpClient client,
            string requestUri,
            HybridCache cache,
            Func<GridRowParser, T> selector,
            IFormatProvider? provider = null,
            Encoding? encoding = null,
            HybridCacheEntryOptions? cacheOptions = null,
            Action<HttpRequestMessage>? configureRequest = null,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(client);
            ArgumentNullException.ThrowIfNull(requestUri);
            ArgumentNullException.ThrowIfNull(cache);
            ArgumentNullException.ThrowIfNull(selector);

            return _fetchCachedResultAsync<IEnumerable<T>>(
                client,
                "grid",
                requestUri,
                cache,
                encoding,
                cacheOptions,
                configureRequest,
                async (bytes, ct) =>
                {
                    using var stream1 = new MemoryStream(bytes, writable: false);
                    var list1 = new List<T>();
                    await foreach (var item1 in SuppGrid.GetItemsFromStreamAsync(
                        stream1, selector, provider, encoding, ct).ConfigureAwait(false))
                        list1.Add(item1);
                    return list1;
                },
                ex => ex is FormatException or IndexOutOfRangeException,
                cancellationToken);
        }


        /// <summary>
        /// Принудительно асинхронно удаляет (инвалидирует) ранее сохраненную запись HTTP-ответа из L1/L2 уровней гибридного кэша 
        /// по вычисленному составному ключу на основе формата и URI ресурса.
        /// </summary>
        /// <param name="client">Экземпляр HTTP-клиента, чей базовый адрес используется для формирования ключа кэша.</param>
        /// <param name="format">Строковый идентификатор формата кэшируемых данных (например, "json", "xml", "grid").</param>
        /// <param name="requestUri">Относительный или абсолютный URI целевого ресурса.</param>
        /// <param name="cache">Служба гибридного кэширования платформы .NET 10.</param>
        /// <param name="cancellationToken">Токен отмены асинхронной операции.</param>
        /// <returns>Структура <see cref="ValueTask"/>, представляющая асинхронную операцию удаления записи из кэша.</returns>
        /// <exception cref="ArgumentNullException">Вызывается, если параметр <paramref name="client"/>, <paramref name="format"/>, <paramref name="requestUri"/> или <paramref name="cache"/> равен <see langword="null"/>.</exception>
        public static ValueTask InvalidateHttpCacheAsync(
            this HttpClient client,
            string format,
            string requestUri,
            HybridCache cache,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(client);
            ArgumentNullException.ThrowIfNull(format);
            ArgumentNullException.ThrowIfNull(requestUri);
            ArgumentNullException.ThrowIfNull(cache);

            return cache.RemoveAsync(
                _getCacheKey(format, client.BaseAddress?.ToString(), requestUri), cancellationToken);
        }


        /* privates */


        private static async Task<WebApiResult<T>> _fetchCachedResultAsync<T>(
            HttpClient client,
            string format,
            string requestUri,
            HybridCache cache,
            Encoding? encoding,
            HybridCacheEntryOptions? cacheOptions,
            Action<HttpRequestMessage>? configureRequest,
            Func<byte[], CancellationToken, ValueTask<T?>> deserializeAsync,
            Func<Exception, bool> isDeserializationException,
            CancellationToken cancellationToken)
        {
            var cacheKey1 = _getCacheKey(format, client.BaseAddress?.ToString(), requestUri);
            try
            {
                return await cache.GetOrCreateAsync(
                    cacheKey1,
                    async token1 =>
                    {
                        var result1 = new WebApiResult<T>();
                        var rawResult1 = await _executeRequestAsync(
                            client, requestUri, configureRequest, token1).ConfigureAwait(false);
                        using var response1 = rawResult1.Content;
                        result1.StatusCode = rawResult1.StatusCode;
                        result1.Headers = rawResult1.Headers;
                        result1.ErrorBody = rawResult1.ErrorBody;

                        if (response1 is not null && response1.IsSuccessStatusCode)
                        {
                            var bytes1 = await response1.Content.ReadAsByteArrayAsync(token1).ConfigureAwait(false);
                            if (bytes1.Length > 0)
                            {
                                try
                                {
                                    result1.Content = await deserializeAsync(bytes1, token1).ConfigureAwait(false);
                                }
                                catch (Exception ex) when (isDeserializationException(ex))
                                {
                                    result1.IsDeserializationError = true;
                                    result1.DeserializationException = ex;
                                    result1.ErrorBody = (encoding ?? Encoding.UTF8).GetString(bytes1);
                                }
                            }
                        }
                        else if (response1 is not null)
                        {
                            result1.ErrorBody = await response1.Content.ReadAsStringAsync(token1).ConfigureAwait(false);
                        }

                        if (!result1.IsSuccess || result1.IsDeserializationError)
                            throw new FailedFetchException(result1);

                        return result1;
                    },
                    cacheOptions,
                    cancellationToken: cancellationToken).ConfigureAwait(false);
            }
            catch (FailedFetchException ex)
            {
                return (WebApiResult<T>)ex.Result;
            }
        }


        private static async Task<WebApiResult<HttpResponseMessage>> _executeRequestAsync(
            HttpClient client,
            string requestUri,
            Action<HttpRequestMessage>? configureRequest,
            CancellationToken cancellationToken)
        {
            var result1 = new WebApiResult<HttpResponseMessage>();
            HttpResponseMessage? response1 = null;
            try
            {
                using var request1 = new HttpRequestMessage(HttpMethod.Get, requestUri);
                configureRequest?.Invoke(request1);
                response1 = await client.SendAsync(request1, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                result1.StatusCode = response1.StatusCode;
                result1.Headers = response1.GetHeadersDictionary();
                result1.Content = response1;
            }
            catch (HttpRequestException ex)
            {
                if (response1 is not null)
                {
                    result1.StatusCode = response1.StatusCode;
                    result1.Headers = response1.GetHeadersDictionary();
                    response1.Dispose();
                }
                result1.ErrorBody = string.Format(Resources.Exceptions.WebApi_NetworkError, ex.Message);
            }
            catch (OperationCanceledException ex)
            {
                response1?.Dispose();
                result1.ErrorBody = cancellationToken.IsCancellationRequested
                    ? Resources.Exceptions.WebApi_RequestCanceled
                    : string.Format(Resources.Exceptions.WebApi_RequestTimeout, ex.Message);
            }
            return result1;
        }


        private static string _getCacheKey(
            string format,
            string? baseAddress,
            string requestUri)
        {
            return $"http_cache:{format}:{baseAddress}{requestUri}";
        }


        /* private classes */


        private sealed class FailedFetchException(
            object result)
            : Exception
        {
            public object Result { get; } = result;
        }

    }

}
