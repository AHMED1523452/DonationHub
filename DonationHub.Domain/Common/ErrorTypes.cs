namespace DonationHub.Domain.Common
{
    public enum ErrorTypes
    {
        Failure,
        BadRequest,
        Validation,
        NotFound,
        Conflict,
        Unauthorized,
        Forbidden,
        PayloadTooLarge, //. 413
        TooManyRequests,  //. 429
        UnProcessableEntity //. 422
    }
}
