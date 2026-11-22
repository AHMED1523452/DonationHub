using DonationHub.ExcecptionHandler;
using System.Diagnostics;

namespace DonationHub.Middleware
{
    public class GlobalExceptionMiddleware(ILogger<GlobalExceptionMiddleware> logger) : IMiddleware
    {

        public async Task InvokeAsync(HttpContext context, RequestDelegate next)
        {
            try
            {
                var stopWatch = new Stopwatch();
                stopWatch.Start();
                await next(context);
                stopWatch.Stop();

                var elapsedMilliseconds = stopWatch.ElapsedMilliseconds;

                logger.LogInformation("Request {Method} {Path} executed in {ElapsedMilliseconds} ms",
                    context.Request.Method, context.Request.Path, elapsedMilliseconds);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unhandled exception. TraceId: {TraceId}",
                ProblemResponseDetails.GetTraceId(context));

                if (context.Response.HasStarted)
                    throw;

                await ProblemResponseDetails.WriteAsync(
                 context,
                 StatusCodes.Status500InternalServerError,
                 "InternalServerError",
                 "Internal Server Error",
                 "An unexpected error occurred. Please try again later.");
            }
        }
    }
}
