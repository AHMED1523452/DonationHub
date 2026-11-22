
using DonationHub.Domain.Common;
using System.ComponentModel.DataAnnotations.Schema;

namespace DonationHub.Domain.Entities
{
    public class RefreshTokens
    {
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public Guid Id { get; private set; }
        public string UserId { get; private set; } = null!;
        public string TokenHash { get; private set; } = null!;
        public string? ReplacedByTokenId { get; private set; }
        public bool IsRevoked { get; private set; }
        public DateTimeOffset? RevokedAt { get; private set; }
        public DateTimeOffset CreatedAt { get; private set; }
        public DateTimeOffset ExpiresAt { get; private set; }

        private RefreshTokens() { }

        public RefreshTokens(string userId,
                             string tokenHash,
                             string? replacedByTokenId,
                             DateTimeOffset createdAt,
                             DateTimeOffset expiresAt)
        {
            if (expiresAt <= createdAt)
                throw new ArgumentOutOfRangeException(nameof(expiresAt), expiresAt,
                                                      "The refresh token expiry must be after its creation time.");

            UserId = Guard.Text(userId, nameof(userId));
            TokenHash = Guard.Text(tokenHash, nameof(tokenHash));
            ReplacedByTokenId = string.IsNullOrWhiteSpace(replacedByTokenId) ? null : replacedByTokenId.Trim();
            CreatedAt = createdAt;
            ExpiresAt = expiresAt;
            IsRevoked = false;
        }

        public void Revoke(DateTimeOffset revokedAt)
        {
            if (IsRevoked)
                return;

            IsRevoked = true;
            RevokedAt = revokedAt;
        }
    }
}
