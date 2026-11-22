using DonationHub.Application.CustomErrors;
using DonationHub.Domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace DonationHub.ExcecptionHandler
{
    public class ResultErrorHandler : IResultErrorHandler
    {
        public IActionResult Handle(HttpContext context, Result result)
        {
            //. A successful result is not an error, so it can't be converted
            if (result.isSuccess)
                throw new InvalidOperationException("Can't convert a successful result to a problem response.");

            var error = result.Error;

            //. Validation failures has its own shape (errors per property)
            if (error is ValidationErrors validation)
                return CreateValidationProblem(context, validation);

            var (statusCode, title) = MapError(error.Type);

            var problem = new ProblemDetails
            {
                Title = title,
                Status = statusCode,
                Detail = error.Description,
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
        private static IActionResult CreateValidationProblem(HttpContext context, ValidationErrors validation)
        {
            var problem = new ValidationProblemDetails(
                validation.Errors.ToDictionary(op => op.Key, op => op.Value))
            {
                Title = "Validation Error",
                Status = StatusCodes.Status400BadRequest,
                Detail = validation.Description,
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

        //. Dynamic usage for the status and title
        public static (int StatusCode, string Title) MapError(ErrorTypes? type = default)
        {
            return type switch
            {
                ErrorTypes.Validation =>
                    (StatusCodes.Status400BadRequest, "Validation Error"),

                ErrorTypes.BadRequest =>
                    (StatusCodes.Status400BadRequest, "Bad Request"),

                ErrorTypes.NotFound =>
                    (StatusCodes.Status404NotFound, "Not Found"),

                ErrorTypes.Conflict =>
                    (StatusCodes.Status409Conflict, "Conflict"),

                ErrorTypes.Unauthorized =>
                    (StatusCodes.Status401Unauthorized, "Unauthorized"),

                ErrorTypes.Forbidden =>
                    (StatusCodes.Status403Forbidden, "Forbidden"),

                ErrorTypes.Failure =>
                    (StatusCodes.Status400BadRequest, "Failure"),

                _ =>
                    (StatusCodes.Status500InternalServerError, "Internal Server Error")
            };
        }
    }
}
