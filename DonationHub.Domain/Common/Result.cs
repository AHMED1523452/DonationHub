namespace DonationHub.Domain.Common
{
    public class Result
    {
        public Result(bool IsSuccess, Error error)
        {
            if (IsSuccess && error != Error.None)
                throw new ArgumentException("Invalid error.");

            if (!IsSuccess && error == Error.None)
                throw new ArgumentException("Invalid error.");

            isSuccess = IsSuccess;
            Error = error;
        }

        public bool isSuccess { get; set; }
        public Error Error { get; set; } //. Containing the code as string, description or message 
        public bool IsFailure => !isSuccess;

        //. The functions that will be called 
        public static Result Success()
            => new(true, Error.None);

        public static Result Failure(Error error)
            => new(false, error);

        public static ResultValue<TValue> Success<TValue>(TValue value)
            => new(value,true, Error.None);

        public static ResultValue<TValue> Failure<TValue>(Error error)
            => new(default,false, error);
    }
}
