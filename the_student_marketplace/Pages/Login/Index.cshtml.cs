using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using FireSharp.Interfaces;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace the_student_marketplace.Pages.Login
{
    public class IndexModel : PageModel
    {
        private readonly IConfiguration _configuration;
        private readonly HttpClient _httpClient;
        private readonly IFirebaseClient _firebaseClient;

        [BindProperty] public string Email { get; set; }
        [BindProperty] public string Password { get; set; }

        public IndexModel(IConfiguration configuration,
                          IHttpClientFactory httpClientFactory,
                          IFirebaseClient firebaseClient)
        {
            _configuration = configuration;
            _httpClient = httpClientFactory.CreateClient();
            _firebaseClient = firebaseClient;
        }

        public void OnGet() { }

        public IActionResult OnGetLogout()
        {
            HttpContext.Session.Clear();
            return RedirectToPage("/Login/Index");
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password))
            {
                ModelState.AddModelError("", "Email and password are required.");
                return Page();
            }

            var apiKey = _configuration["Firebase:ApiKey"];
            var url = $"https://identitytoolkit.googleapis.com/v1/accounts:signInWithPassword?key={apiKey}";

            var payload = new { email = Email, password = Password, returnSecureToken = true };
            var content = new StringContent(JsonConvert.SerializeObject(payload), Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync(url, content);

            if (!response.IsSuccessStatusCode)
            {
                var errorJson = await response.Content.ReadAsStringAsync();
                var code = JObject.Parse(errorJson)["error"]?["message"]?.ToString() ?? "UNKNOWN";

                var friendly = code switch
                {
                    "EMAIL_NOT_FOUND" => "No account found with that email.",
                    "INVALID_PASSWORD" => "Incorrect password. Please try again.",
                    "INVALID_LOGIN_CREDENTIALS" => "Invalid email or password.",
                    "USER_DISABLED" => "This account has been disabled.",
                    "TOO_MANY_ATTEMPTS_TRY_LATER" => "Too many attempts. Please try again later.",
                    _ => "Login failed. Please try again."
                };
                ModelState.AddModelError("", friendly);
                return Page();
            }

            var resultJson = await response.Content.ReadAsStringAsync();
            var resultObj = JObject.Parse(resultJson);
            var uid = resultObj["localId"]?.ToString();
            var idToken = resultObj["idToken"]?.ToString();

            HttpContext.Session.SetString("UserId", uid ?? "");
            HttpContext.Session.SetString("UserEmail", Email);
            HttpContext.Session.SetString("IdToken", idToken ?? "");

            // Retrieve the authorised administrator's UID
            var adminUid = _configuration["Admin:Uid"];

            // Verify administrator privileges
            if (string.IsNullOrWhiteSpace(adminUid) ||
                !string.Equals(uid, adminUid, StringComparison.Ordinal))
            {
                ModelState.AddModelError(
                    "",
                    "Access denied. This account does not have administrator privileges."
                );

                return Page();
            }

            // Store the authenticated administrator's details
            HttpContext.Session.SetString("UserId", uid!);
            HttpContext.Session.SetString("UserEmail", Email);
            HttpContext.Session.SetString("IdToken", idToken ?? "");
            HttpContext.Session.SetString("Role", "admin");

            // Redirect to the administration dashboard
            return RedirectToPage("/Admin_Pages/Index");
        }
    }
}