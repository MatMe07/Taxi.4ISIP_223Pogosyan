using dotenv.net;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Data.SqlClient;
using Microsoft.IdentityModel.Tokens;
using OfficeOpenXml;
using QuestPDF.Infrastructure;
using System.Text;
using System.Threading.Channels;
using Taxi;
using Taxi.API.Server;
using Taxi.API.Server.Hubs;
using Taxi.API.Server.Models;
using Taxi.API.Server.Services;
using Taxi.Core.Models.Order;

DotEnv.Load();

var builder = WebApplication.CreateBuilder(args);
ExcelPackage.License.SetNonCommercialPersonal("MatMe");
QuestPDF.Settings.License = LicenseType.Community;

builder.Services.Configure<JwtOptions>(
    builder.Configuration.GetSection(JwtOptions.SectionName));

var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
    ?? throw new InvalidOperationException("Error Jwt .env");

var signKey = jwt.GetSymmetricSecurityKey();

var validation = new TokenValidationParameters
{
    ValidateIssuer = true,
    ValidIssuer = jwt.Issuer,

    ValidateAudience = true,
    ValidAudience = jwt.Audience,

    ValidateIssuerSigningKey = true,
    IssuerSigningKey = signKey,

    ValidateLifetime = false,
    NameClaimType = "name",
    RoleClaimType = "role"
};


builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = true;
        options.TokenValidationParameters = validation;
    });

builder.Services.AddSignalR();
builder.Services.AddControllersWithViews();

builder.Services.AddAuthorization();

builder.Services.AddScoped<Authorization>();



builder.Services.AddControllers();
builder.Services.AddDbContext<TaxiBaseContext>();



builder.Services.AddHttpClient<GeocodeService>();
builder.Services.AddHttpClient<RoutingService>();

builder.Services.AddTransient<CaptchaService>();


builder.Services.AddMemoryCache(opt => { opt.SizeLimit = 100000; });
builder.Services.AddSingleton<MemoryCache>();


builder.Services.AddTransient<VehiclesServices>();
builder.Services.AddTransient<TariffService>();
builder.Services.AddTransient<PaymentsService>();
builder.Services.AddTransient<OrderService>();
builder.Services.AddTransient<DriverAssignmentService>();


builder.Services.AddTransient<PoesdkaService>();
builder.Services.AddTransient<MaintenanceService>();
builder.Services.AddTransient<VehicleDocumentsService>();
builder.Services.AddTransient<WaybillService>();
builder.Services.AddTransient<UsersService>();
builder.Services.AddTransient<GenerationFilesService>();

builder.Services.AddSingleton<TariffCalculator>();

var channel = Channel.CreateBounded<int>(new BoundedChannelOptions(10));
builder.Services.AddSingleton(channel);
builder.Services.AddHostedService<OrderDispatcherWorder>();


builder.Services.AddTransient<ProfileService>();

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

app.UseDefaultFiles();
app.UseStaticFiles();

// Configure the HTTP request pipeline.
//var httpClient = new HttpClient();
//var geocodeService = new GeocodeService(httpClient);
//var routingService = new RoutingService(httpClient);

//app.MapGet("/geocode", geocodeService.GeocodeAsync);
//app.MapGet("/getRoute", routingService.GetRouteAsync);

app.MapControllers();

app.MapGet("gets", ()=>"hello world");

app.MapHub< RideHub>("/hubs/ride");
//app.mapsi


//app.MapPost("/register", )

app.Run(); 
