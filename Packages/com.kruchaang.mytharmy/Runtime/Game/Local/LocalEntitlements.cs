using System;
using System.Collections.Generic;

namespace MythArmy
{
    public class LocalEntitlements : IEntitlementStore
    {
        readonly LocalPlayerInfo player;
        readonly HashSet<string> owned = new HashSet<string>();

        public LocalEntitlements(LocalPlayerInfo player)
        {
            this.player = player;
        }

        public bool CanPurchase { get; set; } = true;
        public PurchaseOutcome OutcomeToReturn { get; set; } = PurchaseOutcome.Success;

        public event Action<string> Changed;

        public bool Has(string productId)
        {
            return owned.Contains(productId);
        }

        public UnlockOffer GetUnlock(string productId)
        {
            return new UnlockOffer { CanPurchase = CanPurchase, NeedsSignIn = player.IsGuest };
        }

        public void Purchase(string productId, Action<PurchaseOutcome> onDone)
        {
            var outcome = player.IsGuest
                ? PurchaseOutcome.SignInNeeded
                : !CanPurchase ? PurchaseOutcome.NotAvailable : OutcomeToReturn;
            if (outcome == PurchaseOutcome.Success)
            {
                Grant(productId);
            }

            onDone?.Invoke(outcome);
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
