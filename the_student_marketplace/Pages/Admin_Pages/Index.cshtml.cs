
using FirebaseAdmin.Auth;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace the_student_marketplace.Pages.Admin
{
    public class IndexModel : PageModel
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<IndexModel> _logger;

        public IndexModel(
            IConfiguration configuration,
            ILogger<IndexModel> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public List<ManagedUser> Users { get; } = new();

        private bool IsAdministrator()
        {
            var adminUid = _configuration["Admin:Uid"];
            var sessionUid = HttpContext.Session.GetString("UserId");
            var role = HttpContext.Session.GetString("Role");

            return !string.IsNullOrWhiteSpace(adminUid)
                && string.Equals(
                    sessionUid,
                    adminUid,
                    StringComparison.Ordinal)
                && role == "admin";
        }

        public async Task<IActionResult> OnGetAsync()
        {
            if (!IsAdministrator())
            {
                HttpContext.Session.Clear();
                return RedirectToPage("/Login/Index");
            }

            try
            {
                var enumerator = FirebaseAuth.DefaultInstance
                    .ListUsersAsync(null)
                    .GetAsyncEnumerator();

                while (await enumerator.MoveNextAsync())
                {
                    var user = enumerator.Current;

                    // Never expose the administrator account
                    // to the account-management actions.
                    if (user.Uid == _configuration["Admin:Uid"])
                        continue;

                    Users.Add(new ManagedUser
                    {
                        Uid = user.Uid,
                        Email = user.Email ?? "(No email)",
                        Name = user.DisplayName ?? "",
                        Disabled = user.Disabled,
                        EmailVerified = user.EmailVerified
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Could not load Firebase users");

                ModelState.AddModelError(
                    "",
                    "Unable to retrieve Firebase users."
                );
            }

            return Page();
        }

        public async Task<IActionResult> OnPostToggleAsync(string uid)
        {
            if (!IsAdministrator())
            {
                HttpContext.Session.Clear();
                return RedirectToPage("/Login/Index");
            }

            var adminUid = _configuration["Admin:Uid"];

            if (string.IsNullOrWhiteSpace(uid) ||
                uid == adminUid)
            {
                return BadRequest("Invalid account.");
            }

            try
            {
                var user = await FirebaseAuth.DefaultInstance
                    .GetUserAsync(uid);

                bool disableAccount = !user.Disabled;

                await FirebaseAuth.DefaultInstance.UpdateUserAsync(
                    new UserRecordArgs
                    {
                        Uid = uid,
                        Disabled = disableAccount
                    });

                if (disableAccount)
                {
                    await FirebaseAuth.DefaultInstance
                        .RevokeRefreshTokensAsync(uid);
                }

                TempData["StatusMessage"] = disableAccount
                    ? "Account disabled successfully."
                    : "Account reactivated successfully.";
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to update account {Uid}",
                    uid);

                TempData["StatusMessage"] =
                    "Unable to update this account.";
            }

            return RedirectToPage("/Admin_Pages/Index");
        }

        public class ManagedUser
        {
            public string Uid { get; set; } = "";
            public string Email { get; set; } = "";
            public string Name { get; set; } = "";
            public bool Disabled { get; set; }
            public bool EmailVerified { get; set; }

            public string Label =>
                string.IsNullOrWhiteSpace(Name) ? Email : Name;

            public string Initial =>
                Label.Length > 0
                    ? Label[0].ToString().ToUpperInvariant()
                    : "?";
        }
    }
}
