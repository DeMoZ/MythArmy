using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using KruChaang.Games;
using SdkHostMode = KruChaang.Games.HostMode;
using SdkPurchaseResult = KruChaang.Games.PurchaseResult;

namespace MythArmy
{
    public class BackendEntitlements : IEntitlementStore
    {
        readonly PlayerSession session;
        readonly SdkHostMode hostMode;
        readonly HashSet<string> owned = new HashSet<string>(StringComparer.Ordinal);
        bool needsSignIn;

        public BackendEntitlements(PlayerSession session, SdkHostMode hostMode)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
            this.hostMode = hostMode;
        }

        public event Action<string> Changed;

        public async Task LoadAsync()
        {
            var items = await session.Backend.GetEntitlementsAsync();
            owned.Clear();
            if (items == null)
            {
                return;
            }

            for (var i = 0; i < items.Count; i++)
            {
                if (!string.IsNullOrEmpty(items[i]))
                {
                    owned.Add(items[i]);
                }
            }
        }

        public bool Has(string productId)
        {
            return !string.IsNullOrEmpty(productId) && owned.Contains(productId);
        }

        public UnlockOffer GetUnlock(string productId)
        {
            if (!session.IsHosted || hostMode != SdkHostMode.Bridge)
            {
                return new UnlockOffer { CanPurchase = false, NeedsSignIn = false };
            }

            return new UnlockOffer
            {
                CanPurchase = true,
                NeedsSignIn = session.IsGuest || needsSignIn
            };
        }

        public void Purchase(string productId, Action<PurchaseOutcome> onDone)
        {
            _ = PurchaseAsync(productId, onDone);
        }

        public async Task<PurchaseOutcome> PurchaseAsync(string productId, Action<PurchaseOutcome> onDone = null)
        {
            PurchaseOutcome mapped;
            try
            {
                var outcome = await session.PurchaseAsync(productId);
                switch (outcome.Result)
                {
                    case SdkPurchaseResult.Success:
                        if (outcome.IsOwned)
                        {
                            owned.Add(productId);
                            Changed?.Invoke(productId);
                            mapped = PurchaseOutcome.Success;
                        }
                        else
                        {
                            mapped = PurchaseOutcome.Failed;
                        }

                        break;
                    case SdkPurchaseResult.Cancelled:
                        mapped = PurchaseOutcome.Cancelled;
                        break;
                    case SdkPurchaseResult.NotAvailable:
                        mapped = PurchaseOutcome.NotAvailable;
                        break;
                    case SdkPurchaseResult.SignInNeeded:
                        needsSignIn = true;
                        mapped = PurchaseOutcome.SignInNeeded;
                        break;
                    default:
                        mapped = PurchaseOutcome.Failed;
                        break;
                }
            }
            catch (Exception)
            {
                mapped = PurchaseOutcome.Failed;
            }

            onDone?.Invoke(mapped);
            return mapped;
        }
    }
}
