
using DonationHub.Application.Interfaces;

namespace DonationHub.Domain.Entities
{
    public abstract class SoftDeletable : BaseEntity, ISoftDeletable
    {
        public bool IsDeleted { get; private set; }

        public DateTimeOffset? DeletedAt { get; private set; }

        public void Delete(DateTimeOffset? at = null)
        {
            if (IsDeleted)
                return;

            IsDeleted = true;
            DeletedAt = at ?? DateTimeOffset.UtcNow;
        }

        public void UndoDelete()
        {
            if (!IsDeleted)
                return;

            IsDeleted = false;
            DeletedAt = null;
        }
    }
}
