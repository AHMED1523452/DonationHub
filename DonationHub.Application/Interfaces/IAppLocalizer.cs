namespace DonationHub.Application.Interfaces;

public interface IAppLocalizer
{
    string Get(string key, params object[] arguments);
}
