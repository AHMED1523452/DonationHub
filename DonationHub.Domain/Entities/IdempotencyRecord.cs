
using DonationHub.Domain.Common;
using System.ComponentModel.DataAnnotations.Schema;

namespace DonationHub.Domain.Entities
{
    public class IdempotencyRecord
    {
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public Guid Key { get; private set; }
        public string UserId { get; private set; } = null!;
        public string RequestHash { get; private set; } = null!;
        public string ResponseBody { get; private set; } = null!;
        public string ResponseStatusCode { get; private set; } = null!;
        public DateTimeOffset CreatedAt { get; private set; }
        public DateTimeOffset UpdatedAt { get; private set; }

        private IdempotencyRecord() { }

        public IdempotencyRecord(string userId,
                                 string requestHash,
                                 string responseBody,
                                 string responseStatusCode,
                                 DateTimeOffset createdAt)
        {
            Key = Guid.NewGuid();
            UserId = Guard.Text(userId, nameof(userId));
            RequestHash = Guard.Text(requestHash, nameof(requestHash));
            ResponseBody = Guard.Text(responseBody, nameof(responseBody));
            ResponseStatusCode = Guard.Text(responseStatusCode, nameof(responseStatusCode));
            CreatedAt = createdAt;
            UpdatedAt = createdAt;
        }
    }
}
