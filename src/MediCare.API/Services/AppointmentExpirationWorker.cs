using MediCare.Services.Interfaces;

namespace MediCare.API.Services
{
    // cancels Pending requests that the doctor did not answer in time , every few minutes
    public class AppointmentExpirationWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AppointmentExpirationWorker> _logger;

        public AppointmentExpirationWorker(
            IServiceScopeFactory scopeFactory,
            IConfiguration configuration,
            ILogger<AppointmentExpirationWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _configuration = configuration;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            int minutes = _configuration.GetValue<int>("Appointments:ExpirationCheckMinutes", 5);
            if (minutes < 1)
            {
                minutes = 5;
            }

            TimeSpan interval = TimeSpan.FromMinutes(minutes);
            _logger.LogInformation("Appointment expiration worker started. It runs every {Minutes} minute(s).", minutes);

            while (!stoppingToken.IsCancellationRequested)
            {
                await RunOnceAsync();

                try
                {
                    await Task.Delay(interval, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    // the API is stopping
                }
            }
        }

        private async Task RunOnceAsync()
        {
            try
            {
                // A new scope for every run, the services and the DbContext are scoped, but the worker lives forever
                using (IServiceScope scope = _scopeFactory.CreateScope())
                {
                    IAppointmentService service = scope.ServiceProvider.GetRequiredService<IAppointmentService>();
                    int count = await service.ExpirePendingAppointmentsAsync();

                    if (count > 0)
                    {
                        _logger.LogInformation("Expired {Count} pending appointment(s).", count);
                    }
                }
            }
            catch (Exception ex)
            {
                // A failed run must not stop the worker. The next run tries again.
                _logger.LogError(ex, "The appointment expiration run failed.");
            }
        }
    }
}