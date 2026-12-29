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
        public bool DeferPurchase { get; set; }
        public PurchaseOutcome OutcomeToReturn { get; set; } = PurchaseOutcome.Success;
        public int PurchaseCount { get; private set; }
        Action<PurchaseOutcome> pendingCallback;
        string pendingProduct;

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
            if (DeferPurchase)
            {
                pendingProduct = productId;
                pendingCallback = onDone;
                return;
            }

            FinishPurchase(productId, onDone);
        }

        public void CompletePendingPurchase()
        {
            var cb = pendingCallback;
            var product = pendingProduct;
            pendingCallback = null;
            pendingProduct = null;
            FinishPurchase(product, cb);
        }

        void FinishPurchase(string productId, Action<PurchaseOutcome> onDone)
        {
            if (OutcomeToReturn == PurchaseOutcome.Success && GrantOnSuccess && !string.IsNullOrEmpty(productId))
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
