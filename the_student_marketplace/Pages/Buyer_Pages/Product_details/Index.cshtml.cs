using FireSharp.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Newtonsoft.Json.Linq;
using System.Threading.Tasks;

namespace the_student_marketplace.Pages.Product_Details
{
    public class IndexModel : PageModel
    {
        private readonly IFirebaseClient _firebaseClient;

        public string ListingId { get; set; }
        public string Title { get; set; }
        public string Category { get; set; }
        public string Condition { get; set; }
        public string Description { get; set; }
        public decimal Price { get; set; }
        public string HandoffSpot { get; set; }
        public string SellerName { get; set; } = "Verified Student";
        public string SellerInitials { get; set; } = "VS";

        public IndexModel(IFirebaseClient firebaseClient)
        {
            _firebaseClient = firebaseClient;
        }

        public async Task<IActionResult> OnGetAsync(string id)
        {
            var uid = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(uid))
                return RedirectToPage("/Login/Index");

            if (string.IsNullOrEmpty(id))
                return RedirectToPage("/Buyer_Pages/Opening_Page/Index");

            var res = await _firebaseClient.GetAsync($"listings/{id}");
            if (res?.Body == null || res.Body == "null")
                return RedirectToPage("/Buyer_Pages/Opening_Page/Index");

            var item = JObject.Parse(res.Body);

            ListingId = id;
            Title = item["title"]?.ToString() ?? "Untitled Listing";
            Category = item["category"]?.ToString() ?? "Other";
            Condition = item["condition"]?.ToString() ?? "Unknown";
            Description = item["description"]?.ToString() ?? "No description provided.";
            Price = item["price"]?.Value<decimal>() ?? 0;
            HandoffSpot = item["handoffSpot"]?.ToString() ?? "Campus Pickup";

            // Load seller name (uses sellerUid stored on the listing)
            var sellerUid = item["sellerUid"]?.ToString();
            if (!string.IsNullOrEmpty(sellerUid))
            {
                try
                {
                    var userRes = await _firebaseClient.GetAsync($"users/{sellerUid}");
                    if (userRes?.Body != null && userRes.Body != "null")
                    {
                        var u = JObject.Parse(userRes.Body);
                        var first = u["firstName"]?.ToString() ?? "";
                        var last = u["lastName"]?.ToString() ?? "";
                        SellerName = $"{first} {last}".Trim();
                        if (string.IsNullOrWhiteSpace(SellerName)) SellerName = "Verified Student";

                        var parts = SellerName.Split(' ', System.StringSplitOptions.RemoveEmptyEntries);
                        if (parts.Length == 1)
                            SellerInitials = parts[0].Substring(0, 1).ToUpper();
                        else if (parts.Length >= 2)
                            SellerInitials = (parts[0][0].ToString() + parts[^1][0].ToString()).ToUpper();
                    }
                }
                catch { }
            }

            return Page();
        }
    }
}