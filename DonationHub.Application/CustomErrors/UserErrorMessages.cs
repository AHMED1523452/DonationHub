using DonationHub.Domain.Common;

namespace DonationHub.Domain.CustomErrors
{
    public static class UserErrorMessages
    {
        public static readonly Error NotFound = new("User.NotFound", "User was not found", ErrorTypes.NotFound, "UserNotFound");
        public static readonly Error UserNameAlreadyTaken = new("User.Conflict", "UserName is already taken", ErrorTypes.Conflict, "UserNameAlreadyTaken");
        public static readonly Error EmailAlreadyExist = new("User.Conflict", "Email is already exist", ErrorTypes.Conflict, "EmailAlreadyExists");
        public static readonly Error RoleNotConfigured = new("Role.NotFound", "Role not found", ErrorTypes.NotFound, "RoleNotConfigured");
        public static readonly Error InvalidSomethingOccurred = new("User.InvalidSomethingOccurred", "User wasn't created.", ErrorTypes.Failure, "UserCreationFailed");
        public static readonly Error UserNotAuthenticated = new("User.Unauthorized", "User is not Authenticated.", ErrorTypes.Unauthorized, "UserNotAuthenticated");
        public static readonly Error CurrentUserNotIdentified = new("User.Unauthorized", "The current user could not be identified.", ErrorTypes.Unauthorized, "CurrentUserNotIdentified");
        public static readonly Error InvalidCredentials = new("User.Unauthorized", "Invalid credentials.", ErrorTypes.Unauthorized, "InvalidCredentials");
        public static readonly Error AccountNotAllowed = new("User.Forbidden", "This account is not allowed to sign in.", ErrorTypes.Forbidden, "AccountNotAllowed");
        public static readonly Error EmailNotVerified = new("User.Forbidden", "Email not verified. Please verify your email before logging in.", ErrorTypes.Forbidden, "EmailNotVerified");
        public static readonly Error AccessTokenNotCreated = new("User.InvalidSomethingOccurred", "Access token wasn't created successfully.", ErrorTypes.BadRequest, "AccessTokenNotCreated");
        public static readonly Error InvalidRefreshToken = new("Token.Unauthorized", "Invalid refresh token.", ErrorTypes.Unauthorized, "InvalidRefreshToken");
        public static readonly Error ExpiredRefreshToken = new("Token.Unauthorized", "Invalid or expired refresh token.", ErrorTypes.Unauthorized, "ExpiredRefreshToken");
    }
}
