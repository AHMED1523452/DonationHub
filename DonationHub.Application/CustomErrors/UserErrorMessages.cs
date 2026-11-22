using DonationHub.Domain.Common;

namespace DonationHub.Domain.CustomErrors
{
    public static class UserErrorMessages
    {
        public static readonly Error NotFound = new("User.NotFound", "User was not found", ErrorTypes.NotFound);
        public static readonly Error UserNameAlreadyTaken = new("User.Conflict", "UserName is already taken", ErrorTypes.Conflict);
        public static readonly Error EmailAlreadyExist = new("User.Conflict", "Email is already exist", ErrorTypes.Conflict);
        public static readonly Error RoleNotConfigured = new("Role.NotFound", "Role not found", ErrorTypes.NotFound);
        public static readonly Error InvalidSomethingOccurred = new("User.InvalidSomethingOccurred", "User wasn't created.", ErrorTypes.Failure);
        public static readonly Error UserNotAuthenticated = new("User.Unauthorized", "User is not Authenticated.", ErrorTypes.Unauthorized);
        public static readonly Error CurrentUserNotIdentified = new("User.Unauthorized", "The current user could not be identified.", ErrorTypes.Unauthorized);
        public static readonly Error InvalidCredentials = new("User.Unauthorized", "Invalid credentials.", ErrorTypes.Unauthorized);
        public static readonly Error AccountNotAllowed = new("User.Forbidden", "This account is not allowed to sign in.", ErrorTypes.Forbidden);
        public static readonly Error EmailNotVerified = new("User.Forbidden", "Email not verified. Please verify your email before logging in.", ErrorTypes.Forbidden);
        public static readonly Error AccessTokenNotCreated = new("User.InvalidSomethingOccurred", "Access token wasn't created successfully.", ErrorTypes.BadRequest);
        public static readonly Error InvalidRefreshToken = new("Token.Unauthorized", "Invalid refresh token.", ErrorTypes.Unauthorized);
        public static readonly Error ExpiredRefreshToken = new("Token.Unauthorized", "Invalid or expired refresh token.",ErrorTypes.Unauthorized);
    }
}
