using FireSharp.Config;
using FireSharp.Interfaces;
using FirebaseAdmin;
using Google.Apis.Auth.OAuth2;

var builder = WebApplication.CreateBuilder(args);

// Initialise Firebase Admin SDK
if (FirebaseApp.DefaultInstance == null)
{
    FirebaseApp.Create(new AppOptions
    {
        Credential = GoogleCredential.GetApplicationDefault()
    });
}

// Add services to the container.
builder.Services.AddRazorPages();
builder.Services.AddHttpClient();

// Session support (login writes to HttpContext.Session)
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Register FireSharp Firebase client as a singleton
builder.Services.AddSingleton<IFirebaseClient>(sp =>
{
    var cfg = sp.GetRequiredService<IConfiguration>();
    var config = new FirebaseConfig
    {
        AuthSecret = cfg["Firebase:AuthSecret"],
        BasePath = cfg["Firebase:DatabaseUrl"]
    };
    return new FireSharp.FirebaseClient(config);
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();           

app.UseAuthorization();

app.MapRazorPages();

app.Run();