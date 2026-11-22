using Microsoft.AspNetCore.Mvc;

namespace DonationHub.ExcecptionHandler
{
    public static class ProblemResponseDetails
    {
        public static string GetTraceId(HttpContext context)
        {
            return System.Diagnostics.Activity.Current?.Id
                                    ?? context.TraceIdentifier;
        }


        public static async Task WriteAsync(
                                 HttpContext context,
                                 int statusCode ,
                                 string Code, //. From Error menu 
                                 string Title ,
                                 string detail,
                                 IDictionary<string, string[]>? errors = null
                                 )
        {
            var problem = new ProblemDetails
            {
                Status = statusCode,
                Title = Title,
                Detail = detail,
                Instance= context.Request.Path
            };

            problem.Extensions["code"] = Code;

            problem.Extensions["traceId"] = GetTraceId(context);

            if (errors is not null && errors.Any())
                problem.Extensions["errors"] = errors; //. adding each field error
            context.Response.StatusCode = statusCode;


            context.Response.ContentType = "application/problem+json";

            await context.Response.WriteAsJsonAsync(problem, cancellationToken: context.RequestAborted);
        }
    }
}
