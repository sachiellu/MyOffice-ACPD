using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using MyOfficeAcpd.Data;
using MyOfficeAcpd.DTOs;
using MyOfficeAcpd.Middleware;
using MyOfficeAcpd.Repositories;
using MyOfficeAcpd.Services;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(o => o.AddServerHeader = false);

var connectionString =
    Environment.GetEnvironmentVariable("MYOFFICE_ACPD_CONNECTION")
    ?? builder.Configuration.GetConnectionString("MyofficeAcpd")
    ?? throw new InvalidOperationException(
        "Set environment variable MYOFFICE_ACPD_CONNECTION or ConnectionStrings:MyofficeAcpd.");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddScoped<IAccountRepository, AccountRepository>();
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddSingleton<IAccountIdGenerator, AccountIdGenerator>();

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = _ =>
            new BadRequestObjectResult(new ErrorResponseDto
            {
                Message = "Request is invalid.",
                Code = "bad_request"
            });
    });
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseMiddleware<ExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();
app.MapControllers();

app.Run();

public partial class Program;