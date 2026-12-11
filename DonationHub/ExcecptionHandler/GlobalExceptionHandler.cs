using DonationHub.Domain.CustomErrors;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using DonationHub.Application.Interfaces;

namespace DonationHub.ExcecptionHandler
{
    public class GlobalExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<GlobalExceptionHandler> logger;
        private readonly IAppLocalizer localizer;


        public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger, IAppLocalizer localizer)
        {
            this.logger = logger;
            this.localizer = localizer;
        }

        //. so this functionality is to handle the unexpected exceptions that the result logic didn't handle 
        public async ValueTask<bool> TryHandleAsync(HttpContext httpContext,
                                                    Exception exception, 
                                                    CancellationToken cancellationToken)
        {
            var traceId = ProblemResponseDetails.GetTraceId(httpContext);

            //. the RowVersion lost the race between the read and the save, that's a client conflict not a server fault
            if (exception is DbUpdateConcurrencyException)
            {
                logger.LogWarning(exception,
                                  "Concurrency conflict occurred. TraceId: {TraceId}",
                                  traceId);

                await ProblemResponseDetails.WriteAsync(
                                httpContext,
                                StatusCodes.Status409Conflict,
                                CampaignErrorMessages.ConcurrencyConflict.Code,
                                localizer.Get("Conflict"),
                                localizer.Get(CampaignErrorMessages.ConcurrencyConflict.LocalizationKey!));
                return true;
            }

            logger.LogError(exception,
                            "Unhandled exception occurred. TraceId: {TraceId}", 
                            traceId);

            //. UnExpected Excpetion lik  500 internal server error and using static title, status code 
            await ProblemResponseDetails.WriteAsync(
                            httpContext,
                            StatusCodes.Status500InternalServerError,
                            "InternalServerError",
                            localizer.Get("InternalServerError"),
                            localizer.Get("UnexpectedError"));
            return true;
        }
    }
}
