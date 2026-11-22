
using DonationHub.Domain.Common;
using System.ComponentModel.DataAnnotations.Schema;

namespace DonationHub.Domain.Entities
{
    public class ProcessedStripeEvent
    {
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public Guid EventId { get; private set; }
        public string Type { get; private set; } = null!;
        public DateTimeOffset ProcessedAt { get; private set; }

        private ProcessedStripeEvent() { }

        public ProcessedStripeEvent(Guid eventId, string type, DateTimeOffset processedAt)
        {
            //. validtion on the shape of the event Id and returning the name of the property if there is an exception
            EventId = Guard.Id(eventId, nameof(eventId));

            Type = Guard.Text(type, nameof(type));

            ProcessedAt = processedAt;
        }
    }
}
