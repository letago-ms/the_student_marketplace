using FireSharp.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Newtonsoft.Json.Linq;
using System;
using System.Threading.Tasks;

namespace the_student_marketplace.Pages.Seller_Pages.Edit_Listing
{
    public class IndexModel : PageModel
    {
        private readonly IFirebaseClient _firebaseClient;

        [BindProperty] public string ListingId { get; set; }
        [BindProperty] public string Title { get; set; }
        [BindProperty] public string Category { get; set; }
        [BindProperty] public string Condition { get; set; }
        [BindProperty] public string Description { get; set; }
        [BindProperty] public decimal Price { get; set; }
        [BindProperty] public string Location { get; set; }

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
                return RedirectToPage("/Seller_Pages/Seller_Dashboard/Index");

            var res = await _firebaseClient.GetAsync($"listings/{id}");
            if (res?.Body == null || res.Body == "null")
                return RedirectToPage("/Seller_Pages/Seller_Dashboard/Index");

            var item = JObject.Parse(res.Body);

            // Make sure the seller owns this listing
            if (item["sellerUid"]?.ToString() != uid)
                return RedirectToPage("/Seller_Pages/Seller_Dashboard/Index");

            ListingId = id;
            Title = item["title"]?.ToString() ?? "";
            Category = item["category"]?.ToString() ?? "";
            Condition = item["condition"]?.ToString() ?? "";
            Description = item["description"]?.ToString() ?? "";
            Price = item["price"]?.Value<decimal>() ?? 0;
            Location = item["handoffSpot"]?.ToString() ?? "";

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var uid = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(uid))
                return RedirectToPage("/Login/Index");

            if (string.IsNullOrEmpty(ListingId))
                return RedirectToPage("/Seller_Pages/Seller_Dashboard/Index");

            var updated = new
            {
                sellerUid = uid,
                title = Title ?? "",
                category = Category ?? "",
                condition = Condition ?? "",
                description = Description ?? "",
                price = Price,
                handoffSpot = Location ?? "",
                status = "active",
                updatedAt = DateTime.UtcNow.ToString("o")
            };

            await _firebaseClient.UpdateAsync($"listings/{ListingId}", updated);

            return RedirectToPage("/Seller_Pages/Seller_Dashboard/Index");
        }

        public async Task<IActionResult> OnPostDeleteAsync()
        {
            var uid = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(uid))
                return RedirectToPage("/Login/Index");

            if (!string.IsNullOrEmpty(ListingId))
            {
                // Verify ownership before deleting
                var res = await _firebaseClient.GetAsync($"listings/{ListingId}");
                if (res?.Body != null && res.Body != "null")
                {
                    var item = JObject.Parse(res.Body);
                    if (item["sellerUid"]?.ToString() == uid)
                    {
                        await _firebaseClient.DeleteAsync($"listings/{ListingId}");
                    }
                }
            }

            return RedirectToPage("/Seller_Pages/Seller_Dashboard/Index");
        }
    }
}