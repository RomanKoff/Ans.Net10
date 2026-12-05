// rev 2026-12-04

using Ans.Net10.Common;
using Microsoft.AspNetCore.Http;
using System.Net;

namespace Ans.Net10.Web
{

    /// <summary>
    /// Служба сетевого анализа текущего подключения, обеспечивающая валидацию 
    /// удаленного IP-адреса клиента на вхождение в сконфигурированные CIDR-подсети.
    /// </summary>
    /// <remarks>
    /// Инициализирует новый экземпляр класса <see cref="NetworkService"/> на основе первичного конструктора C#.
    /// Позволяет определять принадлежность клиента к административным, безопасным, разрешенным или заблокированным сетевым зонам.
    /// </remarks>
    public class NetworkService
    {

        private readonly HttpContext? _httpContext;
        private readonly LibWebOptions _options;


        /* ctors */


        /// <summary>
        /// Инициализирует новый экземпляр класса <see cref="NetworkService"/> на основе контекста <see cref="CurrentContext"/>.
        /// </summary>
        /// <param name="current">Текущий оркестровый контекст обработки запроса, содержащий настройки подсетей и HTTP-контекст.</param>
        public NetworkService(
            CurrentContext current)
        {
            ArgumentNullException.ThrowIfNull(current);
            _httpContext = current.HttpContext;
            _options = current.Options;
        }


        /// <summary>
        /// Инициализирует новый экземпляр класса <see cref="NetworkService"/> напрямую на основе <see cref="HttpContext"/> и параметров библиотеки.
        /// </summary>
        /// <param name="httpContext">Текущий контекст HTTP-запроса.</param>
        /// <param name="options">Параметры конфигурации веб-библиотеки.</param>
        public NetworkService(
            HttpContext httpContext,
            LibWebOptions options)
        {
            ArgumentNullException.ThrowIfNull(httpContext);
            ArgumentNullException.ThrowIfNull(options);
            _httpContext = httpContext;
            _options = options;
        }


        /* readonly properties */


        /// <summary>
        /// Получает удаленный IP-адрес клиента, инициировавшего текущий HTTP-запрос.
        /// </summary>
        /// <value>
        /// Объект <see cref="IPAddress"/> или <see langword="null"/>, если контекст подключения недоступен.
        /// </value>
        public IPAddress? RemoteIpAddress
            => _httpContext?.Connection.RemoteIpAddress;


        /// <summary>
        /// Получает список подсетей, выделенных для администраторов.
        /// </summary>
        public IPSubnetsList? AdminSubnets
            => _options.Subnets?.AdminSubnets;


        /// <summary>
        /// Получает список безопасных (доверенных) подсетей.
        /// </summary>
        public IPSubnetsList? SafeSubnets
            => _options.Subnets?.SafeSubnets;


        /// <summary>
        /// Получает список небезопасных (скомпрометированных) подсетей.
        /// </summary>
        public IPSubnetsList? UnsafeSubnets
            => _options.Subnets?.UnsafeSubnets;


        /// <summary>
        /// Получает белый список разрешенных подсетей.
        /// </summary>
        public IPSubnetsList? AllowSubnets
            => _options.Subnets?.AllowSubnets;


        /// <summary>
        /// Получает черный список принудительно запрещенных подсетей.
        /// </summary>
        public IPSubnetsList? DenySubnets
            => _options.Subnets?.DenySubnets;


        /// <summary>
        /// Возвращает признак того, принадлежит ли текущий IP-адрес клиента к зоне администраторов.
        /// </summary>
        public bool IsAdmin
            => IsRelate(AdminSubnets);


        /// <summary>
        /// Возвращает признак того, принадлежит ли текущий IP-адрес клиента к доверенной безопасной зоне.
        /// </summary>
        public bool IsSafe
            => IsRelate(SafeSubnets);


        /// <summary>
        /// Возвращает признак того, принадлежит ли текущий IP-адрес клиента к небезопасной зоне.
        /// </summary>
        public bool IsUnsafe
            => IsRelate(UnsafeSubnets);


        /// <summary>
        /// Возвращает признак того, разрешен ли доступ для текущего IP-адреса клиента.
        /// </summary>
        public bool IsAllow
            => IsRelate(AllowSubnets);


        /// <summary>
        /// Возвращает признак того, заблокирован ли доступ для текущего IP-адреса клиента.
        /// </summary>
        public bool IsDeny
            => IsRelate(DenySubnets);


        /* functions */


        /// <summary>
        /// Проверяет принадлежность IP-адреса клиента к именованной сетевой зоне из <see cref="SubnetsOptions"/>
        /// (<c>"Admin"</c>, <c>"Safe"</c> или <c>"Allow"</c>).
        /// </summary>
        /// <param name="zoneName">Имя сетевой зоны.</param>
        /// <param name="requireTrustedProxyInProd">
        /// Требовать включенный <see cref="ProxyOptions.UseForwardedHeaders"/> вне режима разработки 
        /// для защиты от подмены заголовков.
        /// </param>
        /// <returns><see langword="true"/>, если клиент принадлежит указанной зоне; иначе — <see langword="false"/>.</returns>
        public bool IsRelateZone(
            string? zoneName,
            bool requireTrustedProxyInProd = true)
        {
            if (string.IsNullOrWhiteSpace(zoneName))
                return false;

            if (requireTrustedProxyInProd
                && !_options.UseDeveloperMode
                && _options.Proxy is not { UseForwardedHeaders: true })
                return false;

            return zoneName.Trim().ToLowerInvariant() switch
            {
                "admin" => IsAdmin,
                "safe" => IsSafe,
                "allow" => IsAllow,
                _ => false
            };
        }


        /// <summary>
		/// Проверяет, входит ли текущий удаленный IP-адрес клиента в указанный список подсетей.
		/// </summary>
		/// <param name="subnets">Проверяемый список IP-подсетей.</param>
		/// <returns>
		/// Значение <see langword="true"/>, если удаленный IP-адрес входит хотя бы в одну подсеть из списка; 
		/// в противном случае, а также если адрес не определен — <see langword="false"/>.
		/// </returns>
		public bool IsRelate(
            IPSubnetsList? subnets)
        {
            if (RemoteIpAddress is null
                || subnets is null
                || subnets.Count == 0)
                return false;
            foreach (var subnet1 in subnets)
                if (RemoteIpAddress.IsInSubnet(subnet1))
                    return true;
            return false;
        }


        /// <summary>
        /// Проверяет, что текущий удаленный IP-адрес клиента ПОЛНОСТЬЮ ОТСУТСТВУЕТ в указанном списке подсетей.
        /// </summary>
        /// <param name="subnets">Проверяемый список IP-подсетей.</param>
        /// <returns>
        /// Значение <see langword="true"/>, if удаленный IP-адрес не входит ни в одну подсеть из списка; 
        /// в противном случае — <see langword="false"/>.
        /// </returns>
        public bool IsNotRelate(
			IPSubnetsList? subnets)
		{
			return !IsRelate(subnets);
		}

	}

}
