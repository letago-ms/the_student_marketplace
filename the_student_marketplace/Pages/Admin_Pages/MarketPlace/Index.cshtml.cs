using Microsoft.AspNetCore.Mvc.RazorPages;
using the_student_marketplace.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;

namespace the_student_marketplace.Pages.Admin_Pages.Marketplace
{
    public class IndexModel : PageModel
    {
        private readonly ILogger<IndexModel> _logger;
        private readonly IConfiguration _configuration;

        public IndexModel(
            ILogger<IndexModel> logger,
            IConfiguration configuration)
        {
            _logger = logger;
            _configuration = configuration;
        }

        /// <summary>
        /// Data shown on the page. Populated in OnGet (or in a service).
        /// </summary>
        public AdminMarketplaceDashboard Dashboard { get; set; } = new();

        // Filter values from the query string
        public string SearchQuery { get; set; } = string.Empty;
        public string CategoryFilter { get; set; } = "all";
        public string StatusFilter { get; set; } = "all";

        public IActionResult OnGet(string? q, string? category, string? status)
        {
            // Check administrator authentication
            var userId = HttpContext.Session.GetString("UserId");
            var role = HttpContext.Session.GetString("Role");
            var adminUid = _configuration["Admin:Uid"];

            if (string.IsNullOrWhiteSpace(adminUid) ||
                userId != adminUid ||
                role != "admin")
            {
                HttpContext.Session.Clear();
                return RedirectToPage("/Login/Index");
            }

            // Apply marketplace filters
            SearchQuery = q ?? string.Empty;
            CategoryFilter = string.IsNullOrEmpty(category) ? "all" : category;
            StatusFilter = string.IsNullOrEmpty(status) ? "all" : status;

            Dashboard = LoadDashboard();

            return Page();
        }

        /// <summary>
        /// In a real app, this queries Firestore/your DB.
        /// For now, we provide sample data so the UI renders.
        /// Replace the body with your real data source.
        /// </summary>
        private AdminMarketplaceDashboard LoadDashboard()
        {
            var sampleListings = new List<AdminListingViewModel>
            {
                new()
                {
                    Id = "ITM-8821",
                    Title = "Calculus Early Transcendentals 8th Ed.",
                    Category = "Books",
                    Price = 45.00,
                    SellerName = "jsmith12",
                    SellerId = "user_001",
                    DatePosted = new DateTime(2024, 10, 24),
                    StockQuantity = 2,
                    RawStatus = "available",
                    ReportCount = 0
                },
                new()
                {
                    Id = "ITM-7634",
                    Title = "Dorm Mini Fridge - Excellent Condition",
                    Category = "Electronics",
                    Price = 80.00,
                    SellerName = "alex_m",
                    SellerId = "user_002",
                    DatePosted = new DateTime(2024, 10, 23),
                    StockQuantity = 1,
                    RawStatus = "pending",
                    ReportCount = 1
                },
                new()
                {
                    Id = "ITM-4421",
                    Title = "IKEA Desk Lamp",
                    Category = "Furniture",
                    Price = 15.00,
                    SellerName = "sara_k",
                    SellerId = "user_003",
                    DatePosted = new DateTime(2024, 10, 23),
                    StockQuantity = 1,
                    RawStatus = "available",
                    ReportCount = 3
                },
                new()
                {
                    Id = "ITM-9912",
                    Title = "Organic Chemistry 8th Ed.",
                    Category = "Books",
                    Price = 85.00,
                    SellerName = "m.jones",
                    SellerId = "user_004",
                    DatePosted = new DateTime(2024, 10, 22),
                    StockQuantity = 0,
                    RawStatus = "sold",
                    ReportCount = 0
                }
            };

            // Apply filters
            var filtered = sampleListings.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(SearchQuery))
            {
                var q = SearchQuery.ToLowerInvariant();
                filtered = filtered.Where(l =>
                    l.Title.ToLowerInvariant().Contains(q) ||
                    l.SellerName.ToLowerInvariant().Contains(q) ||
                    l.Id.ToLowerInvariant().Contains(q));
            }

            if (CategoryFilter != "all")
                filtered = filtered.Where(l => l.Category == CategoryFilter);

            if (StatusFilter != "all")
                filtered = filtered.Where(l => l.DisplayStatus == StatusFilter);

            var result = filtered.ToList();

            return new AdminMarketplaceDashboard
            {
                Listings = result,
                TotalListings = result.Count,
                PendingModeration = result.Count(l => l.DisplayStatus == "pending"),
                FlaggedItems = result.Count(l => l.DisplayStatus == "flagged")
            };
        }
    }
}