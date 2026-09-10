using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using FireSharp.Config;
using FireSharp.Interfaces;
using Newtonsoft.Json;
using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json.Linq;

namespace the_student_marketplace.Pages.Register
{
    public class IndexModel : PageModel
    {
        private readonly IConfiguration _configuration;
        private readonly HttpClient _httpClient;
        private IFirebaseClient _firebaseClient;

        [BindProperty]
        public string Role { get; set; }

        [BindProperty]
        public string FirstName { get; set; }

        [BindProperty]
        public string LastName { get; set; }

        [BindProperty]
        public string Email { get; set; }

        [BindProperty]
        public string CampusId { get; set; }

        [BindProperty]
        public string? GradYear { get; set; }

        [BindProperty]
        public string Password { get; set; }

        [BindProperty]
        public string ConfirmPassword { get; set; }

        public IndexModel(IConfiguration configuration, IHttpClientFactory httpClientFactory)
        {
            _configuration = configuration;
            _httpClient = httpClientFactory.CreateClient();

            var config = new FirebaseConfig
            {
                AuthSecret = _configuration["Firebase:AuthSecret"],
                BasePath = _configuration["Firebase:DatabaseUrl"]
            };
            _firebaseClient = new FireSharp.FirebaseClient(config);
        }

        public void OnGet() { }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
                return Page();

            if (Password != ConfirmPassword)
            {
                ModelState.AddModelError("", "Passwords do not match.");
                return Page();
            }

            if (!Email.EndsWith("@rcconnect.edu.za", StringComparison.OrdinalIgnoreCase))
            {
                ModelState.AddModelError("Email", "Only rcconnect.edu.za email addresses are allowed.");
                return Page();
            }

            var authResult = await CreateFirebaseUser(Email, Password);
            if (!authResult.Success)
            {
                ModelState.AddModelError("", authResult.ErrorMessage);
                return Page();
            }

            string uid = authResult.Uid;

            var userProfile = new
            {
                role = Role,
                firstName = FirstName,
                lastName = LastName,
                email = Email,
                studentId = CampusId ?? "",
                gradYear = GradYear,
                createdAt = DateTime.UtcNow.ToString("o")
            };

            try
            {
                await _firebaseClient.SetAsync($"users/{uid}", userProfile);
            }
            catch
            {
                ModelState.AddModelError("", "Account created but profile could not be saved. Please contact support.");
                return Page();
            }

            TempData["SuccessMessage"] = "Registration successful! Please log in.";
            return RedirectToPage("/Login/Index");
        }

        private async Task<(bool Success, string Uid, string ErrorMessage)> CreateFirebaseUser(string email, string password)
        {
            var apiKey = _configuration["Firebase:ApiKey"];
            var url = $"https://identitytoolkit.googleapis.com/v1/accounts:signUp?key={apiKey}";

            var payload = new { email, password, returnSecureToken = true };
            var content = new StringContent(JsonConvert.SerializeObject(payload), Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync(url, content);

            if (!response.IsSuccessStatusCode)
            {
                var errorJson = await response.Content.ReadAsStringAsync();
                var errorObj = JObject.Parse(errorJson);
                var errorMessage = errorObj["error"]?["message"]?.ToString() ?? "Registration failed.";
                return (false, null, errorMessage);
            }

            var resultJson = await response.Content.ReadAsStringAsync();
            var resultObj = JObject.Parse(resultJson);
            var uid = resultObj["localId"]?.ToString();
            return (true, uid, null);
        }
    }
}