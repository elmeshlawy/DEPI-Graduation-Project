using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SwapIt.BLL.Services.Interfaces;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.PL.BackgroundServices
{
    public class ExpiryBackgroundService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IConfiguration _configuration;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<ExpiryBackgroundService> _logger;

        public ExpiryBackgroundService(
            IServiceScopeFactory scopeFactory,
            IConfiguration configuration,
            TimeProvider timeProvider,
            ILogger<ExpiryBackgroundService> logger)
        {
            _scopeFactory = scopeFactory;
            _configuration = configuration;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("ExpiryBackgroundService started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                var isEnabled = _configuration.GetValue<bool>("Background:Enabled", true);
                var intervalMinutes = _configuration.GetValue<int>("Background:IntervalMinutes", 15);
                if (intervalMinutes <= 0) intervalMinutes = 15;

                var proposalExpiryDays = _configuration.GetValue<int>("Background:ProposalExpiryDays", 7);
                var swapConfirmationHours = _configuration.GetValue<int>("Background:SwapConfirmationHours", 48);

                if (isEnabled)
                {
                    try
                    {
                        _logger.LogDebug("ExpiryBackgroundService starting execution cycle.");

                        using (var scope = _scopeFactory.CreateScope())
                        {
                            var expiryService = scope.ServiceProvider.GetRequiredService<IExpiryService>();
                            var result = await expiryService.ProcessExpirationsAsync(
                                proposalExpiryDays,
                                swapConfirmationHours,
                                stoppingToken);

                            _logger.LogInformation(
                                "Expiry cycle completed. Expired Proposals: {ProposalsCount}, Auto-Cancelled Orders: {OrdersCount}",
                                result.ExpiredProposalsCount,
                                result.CancelledOrdersCount);
                        }
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Unexpected error occurred during ExpiryBackgroundService execution cycle. Service will continue next interval.");
                    }
                }
                else
                {
                    _logger.LogDebug("ExpiryBackgroundService is disabled by configuration.");
                }

                try
                {
                    await Task.Delay(TimeSpan.FromMinutes(intervalMinutes), _timeProvider, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }

            _logger.LogInformation("ExpiryBackgroundService stopped.");
        }
    }
}
