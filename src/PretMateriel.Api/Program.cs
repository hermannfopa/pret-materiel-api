using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using PretMateriel.Api.Demo;
using PretMateriel.Api.Services;
using PretMateriel.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

var demoActive = DemoEnLigne.EstActive(builder.Configuration);
if (demoActive)
{
    builder.AddDemoEnLigne();
}
else
{
    builder.Services.AddDbContext<PretMaterielContext>(options =>
        options.UseSqlServer(builder.Configuration.GetConnectionString("PretMateriel")));

    // En développement, les jetons et la clé viennent de « dotnet user-jwts ».
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
}

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ServicePrets>();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GestionnaireErreurs>();
builder.Services.AddControllers();

builder.Services.AddAuthorization();

builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

var app = builder.Build();

app.UseExceptionHandler();

if (demoActive)
    app.UseDemoEnLigne();

if (demoActive || app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

if (demoActive)
    app.MapDemoEnLigne();

app.Run();

// Rend la classe visible aux tests d'intégration.
public partial class Program;
