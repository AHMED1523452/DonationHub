
using DonationHub.Application.CustomErrors;
using DonationHub.Domain.Common;
using FluentValidation;
using MediatR;

namespace DonationHub.Application.Behaviours
{
    public class ValdiationBehavior<TRequest, TResponse>(
            IEnumerable<IValidator<TRequest>> validators) : IPipelineBehavior<TRequest,TResponse>
                     where TRequest : notnull
                     where TResponse : Result
    {
        public async Task<TResponse> Handle(TRequest request, 
                                      RequestHandlerDelegate<TResponse> next, 
                                      CancellationToken cancellationToken)
        {
            //. checking if there are no validators on this request 
            if (!validators.Any())
                return await next(cancellationToken); //. trnasfer it to the handler
            //. Creating validation request carrying current request 
            var context = new ValidationContext<TRequest>(request);

            //. waiting for the whole validations processes be done 
            var results = await Task.WhenAll(
                   validators.Select(op => op.ValidateAsync(context, cancellationToken)));

            var errors = results.
                   SelectMany(op => op.Errors)
                   .Where(op => op is not null)
                   .GroupBy(op => op.PropertyName) //. grouping the whole error details for each property 
                   .ToDictionary(op => op.Key, op => op.Select(op => op.ErrorMessage).Distinct().ToArray()); //. tranforming to dictionary to make the key as a property name and sending it as a parameter of the valiation Error

            //. validating if there are no errors (send it to the handler) 
            if (errors.Count() == 0)
                return await next(cancellationToken);

            return await CreateFailure(new ValidationErrors(errors));
        }

        public async Task<TResponse> CreateFailure(ValidationErrors error)
        {
            //. We have two Result --> (Result , ResultVaue<TValue> ) 
            //. Validating if the response is result not the result with type (TValue) 
            if (typeof(Result) == typeof(TResponse))
                return (Result.Failure(error) as TResponse)!; //. Creating a failure from result and transform it to TResponse

            //. we will continue here as the response is ResultValue<TValue>

            //. here we will extract the type of response or the vaue of the respone (value of ResultValue<TValue)
            var valueType = typeof(TResponse).GetGenericArguments()[0];

            var failure = typeof(Result)
                    .GetMethods() //. Extracting the whole methods of the result (specifying the success<Tvalue>, Failure<TValue>) 
                    .First(m => m.Name == nameof(Result.Failure) && m.IsGenericMethod) //. extracting the failure function from the result
                    .MakeGenericMethod(valueType) //. specify the value of the generic like Result<User>
                    .Invoke(null, [error]); //. Dynamic calling
            return (TResponse)failure!;
        }
    }
}
