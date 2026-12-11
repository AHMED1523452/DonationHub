using DonationHub.Application.Localization;
using DonationHub.Application.Interfaces;
using Microsoft.Extensions.Localization;

namespace DonationHub.Infrastructure.Services
{
    internal class AppLocalizer : IAppLocalizer
    {
        private readonly IStringLocalizer<SharedResource> _localizer;

        public AppLocalizer(
            IStringLocalizer<SharedResource> localizer)
        {
            _localizer = localizer;
        }

        public string Get(string key, params object[] arguments)
        {
            return _localizer[key, arguments].Value;
        }
    }
}
