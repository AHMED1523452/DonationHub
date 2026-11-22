
namespace DonationHub.Application.Interfaces
{
    public interface ISoftDeletable
    {
        public bool IsDeleted { get; }
        public DateTimeOffset? DeletedAt { get; }

        public void Delete(DateTimeOffset? at = null);
        public void UndoDelete();
    }
}
