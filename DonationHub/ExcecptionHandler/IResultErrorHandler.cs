using DonationHub.Domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace DonationHub.ExcecptionHandler
{
    public interface IResultErrorHandler
    {
        //. Converts a failed result into the proper HTTP problem response
        IActionResult Handle(HttpContext context, Result result);
    }
}