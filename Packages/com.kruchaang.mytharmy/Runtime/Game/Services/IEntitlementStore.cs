using System;

namespace MythArmy
{
    public interface IEntitlementStore
    {
        bool Has(string productId);
        UnlockOffer GetUnlock(string productId);
        void Purchase(string productId, Action<PurchaseOutcome> onDone);
        event Action<string> Changed;
    }
}
