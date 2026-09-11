using FireSharp.Interfaces;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Newtonsoft.Json.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace the_student_marketplace.Pages.HomeBrowser
{
    public class IndexModel : PageModel
    {
        private readonly IFirebaseClient _firebaseClient;

        public List<ListingViewModel> Listings { get; set; } = new();
        public bool IsLoggedIn { get; set; }
        public string UserName { get; set; } = "";
        public string UserInitials { get; set; } = "";
        public string UserRole { get; set; } = "";

        public IndexModel(IFirebaseClient firebaseClient)
        {
            _firebaseClient = firebaseClient;
        }

        public async Task OnGetAsync()
        {
            var uid = HttpContext.Session.GetString("UserId");
            IsLoggedIn = !string.IsNullOrEmpty(uid);

            if (IsLoggedIn)
            {
                UserRole = HttpContext.Session.GetString("Role") ?? "buyer";

                try
                {
                    var userRes = await _firebaseClient.GetAsync($"users/{uid}");
                    if (userRes?.Body != null && userRes.Body != "null")
                    {
                        var u = JObject.Parse(userRes.Body);
                        var first = u["firstName"]?.ToString() ?? "";
                        var last = u["lastName"]?.ToString() ?? "";
                        UserName = $"{first} {last}".Trim();
                        if (string.IsNullOrWhiteSpace(UserName)) UserName = "Student";

                        var parts = UserName.Split(' ', System.StringSplitOptions.RemoveEmptyEntries);
                        if (parts.Length == 1)
                            UserInitials = parts[0].Substring(0, 1).ToUpper();
                        else if (parts.Length >= 2)
                            UserInitials = (parts[0][0].ToString() + parts[^1][0].ToString()).ToUpper();
                    }
                }
                catch { }
            }

            // Load active listings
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
                                Condition = item["condition"]?.ToString() ?? "",
                                Price = item["price"]?.Value<decimal>() ?? 0,
                                HandoffSpot = item["handoffSpot"]?.ToString() ?? ""
                            });
                        }
                    }
                }
            }
            catch { }
        }
    }

    public class ListingViewModel
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string Category { get; set; }
        public string Condition { get; set; }
        public decimal Price { get; set; }
        public string HandoffSpot { get; set; }
    }
}