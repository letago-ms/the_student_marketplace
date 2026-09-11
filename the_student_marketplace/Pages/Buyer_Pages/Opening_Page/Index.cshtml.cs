using FireSharp.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace the_student_marketplace.Pages.Buyer_Pages.Opening_Page
{
    public class IndexModel : PageModel
    {
        private readonly IFirebaseClient _firebaseClient;

        public List<ListingViewModel> Listings { get; set; } = new();
        public string BuyerName { get; set; } = "Buyer";
        public string BuyerInitials { get; set; } = "??";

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

            // Load buyer name
            try
            {
                var userRes = await _firebaseClient.GetAsync($"users/{uid}");
                if (userRes?.Body != null && userRes.Body != "null")
                {
                    var u = JObject.Parse(userRes.Body);
                    var first = u["firstName"]?.ToString() ?? "";
                    var last = u["lastName"]?.ToString() ?? "";
                    BuyerName = $"{first} {last}".Trim();
                    if (string.IsNullOrWhiteSpace(BuyerName)) BuyerName = "Buyer";

                    var parts = BuyerName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length == 1)
                        BuyerInitials = parts[0].Substring(0, 1).ToUpper();
                    else if (parts.Length >= 2)
                        BuyerInitials = (parts[0][0].ToString() + parts[^1][0].ToString()).ToUpper();
                }
            }
            catch { }

            // Load all active listings
            try
            {
                var res = await _firebaseClient.GetAsync("listings");
                if (res?.Body != null && res.Body != "null")
                {
                    var all = JObject.Parse(res.Body);
                    foreach (var prop in all)
                    {
                        var item = prop.Value;
                        if (item["status"]?.ToString() == "active")
                        {
                            Listings.Add(new ListingViewModel
                            {
                                Id = prop.Key,
                                Title = item["title"]?.ToString() ?? "Untitled",
                                Description = item["description"]?.ToString() ?? "",
                                Category = item["category"]?.ToString() ?? "",
                                FilterCategory = MapCategory(item["category"]?.ToString()),
                                Condition = item["condition"]?.ToString() ?? "",
                                Price = item["price"]?.Value<decimal>() ?? 0,
                                HandoffSpot = item["handoffSpot"]?.ToString() ?? ""
                            });
                        }
                    }
                }
            }
            catch { }

            return Page();
        }

        private static string MapCategory(string category)
        {
            if (string.IsNullOrEmpty(category)) return "other";
            var c = category.ToLowerInvariant();

            if (c.Contains("textbook") || c.Contains("notes")) return "textbook";
            if (c.Contains("calculator") || c.Contains("electronic") || c.Contains("tech")) return "tech";
            if (c.Contains("dorm") || c.Contains("furniture")) return "dorm";
            if (c.Contains("sweet") || c.Contains("drink") || c.Contains("snack")) return "snacks";
            return "other";
        }
    }

    public class ListingViewModel
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string Category { get; set; }
        public string FilterCategory { get; set; }
        public string Condition { get; set; }
        public decimal Price { get; set; }
        public string HandoffSpot { get; set; }
    }
}