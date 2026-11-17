using System;

namespace the_student_marketplace.Models
{
    /// <summary>
    /// Represents a listing row on the admin management table.
    /// Combines product data with moderation state (report count, computed status).
    /// </summary>
    public class AdminListingViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public double Price { get; set; }
        public string SellerName { get; set; } = string.Empty;
        public string SellerId { get; set; } = string.Empty;
        public DateTime DatePosted { get; set; }
        public string ImageUrl { get; set; } = string.Empty;
        public int StockQuantity { get; set; }

        /// <summary>
        /// Raw status from Firestore: "available", "sold", "out_of_stock", etc.
        /// </summary>
        public string RawStatus { get; set; } = string.Empty;

        /// <summary>
        /// Number of unresolved reports against this listing.
        /// </summary>
        public int ReportCount { get; set; }

        /// <summary>
        /// Computed display status for the badge: Active, Pending, Sold, Flagged.
        /// </summary>
        public string DisplayStatus
        {
            get
            {
                if (ReportCount > 0) return "flagged";
                if (RawStatus == "sold" || StockQuantity == 0) return "sold";
                if (RawStatus == "pending") return "pending";
                return "active";
            }
        }

        /// <summary>
        /// CSS class for the status badge.
        /// </summary>
        public string StatusCssClass => DisplayStatus switch
        {
            "active" => "status-active",
            "pending" => "status-pending",
            "flagged" => "status-flagged",
            "sold" => "status-sold",
            _ => "status-sold"
        };

        /// <summary>
        /// Human-readable label for the badge.
        /// </summary>
        public string DisplayStatusLabel => DisplayStatus switch
        {
            "active" => "Active",
            "pending" => "Pending",
            "flagged" => "Flagged",
            "sold" => "Sold",
            _ => "Unknown"
        };

        /// <summary>
        /// Summary counts used on the top cards.
        /// </summary>
        public string? ReportSummaryText => ReportCount switch
        {
            0 => null,
            1 => "1 report",
            _ => $"{ReportCount} reports"
        };
    }

    /// <summary>
    /// Wrapper that holds the row list and the summary totals.
    /// </summary>
    public class AdminMarketplaceDashboard
    {
        public System.Collections.Generic.List<AdminListingViewModel> Listings { get; set; } = new();
        public int TotalListings { get; set; }
        public int PendingModeration { get; set; }
        public int FlaggedItems { get; set; }
    }
}