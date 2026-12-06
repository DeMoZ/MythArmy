using System;
using System.Collections.Generic;

namespace MythArmy.Game.Tests
{
    public class FakeEntitlementStore : IEntitlementStore
    {
        readonly HashSet<string> owned = new HashSet<string>();

        public bool CanPurchase { get; set; } = true;
        public bool NeedsSignIn { get; set; }
        public bool GrantOnSuccess { get; set; } = true;
        public PurchaseOutcome OutcomeToReturn { get; set; } = PurchaseOutcome.Success;
        public int PurchaseCount { get; private set; }

        public event Action<string> Changed;

        public bool Has(string productId)
        {
            return owned.Contains(productId);
        }

        public UnlockOffer GetUnlock(string productId)
        {
            return new UnlockOffer { CanPurchase = CanPurchase, NeedsSignIn = NeedsSignIn };
        }

        public void Purchase(string productId, Action<PurchaseOutcome> onDone)
        {
            PurchaseCount++;
            if (OutcomeToReturn == PurchaseOutcome.Success && GrantOnSuccess)
            {
                Grant(productId);
            }

            onDone?.Invoke(OutcomeToReturn);
        }

        public void Grant(string productId)
        {
            if (owned.Add(productId))
            {
                Changed?.Invoke(productId);
            }
        }

        public void Revoke(string productId)
        {
            if (owned.Remove(productId))
            {
                Changed?.Invoke(productId);
            }
        }
    }
}
