namespace BlazorPurity.Web.Services
{
    public interface IIdentityEmailSender
    {
        Task SendConfirmationEmailAsync(
            string email,
            string confirmationUrl);
    }
}
