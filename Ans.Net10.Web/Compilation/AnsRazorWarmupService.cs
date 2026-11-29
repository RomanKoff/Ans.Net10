// rev 2026-11-29

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace Ans.Net10.Web.Compilation
{

    /// <summary>
    /// Фоновая служба автоматического прогрева при старте приложения и умной дефрагментации
    /// скомпилированных Razor-представлений в периоды простоя.
    /// </summary>
    public sealed partial class AnsRazorWarmupService(
        AnsRazorViewCompiler viewCompiler,
        LibWebOptions options,
        ILogger<AnsRazorWarmupService> logger)
        : BackgroundService
    {

        /// <inheritdoc />
        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
        {
            await Task.Yield();

            var dcOptions1 = options.DynamicCompilation;
            if (dcOptions1 is not { Enabled: true })
                return;

            if (dcOptions1.WarmupOnStartup)
                await _runWarmupAsync(stoppingToken).ConfigureAwait(false);

            if (dcOptions1.IdleDefragmentMinutes <= 0)
                return;

            var idleThreshold1 = TimeSpan.FromMinutes(dcOptions1.IdleDefragmentMinutes);
            using var timer1 = new PeriodicTimer(TimeSpan.FromMinutes(1));

            try
            {
                while (await timer1.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
                    await _runDefragmentAsync(idleThreshold1, stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
            }
        }


        /* privates */


        private async Task _runWarmupAsync(
            CancellationToken cancellationToken)
        {
            try
            {
                var sw1 = Stopwatch.StartNew();
                var paths1 = viewCompiler.CollectApplicationViewPaths();
                if (paths1.Count == 0)
                    return;

                var (succeeded1, failed1, _) = await viewCompiler
                    .CompileBatchAsync(paths1, cancellationToken)
                    .ConfigureAwait(false);
                sw1.Stop();

                if (failed1 > 0)
                    _log.WarmupCompletedWithErrors(logger, succeeded1, failed1, sw1.ElapsedMilliseconds);
                else
                    _log.WarmupCompleted(logger, succeeded1, sw1.ElapsedMilliseconds);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
            }
            catch (Exception ex1)
            {
                _log.WarmupFailed(logger, ex1);
            }
        }


        private async Task _runDefragmentAsync(
            TimeSpan idleThreshold,
            CancellationToken cancellationToken)
        {
            try
            {
                var sw1 = Stopwatch.StartNew();
                var (executed1, succeeded1, failed1, _) = await viewCompiler
                    .DefragmentAsync(idleThreshold, cancellationToken)
                    .ConfigureAwait(false);
                if (!executed1)
                    return;

                sw1.Stop();
                _log.DefragmentCompleted(logger, succeeded1, failed1, sw1.ElapsedMilliseconds);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
            }
            catch (Exception ex1)
            {
                _log.DefragmentFailed(logger, ex1);
            }
        }


        /* logs */


        private static partial class _log
        {
            [LoggerMessage(
                Level = LogLevel.Information,
                Message = "Razor views warmup completed: {SucceededCount} views compiled in {ElapsedMs} ms.")]
            public static partial void WarmupCompleted(
                ILogger logger, int succeededCount, long elapsedMs);

            [LoggerMessage(
                Level = LogLevel.Warning,
                Message = "Razor views warmup completed with errors: {SucceededCount} succeeded, {FailedCount} failed in {ElapsedMs} ms.")]
            public static partial void WarmupCompletedWithErrors(
                ILogger logger, int succeededCount, int failedCount, long elapsedMs);

            [LoggerMessage(
                Level = LogLevel.Error,
                Message = "Razor views warmup failed unexpectedly.")]
            public static partial void WarmupFailed(
                ILogger logger, Exception exception);

            [LoggerMessage(
                Level = LogLevel.Information,
                Message = "Razor views idle defragmentation completed: {SucceededCount} succeeded, {FailedCount} failed in {ElapsedMs} ms.")]
            public static partial void DefragmentCompleted(
                ILogger logger, int succeededCount, int failedCount, long elapsedMs);

            [LoggerMessage(
                Level = LogLevel.Error,
                Message = "Razor views idle defragmentation failed unexpectedly.")]
            public static partial void DefragmentFailed(
                ILogger logger, Exception exception);
        }

    }

}
