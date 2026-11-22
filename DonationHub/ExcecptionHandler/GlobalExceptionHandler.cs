using DonationHub.Domain.CustomErrors;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;

namespace DonationHub.ExcecptionHandler
{
    public class GlobalExceptionHandler : IExceptionHandler
    {
        private ILogger<GlobalExceptionHandler> logger;


        public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
        {
            this.logger = logger;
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
                                "Conflict",
                                CampaignErrorMessages.ConcurrencyConflict.Description);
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
                            "Internal Server Error",
                            "An unexpected error occurred. Please try again later.");
            return true;
        }
    }
}
