using FireSharp.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Newtonsoft.Json.Linq;
using System;
using System.Threading.Tasks;

namespace the_student_marketplace.Pages.Seller_Pages.List_Item
{
    public class IndexModel : PageModel
    {
        private readonly IFirebaseClient _firebaseClient;

        [BindProperty] public string Title { get; set; }
        [BindProperty] public string Category { get; set; }
        [BindProperty] public string Condition { get; set; }
        [BindProperty] public string Description { get; set; }
        [BindProperty] public decimal Price { get; set; }
        [BindProperty] public string HandoffSpot { get; set; }

        public string SellerName { get; set; } = "Seller";
        public string SellerInitials { get; set; } = "??";

        public IndexModel(IFirebaseClient firebaseClient)
        {
            _firebaseClient = firebaseClient;
        }

        public async Task<IActionResult> OnGetAsync()
        {
            var uid = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(uid))
                return RedirectToPage("/Login/Index");

            try
            {
                var userRes = await _firebaseClient.GetAsync($"users/{uid}");
                if (userRes?.Body != null && userRes.Body != "null")
                {
                    var u = JObject.Parse(userRes.Body);
                    var first = u["firstName"]?.ToString() ?? "";
                    var last = u["lastName"]?.ToString() ?? "";
                    SellerName = $"{first} {last}".Trim();
                    if (string.IsNullOrWhiteSpace(SellerName)) SellerName = "Seller";

                    var parts = SellerName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length == 1)
                        SellerInitials = parts[0].Substring(0, 1).ToUpper();
                    else if (parts.Length >= 2)
                        SellerInitials = (parts[0][0].ToString() + parts[^1][0].ToString()).ToUpper();
                }
            }
            catch { }

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var uid = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(uid))
                return RedirectToPage("/Login/Index");

            if (string.IsNullOrWhiteSpace(Title))
            {
                ModelState.AddModelError("", "Title is required.");
                return Page();
            }

            var listingId = Guid.NewGuid().ToString("N");

            var listing = new
            {
                sellerUid = uid,
                title = Title ?? "",
                category = Category ?? "",
                condition = Condition ?? "",
                description = Description ?? "",
                price = Price,
                handoffSpot = HandoffSpot ?? "",
                status = "active",
                createdAt = DateTime.UtcNow.ToString("o")
            };

            await _firebaseClient.SetAsync($"listings/{listingId}", listing);

            return RedirectToPage("/Seller_Pages/Seller_Dashboard/Index");
        }
    }
}