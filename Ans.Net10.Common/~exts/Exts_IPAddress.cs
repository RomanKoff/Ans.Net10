// rev 2026-12-27

using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;

namespace Ans.Net10.Common
{

    /// <summary>
    /// Методы расширения для работы с сетевыми IP-адресами <see cref="IPAddress"/>.
    /// </summary>
    public static partial class Exts_IPAddress
    {

        /* functions */


        /// <summary>
        /// Проверяет, входит ли указанный IP-адрес в заданную CIDR-подсеть. Поддерживает адреса семейств IPv4 и IPv6.
        /// </summary>
        /// <param name="address">Проверяемый IP-адрес <see cref="IPAddress"/>.</param>
        /// <param name="subnet">Целевой объект CIDR-подсети <see cref="IPSubnet"/>, на вхождение в которую тестируется адрес.</param>
        /// <returns>
        /// <see langword="true"/>, если проверяемый IP-адрес принадлежит указанной подсети; в противном случае — <see langword="false"/>.
        /// </returns>
        public static bool IsInSubnet(
            this IPAddress address,
            IPSubnet subnet)
        {
            ArgumentNullException.ThrowIfNull(address);
            ArgumentNullException.ThrowIfNull(subnet);

            if (address.IsIPv4MappedToIPv6)
                address = address.MapToIPv4();

            if (subnet.MaskLength == 0)
                return true;

            if (address.AddressFamily != subnet.Address.AddressFamily)
                return false;

            Span<byte> a1 = stackalloc byte[16];
            address.TryWriteBytes(a1, out int _);
            if (!subnet.IsV6)
            {
                uint ipInt1 = BinaryPrimitives.ReadUInt32BigEndian(a1[..4]);
                return (ipInt1 & subnet.MaskV4Template) == subnet.MaskV4Result;
            }
            int fullBytes1 = subnet.MaskLength / 8;
            int remainingBits1 = subnet.MaskLength % 8;
            for (int i1 = 0; i1 < fullBytes1; i1++)
                if (a1[i1] != subnet.MaskV6Bytes[i1])
                    return false;
            if (remainingBits1 > 0)
            {
                byte mask1 = (byte)(0xFF << (8 - remainingBits1));
                if ((a1[fullBytes1] & mask1) != subnet.MaskV6Bytes[fullBytes1])
                    return false;
            }
            return true;
        }


        /// <summary>
        /// Определяет, является ли указанный IP-адрес публичным (глобально маршрутизируемым),
        /// исключая loopback, локальные, частные (RFC 1918 / RFC 4193), link-local (включая облачные метаданные) и CGNAT-диапазоны.
        /// </summary>
        /// <param name="address">Проверяемый IP-адрес <see cref="IPAddress"/>.</param>
        /// <returns><see langword="true"/>, если адрес относится к публичному диапазону; иначе — <see langword="false"/>.</returns>
        public static bool IsPublicIpAddress(
            this IPAddress address)
        {
            ArgumentNullException.ThrowIfNull(address);

            if (address.IsIPv4MappedToIPv6)
                address = address.MapToIPv4();

            if (IPAddress.IsLoopback(address)
                || address.Equals(IPAddress.Any)
                || address.Equals(IPAddress.IPv6Any))
                return false;

            if (address.AddressFamily == AddressFamily.InterNetwork)
            {
                Span<byte> b1 = stackalloc byte[4];
                address.TryWriteBytes(b1, out _);
                return b1[0] switch
                {
                    0 => false,                                                     // 0.0.0.0/8
                    10 => false,                                                    // 10.0.0.0/8
                    100 when b1[1] >= 64 && b1[1] <= 127 => false,                  // 100.64.0.0/10 (CGNAT)
                    127 => false,                                                   // 127.0.0.0/8
                    169 when b1[1] == 254 => false,                                 // 169.254.0.0/16 (Link-local / Cloud metadata)
                    172 when b1[1] >= 16 && b1[1] <= 31 => false,                   // 172.16.0.0/12
                    192 when b1[1] == 0 && (b1[2] == 0 || b1[2] == 2) => false,     // 192.0.0.0/24, 192.0.2.0/24
                    192 when b1[1] == 168 => false,                                 // 192.168.0.0/16
                    198 when b1[1] is 18 or 19 => false,                            // 198.18.0.0/15 (Benchmarking)
                    198 when b1[1] == 51 && b1[2] == 100 => false,                  // 198.51.100.0/24 (TEST-NET-2)
                    203 when b1[1] == 0 && b1[2] == 113 => false,                   // 203.0.113.0/24 (TEST-NET-3)
                    >= 224 => false,                                                // Multicast / Reserved / Broadcast
                    _ => true
                };
            }

            if (address.AddressFamily == AddressFamily.InterNetworkV6)
            {
                if (address.IsIPv6LinkLocal || address.IsIPv6SiteLocal || address.IsIPv6Multicast)
                    return false;

                Span<byte> b1 = stackalloc byte[16];
                address.TryWriteBytes(b1, out _);
                if ((b1[0] & 0xFE) == 0xFC) // fc00::/7 (Unique local IPv6)
                    return false;
                if (b1[0] == 0x20 && b1[1] == 0x01 && b1[2] == 0x0D && b1[3] == 0xB8) // 2001:db8::/32 (Documentation)
                    return false;
                if (b1[0] == 0x00 && b1[1] == 0x64 && b1[2] == 0xFF && b1[3] == 0x9B
                    && b1[4] == 0 && b1[5] == 0 && b1[6] == 0 && b1[7] == 0
                    && b1[8] == 0 && b1[9] == 0 && b1[10] == 0 && b1[11] == 0) // 64:ff9b::/96 (NAT64)
                    return false;
            }

            return true;
        }


        /// <summary>
        /// Асинхронно проверяет, является ли указанный URL-адрес безопасным внешним HTTP/HTTPS-адресом
        /// для защиты от атак SSRF (разрешает только публичные IP-адреса и домены, не ведущие во внутреннюю сеть).
        /// </summary>
        /// <param name="url">Проверяемая строка URL.</param>
        /// <param name="cancellationToken">Токен отмены операции DNS-разрешения.</param>
        /// <returns><see langword="true"/>, если URL использует схему <c>http</c>/<c>https</c> и указывает исключительно на публичные IP-адреса; иначе — <see langword="false"/>.</returns>
        public static async ValueTask<bool> IsSafePublicHttpUrlAsync(
            this string? url,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(url)
                || !Uri.TryCreate(url, UriKind.Absolute, out var uri1))
                return false;

            if (!uri1.Scheme.Equals("http", StringComparison.OrdinalIgnoreCase)
                && !uri1.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase))
                return false;

            var host1 = uri1.IdnHost;
            if (string.IsNullOrWhiteSpace(host1)
                || host1.Equals("localhost", StringComparison.OrdinalIgnoreCase)
                || host1.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase)
                || host1.EndsWith(".local", StringComparison.OrdinalIgnoreCase))
                return false;

            if (IPAddress.TryParse(host1, out var directIp1))
                return directIp1.IsPublicIpAddress();

            try
            {
                var addresses1 = await Dns
                    .GetHostAddressesAsync(host1, cancellationToken)
                    .ConfigureAwait(false);
                if (addresses1.Length == 0)
                    return false;
                foreach (var ip1 in addresses1)
                    if (!ip1.IsPublicIpAddress())
                        return false;
                return true;
            }
            catch
            {
                return false;
            }
        }

    }

}
