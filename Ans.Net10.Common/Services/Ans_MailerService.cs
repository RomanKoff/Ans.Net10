// rev 2026-12-28

using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using MimeKit;
using MimeKit.Text;
using System.Text;

namespace Ans.Net10.Common.Services
{

    /// <summary>
    /// Реализация службы отправки писем через SMTP-протокол с использованием библиотеки MailKit.
    /// </summary>
    /// <param name="options">Параметры конфигурации подключения к SMTP-серверу.</param>
    /// <param name="logger">Опциональный экземпляр логгера для фиксации отклоненных получателей.</param>
    public partial class Ans_MailerService(
        IMailerServiceOptions options,
        ILogger<Ans_MailerService>? logger = null)
        : IMailerService
    {

        private readonly IMailerServiceOptions _options = options
            ?? throw new ArgumentNullException(nameof(options));

        private readonly ILogger<Ans_MailerService> _logger = logger
            ?? NullLogger<Ans_MailerService>.Instance;


        /* functions */


        /// <summary>
        /// Создает объект адреса <see cref="MailboxAddress"/> с поддержкой UTF-8.
        /// </summary>
        /// <param name="title">Отображаемое имя адресата.</param>
        /// <param name="address">Электронный почтовый адрес.</param>
        /// <returns>Готовый объект адреса <see cref="MailboxAddress"/>.</returns>
        public static MailboxAddress GetMailboxAddress(
            string? title,
            string address)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(address);
            return new MailboxAddress(Encoding.UTF8, title, address);
        }


        /// <summary>
        /// Создает объект адреса <see cref="MailboxAddress"/>, где имя совпадает с электронным адресом.
        /// </summary>
        /// <param name="address">Электронный почтовый адрес.</param>
        /// <returns>Готовый объект адреса <see cref="MailboxAddress"/>.</returns>
        public static MailboxAddress GetMailboxAddress(
            string address)
        {
            return GetMailboxAddress(address, address);
        }


        /// <inheritdoc />
        public async Task SendAsync(
            MailMessageModel message,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(message);

            var mimeMessage1 = new MimeMessage();
            var fromAddress1 = message.From ?? GetMailboxAddress(
                _options.DefaultFromTitle,
                _options.DefaultFromAddress);
            mimeMessage1.From.Add(fromAddress1);
            if (message.To is not null)
                mimeMessage1.To.Add(message.To);
            if (message.Cc.Length > 0)
                mimeMessage1.Cc.AddRange(message.Cc);
            if (message.Bcc.Length > 0)
                mimeMessage1.Bcc.AddRange(message.Bcc);
            if (!string.IsNullOrWhiteSpace(_options.DebugCc))
                mimeMessage1.Bcc.Add(GetMailboxAddress(_options.DebugCc.Trim()));

            if (mimeMessage1.To.Count == 0
                && mimeMessage1.Cc.Count == 0
                && mimeMessage1.Bcc.Count == 0)
                throw new InvalidOperationException(
                    Resources.Exceptions.Mailer_RecipientRequired);

            mimeMessage1.Subject = message.Subject;
            mimeMessage1.Body = new TextPart(TextFormat.Html)
            {
                Text = message.ContentHtml
            };

            var socketOptions1 = _options.SmtpUseSsl
                ? SecureSocketOptions.SslOnConnect
                : SecureSocketOptions.StartTls;

            await using var client1 = new SmtpClient();
            client1.AuthenticationMechanisms.Remove("XOAUTH2");
            try
            {
                await client1.ConnectAsync(
                    _options.SmtpServer,
                    _options.SmtpPort,
                    socketOptions1,
                    cancellationToken).ConfigureAwait(false);
                if (!string.IsNullOrWhiteSpace(_options.SmtpUsername))
                    await client1.AuthenticateAsync(
                        _options.SmtpUsername,
                        _options.SmtpPassword,
                        cancellationToken).ConfigureAwait(false);
                var sendResult1 = await client1.SendAsync(mimeMessage1, cancellationToken).ConfigureAwait(false);
                if (sendResult1.RejectedRecipients.Count > 0)
                {
                    var rejectedList1 = string.Join(", ", sendResult1.RejectedRecipients.Select(r => r.Address));
                    _log.RejectedRecipients(_logger, message.Subject, rejectedList1);
                }
            }
            finally
            {
                if (client1.IsConnected)
                    await client1.DisconnectAsync(true, CancellationToken.None).ConfigureAwait(false);
            }
        }


        /* logs */


        private static partial class _log
        {
            [LoggerMessage(
                Level = LogLevel.Warning,
                Message = "[Ans_MailerService] SMTP server rejected recipients for '{Subject}': {Recipients}")]
            public static partial void RejectedRecipients(
                ILogger logger, string? subject, string recipients);
        }

    }



    /// <summary>
    /// Заглушка службы отправки писем для использования в средах разработки или тестирования.
    /// Не выполняет реальную сетевую отправку.
    /// </summary>
    public partial class Fake_MailerService
        : IMailerService
    {
        /// <inheritdoc />
        public Task SendAsync(
            MailMessageModel message,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(message);
            cancellationToken.ThrowIfCancellationRequested();
            return Task.CompletedTask;
        }
    }



    /// <summary>
    /// Интерфейс службы отправки электронных писем.
    /// </summary>
    public interface IMailerService
    {
        /// <summary>
        /// Асинхронно отправляет электронное письмо на основе переданной модели.
        /// </summary>
        /// <param name="message">Модель данных отправляемого сообщения.</param>
        /// <param name="cancellationToken">Токен отмены асинхронной операции.</param>
        /// <returns>Поток-задача <see cref="Task"/>, представляющая асинхронную операцию отправки.</returns>
        Task SendAsync(MailMessageModel message, CancellationToken cancellationToken = default);
    }



    /// <summary>
    /// Интерфейс параметров конфигурации SMTP-клиента для службы отправки писем.
    /// </summary>
    public interface IMailerServiceOptions
    {
        /// <summary>Сетевой адрес или имя хоста SMTP-сервера.</summary>
        /// <value>Строка с адресом сервера.</value>
        string SmtpServer { get; }

        /// <summary>Сетевой порт SMTP-сервера для подключения.</summary>
        /// <value>Числовое значение порта.</value>
        int SmtpPort { get; }

        /// <summary>Признак использования защищенного SSL/TLS соединения при подключении.</summary>
        /// <value><see langword="true"/>, если требуется SSL; иначе — <see langword="false"/>.</value>
        bool SmtpUseSsl { get; }

        /// <summary>Имя пользователя (логин) для аутентификации на SMTP-сервере.</summary>
        /// <value>Строка с именем пользователя.</value>
        string SmtpUsername { get; }

        /// <summary>Пароль или токен приложения для аутентификации на SMTP-сервере.</summary>
        /// <value>Строка с паролем.</value>
        string SmtpPassword { get; }

        /// <summary>Адрес электронной почты отправителя, используемый по умолчанию.</summary>
        /// <value>Строка с email-адресом.</value>
        string DefaultFromAddress { get; }

        /// <summary>Отображаемое имя (заголовок) отправителя, используемое по умолчанию.</summary>
        /// <value>Строка с именем отправителя.</value>
        string? DefaultFromTitle { get; }

        /// <summary>Почтовый адрес для принудительной отправки отладочных скрытых копий писем (BCC).</summary>
        /// <value>Строка с email-адресом отладки.</value>
        string? DebugCc { get; }
    }

}
