using System;
using System.Runtime.InteropServices;
using System.Text;

namespace DonationHub.Domain.Enums
{
    public enum PaymentAttemptStatus
    {
        Created,
        Succeeded,
        Failed ,
        Expired
    }
}
