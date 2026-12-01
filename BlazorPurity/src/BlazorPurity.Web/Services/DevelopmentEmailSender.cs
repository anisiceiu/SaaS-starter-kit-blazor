namespace BlazorPurity.Web.Services
{
    
    public sealed class DevelopmentEmailSender(
        ILogger<DevelopmentEmailSender> logger)
        : IIdentityEmailSender
    {
        public Task SendConfirmationEmailAsync(
            string email,
            string confirmationUrl)
        {
            logger.LogInformation(
                "Confirmation email for {Email}: {Url}",
                email,
                confirmationUrl);

            return Task.CompletedTask;
        }
    }
}
