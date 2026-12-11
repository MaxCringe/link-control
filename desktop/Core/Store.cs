using System;
using System.Collections.Generic;

#if WINSTORE
using Windows.Services.Store;
#endif

namespace LinkControl.Core
{
    /// <summary>
    /// Microsoft Store integration. Outside an MSIX package every call fails
    /// silently and the app stays on the Free plan.
    /// </summary>
    internal sealed class StoreService
    {
        // Replace with the Durable Add-on Store ID created in Partner Center.
        public const string ProAddOnId = "9N0000000000";

        public bool IsPro { get; private set; }
        public bool Packaged { get; private set; }

        public event Action<bool> StateChanged;

#if WINSTORE
        private StoreContext _context;

        [System.Runtime.InteropServices.ComImport]
        [System.Runtime.InteropServices.Guid("3E68D4BD-7135-4D10-8018-9FB6D9F33FA1")]
        [System.Runtime.InteropServices.InterfaceType(System.Runtime.InteropServices.ComInterfaceType.InterfaceIsIUnknown)]
        private interface IInitializeWithWindow
        {
            void Initialize(IntPtr hwnd);
        }
#endif

        public void Initialize(IntPtr hwnd)
        {
#if WINSTORE
            try
            {
                _context = StoreContext.GetDefault();
                IInitializeWithWindow init = (IInitializeWithWindow)(object)_context;
                init.Initialize(hwnd);
                Packaged = true;
                RefreshLicense();
            }
            catch (Exception)
            {
                Packaged = false;
                IsPro = false;
            }
#endif
        }

        public async void RefreshLicense()
        {
#if WINSTORE
            if (_context == null) return;
            try
            {
                StoreAppLicense license = await _context.GetAppLicenseAsync();
                bool pro = false;
                if (license != null && license.AddOnLicenses != null)
                {
                    foreach (KeyValuePair<string, StoreLicense> pair in license.AddOnLicenses)
                    {
                        if (pair.Key == ProAddOnId && pair.Value != null && pair.Value.IsActive)
                        {
                            pro = true;
                            break;
                        }
                    }
                }
                SetPro(pro);
            }
            catch (Exception)
            {
                SetPro(false);
            }
#endif
        }

        public async void Purchase()
        {
#if WINSTORE
            if (_context == null) return;
            try
            {
                StorePurchaseResult result = await _context.RequestPurchaseAsync(ProAddOnId);
                if (result != null &&
                    (result.Status == StorePurchaseStatus.Succeeded || result.Status == StorePurchaseStatus.AlreadyPurchased))
                {
                    SetPro(true);
                }
            }
            catch (Exception)
            {
                // Not packaged / no store account: stay Free.
            }
#endif
        }

        public void SetPro(bool value)
        {
            if (IsPro == value) return;
            IsPro = value;
            Action<bool> handler = StateChanged;
            if (handler != null) handler(value);
        }
    }
}
