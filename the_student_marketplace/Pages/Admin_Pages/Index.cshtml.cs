
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Http;

namespace the_student_marketplace.Pages.Admin
{
    public class IndexModel : PageModel
    {
        private readonly IConfiguration _configuration;

        public IndexModel(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public IActionResult OnGet()
        {
            // Retrieve the currently logged-in user's details
            var userId = HttpContext.Session.GetString("UserId");
            var role = HttpContext.Session.GetString("Role");

            // Retrieve the authorised administrator's UID
            var adminUid = _configuration["Admin:Uid"];

            // Prevent unauthorised access
            if (string.IsNullOrWhiteSpace(adminUid) ||
                !string.Equals(userId, adminUid, StringComparison.Ordinal) ||
                role != "admin")
            {
                HttpContext.Session.Clear();

                return RedirectToPage("/Login/Index");
            }

            // Allow the administrator to view the dashboard
            return Page();
        }
    }
}
