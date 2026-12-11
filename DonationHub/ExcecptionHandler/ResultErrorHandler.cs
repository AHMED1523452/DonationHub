using DonationHub.Application.CustomErrors;
using DonationHub.Domain.Common;
using DonationHub.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace DonationHub.ExcecptionHandler
{
    public class ResultErrorHandler : IResultErrorHandler
    {
        private readonly IAppLocalizer localizer;

        public ResultErrorHandler(IAppLocalizer localizer)
        {
            this.localizer = localizer;
        }

        public IActionResult Handle(HttpContext context, Result result)
        {
            //. A successful result is not an error, so it can't be converted
            if (result.isSuccess)
                throw new InvalidOperationException("Can't convert a successful result to a problem response.");

            var error = result.Error;

            //. Validation failures has its own shape (errors per property)
            if (error is ValidationErrors validation)
                return CreateValidationProblem(context, validation);

            var statusCode = GetStatusCode(error.Type);
            var title = localizer.Get(GetTitleKey(error.Type));

            var problem = new ProblemDetails
            {
                Title = title,
                Status = statusCode,
                Detail = localizer.Get(error.LocalizationKey ?? error.Code, error.MessageArguments ?? []),
                Instance = context.Request.Path
            };

            problem.Extensions["code"] = error.Code;

            problem.Extensions["traceId"] = ProblemResponseDetails.GetTraceId(context);

            return new ObjectResult(problem)
            {
                StatusCode = statusCode,
                ContentTypes = { "application/problem+json" }
            };
        }

        //. Validation response built with the standard ValidationProblemDetails
        private IActionResult CreateValidationProblem(HttpContext context, ValidationErrors validation)
        {
            var problem = new ValidationProblemDetails(
                validation.Errors.ToDictionary(
                    item => item.Key,
                    item => item.Value.Select(message => localizer.Get(message)).ToArray()))
            {
                Title = localizer.Get("ValidationError"),
                Status = StatusCodes.Status400BadRequest,
                Detail = localizer.Get(validation.LocalizationKey ?? validation.Code),
                Instance = context.Request.Path
            };

            problem.Extensions["code"] = validation.Code;

            problem.Extensions["traceId"] = ProblemResponseDetails.GetTraceId(context);

            return new ObjectResult(problem)
            {
                StatusCode = StatusCodes.Status400BadRequest,
                ContentTypes = { "application/problem+json" }
            };
        }

        private static int GetStatusCode(ErrorTypes? type)
        {
            return type switch
            {
                ErrorTypes.Validation or ErrorTypes.BadRequest or ErrorTypes.Failure => StatusCodes.Status400BadRequest,
                ErrorTypes.NotFound => StatusCodes.Status404NotFound,
                ErrorTypes.Conflict => StatusCodes.Status409Conflict,
                ErrorTypes.Unauthorized => StatusCodes.Status401Unauthorized,
                ErrorTypes.Forbidden => StatusCodes.Status403Forbidden,
                ErrorTypes.UnProcessableEntity => StatusCodes.Status422UnprocessableEntity,
                _ => StatusCodes.Status500InternalServerError
            };
        }

        private static string GetTitleKey(ErrorTypes? type)
            => type switch
            {
                ErrorTypes.Validation => "ValidationError",
                ErrorTypes.BadRequest => "BadRequest",
                ErrorTypes.NotFound => "NotFound",
                ErrorTypes.Conflict => "Conflict",
                ErrorTypes.Unauthorized => "Unauthorized",
                ErrorTypes.Forbidden => "Forbidden",
                ErrorTypes.UnProcessableEntity => "UnprocessableEntity",
                ErrorTypes.Failure => "Failure",
                _ => "InternalServerError"
            };
    }
}
