using Microsoft.EntityFrameworkCore;
using SelfOrderSystem.Data;
using SelfOrderSystem.Services;
using SelfOrderSystem.Hubs; 
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using SelfOrderSystem.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

//追加
builder.Services.AddDbContext<AppDbContext>(
    options =>options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));
//////////
///
builder.Services.AddDistributedMemoryCache();                    // Sessionの保存領域としてアプリのメモリを使う


builder.Services.AddSession(options =>                           // Session機能を登録 
{
    options.IdleTimeout = TimeSpan.FromHours(2);                     // 2時間操作がなければ期限切れ 
    options.Cookie.HttpOnly = true;                              // JavaScriptからSession IDを読めないようにする
    options.Cookie.IsEssential = true;                           // Session ID用Cookieを必須Cookieとして扱う
});

builder.Services.AddHttpContextAccessor();                       // Controller以外のクラスからHttpContextを取得できるようにする
builder.Services.AddScoped<CartService>();                       // CartServiceをDIへ登録しControllerで受け取れるようにする

//////
///

builder.Services.AddScoped<IOrderService, OrderService>();　　//サービス層を作成したことによる追加
builder.Services.AddSignalR();

// スタッフのパスワード照合用のサービス 
builder.Services.AddScoped<IPasswordHasher<StaffUser>, 
PasswordHasher<StaffUser>>(); 
// Cookie を使ったログイン方式を登録 
builder.Services.AddAuthentication( 
CookieAuthenticationDefaults.AuthenticationScheme) 
       .AddCookie(options => 
       { 
           options.LoginPath = "/Account/Login";        
           // 未ログイン時の遷移先
           options.AccessDeniedPath = "/Account/Denied"; // 権限不足時の遷移先
           options.Cookie.HttpOnly = true;             
           // JavaScript から読み取り不可 
           options.Cookie.SecurePolicy = CookieSecurePolicy.Always; // HTTPS 限定 
           options.ExpireTimeSpan = TimeSpan.FromHours(8); // 認証チケットの有効期間 
           }); 
builder.Services.AddAuthorization(); 


var app = builder.Build();

//追加 
if (app.Environment.IsDevelopment()) {
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await SeedData.InitializeAsync(db);
}
/////

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment()) {
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();                                                // このリクエストでSessionを使えるようにする
app.UseAuthorization();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapHub<StaffOrdersHub>("/staffOrdersHub");

//初回のみスタッフアカウントを登録
await StaffAccountSeeder.InitializeAsync(app.Services);

app.Run();


