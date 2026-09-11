using FireSharp.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace the_student_marketplace.Pages.Seller_Pages.Seller_Dashboard
{
    public class IndexModel : PageModel
    {
        private readonly IFirebaseClient _firebaseClient;

        public List<ListingViewModel> Listings { get; set; } = new();
        public string SellerName { get; set; } = "Seller";
        public string SellerInitials { get; set; } = "??";

        public IndexModel(IFirebaseClient firebaseClient)
        {
            _firebaseClient = firebaseClient;
        }

        public IActionResult OnGetLogout()
        {
            HttpContext.Session.Clear();
            return RedirectToPage("/Login/Index");
        }

        public async Task<IActionResult> OnGetAsync()
        {
            var uid = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(uid))
                return RedirectToPage("/Login/Index");

            // Load seller name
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
                    if (parts.Length > 0)
                        SellerInitials = string.Concat(parts.Select(p => p[0])).ToUpper();
                }
            }
            catch { }

            // Load this seller's listings
            try
            {
                var res = await _firebaseClient.GetAsync("listings");
                if (res?.Body != null && res.Body != "null")
                {
                    var all = JObject.Parse(res.Body);
                    foreach (var prop in all)
                    {
                        var item = prop.Value;
                        if (item["sellerUid"]?.ToString() == uid)
                        {
                            Listings.Add(new ListingViewModel
                            {
                                Id = prop.Key,
                                Title = item["title"]?.ToString() ?? "Untitled",
                                Description = item["description"]?.ToString() ?? "",
                                Category = item["category"]?.ToString() ?? "",
                                Price = item["price"]?.Value<decimal>() ?? 0,
                                Status = item["status"]?.ToString() ?? "active"
                            });
                        }
                    }
                }
            }
            catch { }

            return Page();
        }
    }

    public class ListingViewModel
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string Category { get; set; }
        public decimal Price { get; set; }
        public string Status { get; set; }
    }
}