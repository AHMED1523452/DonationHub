namespace DonationHub.Domain.Common
{
    public class ResultValue<TValue> : Result 
    {
        private readonly TValue _value;

        protected internal ResultValue(TValue value, bool IsSuccess, Error error)
          :base(IsSuccess, error)
        {
            _value = value;
        }


        //. Validation over the value of the TValue or data 
        public TValue Value => isSuccess //. (from base) 
            ? _value!
            : throw new InvalidOperationException("The value of a failure result can't be accessed.");

        //. Implicit conversion
        public static implicit operator ResultValue<TValue>(TValue value) =>
            value is not null ? Success<TValue>(value) : Failure<TValue>(Error.None);
    }
}
