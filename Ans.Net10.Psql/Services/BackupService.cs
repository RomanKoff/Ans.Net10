// rev 2026-12-22

using Ans.Net10.Common;
using System.Diagnostics;
using System.IO.Compression;

namespace Ans.Net10.Psql.Services
{

    /// <summary>
    /// Определяет контракт службы создания резервных копий баз данных PostgreSQL.
    /// </summary>
    public interface IBackupService
    {

        /// <summary>
        /// Инициализирует и запускает асинхронный процесс резервного копирования базы данных PostgreSQL.
        /// </summary>
        /// <param name="host">Сетевой адрес или хост сервера баз данных.</param>
        /// <param name="database">Имя целевой базы данных.</param>
        /// <param name="userName">Имя пользователя (роли) для подключения к СУБД.</param>
        /// <param name="password">Пароль пользователя для аутентификации.</param>
        /// <param name="port">Сетевой порт PostgreSQL сервера.</param>
        /// <param name="outputDirectory">Каталог для сохранения итогового ZIP-архива (по умолчанию временный каталог системы).</param>
        /// <param name="schema">Целевая схема базы данных (по умолчанию <c>"public"</c>). Если указано <see langword="null"/> или пустая строка — выгружается вся база данных.</param>
        /// <param name="cancellationToken">Токен отмены асинхронной операции.</param>
        /// <returns>Полный путь к сформированному ZIP-архиву резервной копии.</returns>
        ValueTask<string> CreateBackupAsync(
            string host,
            string database,
            string userName,
            string password,
            int port = 5432,
            string? outputDirectory = null,
            string? schema = "public",
            CancellationToken cancellationToken = default);
    }



    /// <summary>
    /// Реализация службы резервного копирования баз данных PostgreSQL
    /// с использованием внешней утилиты <c>pg_dump</c> 
    /// и последующим архивированием в формат ZIP.
    /// </summary>
    public class BackupService
        : IBackupService
    {

        /// <inheritdoc />
        public async ValueTask<string> CreateBackupAsync(
            string host,
            string database,
            string userName,
            string password,
            int port = 5432,
            string? outputDirectory = null,
            string? schema = "public",
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(host);
            ArgumentException.ThrowIfNullOrWhiteSpace(database);
            ArgumentException.ThrowIfNullOrWhiteSpace(userName);
            ArgumentNullException.ThrowIfNull(password);

            var targetDir1 = string.IsNullOrWhiteSpace(outputDirectory)
                ? Path.GetTempPath()
                : Path.GetFullPath(outputDirectory);
            Directory.CreateDirectory(targetDir1);

            var tempFile1 = Path.GetTempFileName();
            var safeHost1 = SuppIO.GetSafeFilename(host);
            var safeDb1 = SuppIO.GetSafeFilename(database.Replace('.', '_'));
            var backupName1 = $"{safeHost1}-{safeDb1}-{DateTime.UtcNow:yyyy-MM-dd_HH-mm-ss}".ToLowerInvariant();
            var zipFilePath1 = Path.Combine(targetDir1, $"{backupName1}.zip");

            try
            {
                var psi1 = new ProcessStartInfo
                {
                    FileName = "pg_dump",
                    RedirectStandardError = true,
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                psi1.ArgumentList.Add($"--file={tempFile1}");
                psi1.ArgumentList.Add("--format=t");
                if (!string.IsNullOrWhiteSpace(schema))
                {
                    psi1.ArgumentList.Add("-n");
                    psi1.ArgumentList.Add(schema);
                }
                psi1.ArgumentList.Add("--verbose");
                psi1.ArgumentList.Add($"--host={host}");
                psi1.ArgumentList.Add($"--port={port}");
                psi1.ArgumentList.Add($"--username={userName}");
                psi1.ArgumentList.Add(database);

                psi1.Environment["PGPASSWORD"] = password;

                using var process1 = Process.Start(psi1)
                    ?? throw new InvalidOperationException("[Ans.Net10.Psql] Failed to start pg_dump process.");

                var stdOutTask1 = process1.StandardOutput.ReadToEndAsync(cancellationToken);
                var stdErrTask1 = process1.StandardError.ReadToEndAsync(cancellationToken);

                await process1.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
                _ = await stdOutTask1.ConfigureAwait(false);
                var errorOutput1 = await stdErrTask1.ConfigureAwait(false);

                if (process1.ExitCode != 0)
                    throw new InvalidOperationException(
                        $"[Ans.Net10.Psql] pg_dump exited with code {process1.ExitCode}. Error: {errorOutput1}");

                if (!File.Exists(tempFile1))
                    throw new FileNotFoundException(
                        "[Ans.Net10.Psql] Backup dump file was not created.", tempFile1);

                using (var zip1 = ZipFile.Open(zipFilePath1, ZipArchiveMode.Create))
                    zip1.CreateEntryFromFile(tempFile1, $"{backupName1}.backup", CompressionLevel.Optimal);

                return zipFilePath1;
            }
            catch
            {
                SuppIO.DeleteFileIfExists(zipFilePath1);
                throw;
            }
            finally
            {
                SuppIO.DeleteFileIfExists(tempFile1);
            }
        }

    }

}
