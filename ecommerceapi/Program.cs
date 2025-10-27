using System.Text;
using EcommerceApp.Data; // Ensure this matches your namespace
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text.Json.Serialization; // Required for ReferenceHandler

var builder = WebApplication.CreateBuilder(args);

// --- START SERVICE CONFIGURATION ---

// 1. Add DbContext
// Reads connection string from appsettings.json
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found."))); // Added null check

// 2. Configure JWT Bearer Authentication
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        var jwtKey = builder.Configuration.GetSection("Jwt:Key").Value
                     ?? throw new InvalidOperationException("Jwt:Key is not configured in appsettings.json");

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateIssuer = false, // Not validating issuer in this simplified setup
            ValidateAudience = false // Not validating audience in this simplified setup
        };
    });

// 3. Add API Controller support & Configure JSON options
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        // Handle potential object cycles in your entity relationships (e.g., User -> Orders -> User)
        // ReferenceHandler.IgnoreCycles prevents infinite loops during JSON serialization.
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;

        // Optional: Exclude null properties from the JSON output to make it cleaner
        // options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    });

// 4. Configure Swagger/OpenAPI for API documentation and testing UI
builder.Services.AddEndpointsApiExplorer(); // Necessary for Minimal APIs and Swagger
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "EcommerceApp API", // Descriptive title for Swagger UI
        Version = "v1",
        Description = "API for the Ecommerce Application" // Optional description
    });

    // Configure Swagger to include an 'Authorize' button for JWT
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization", // Header name
        Type = SecuritySchemeType.ApiKey, // Using API Key input for Bearer token
        Scheme = "Bearer", // Scheme name
        BearerFormat = "JWT", // Token format
        In = ParameterLocation.Header, // Token location
        Description = "Introduce 'Bearer' [espacio] y luego tu token JWT." // Instructions
    });

    // Make Swagger UI require the Bearer token for locked endpoints
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer" // Must match the AddSecurityDefinition ID
                }
            },
            new string[] {} // No specific scopes required in this setup
        }
    });
});

// 5. ADD CORS POLICY - Crucial for allowing frontend access
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", // Define a policy named "AllowAll"
        policy =>
        {
            policy.AllowAnyOrigin() // Allow requests from any domain (good for development, restrict in production)
                  .AllowAnyHeader() // Allow any HTTP header (like Content-Type, Authorization)
                  .AllowAnyMethod(); // Allow any HTTP method (GET, POST, PUT, DELETE, etc.)
        });
});

// --- END SERVICE CONFIGURATION ---

var app = builder.Build();

// --- START HTTP REQUEST PIPELINE CONFIGURATION ---

// Configure the pipeline for handling incoming requests

// Enable Swagger and Swagger UI only in the Development environment
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        // Set the Swagger endpoint URL
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "EcommerceApp API V1");
        // Optionally, make Swagger UI the default page in development
        // c.RoutePrefix = string.Empty;
    });
}

app.UseHttpsRedirection(); // Automatically redirect HTTP requests to HTTPS

app.UseRouting(); // Marks the position in the middleware pipeline where routing decisions are made

// ACTIVATE THE CORS POLICY! Must be placed after UseRouting and before UseAuthorization.
app.UseCors("AllowAll");

app.UseAuthentication(); // Adds authentication middleware (checks for valid JWT token)
app.UseAuthorization(); // Adds authorization middleware (checks token claims/roles against endpoint requirements)

app.MapControllers(); // Maps attribute-routed controllers (like ours)

// --- END HTTP REQUEST PIPELINE CONFIGURATION ---

app.Run(); // Start the web server and listen for requests

