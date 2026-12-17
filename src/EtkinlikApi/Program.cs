using System.Text.Json.Serialization;
using EtkinlikApi.Data;
using EtkinlikApi.Endpoints;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddValidation();

builder.Services.AddProblemDetails(opt =>
{
    opt.CustomizeProblemDetails = ctx =>
    {
        ctx.ProblemDetails.Instance = $"{ctx.HttpContext.Request.Method} {ctx.HttpContext.Request.Path}";
        ctx.ProblemDetails.Extensions["traceId"] = ctx.HttpContext.TraceIdentifier;
        ctx.ProblemDetails.Extensions["zaman"] = DateTimeOffset.Now;
        if (ctx.ProblemDetails is HttpValidationProblemDetails)
            ctx.ProblemDetails.Title = "Gönderilen veriler doğrulamadan geçemedi.";
        else if (ctx.Exception is BadHttpRequestException)
            ctx.ProblemDetails.Title = "İstek okunamadı (geçersiz JSON veya değer).";
    };
});

builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddOpenApi();

builder.Services.AddSingleton<IEtkinlikDeposu, BellekEtkinlikDeposu>();

var app = builder.Build();

app.UseExceptionHandler(new ExceptionHandlerOptions
{
    StatusCodeSelector = ex => ex is BadHttpRequestException bad ? bad.StatusCode : StatusCodes.Status500InternalServerError
});
app.UseStatusCodePages();
app.UseDefaultFiles();
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx => ctx.Context.Response.Headers.CacheControl = "no-cache, no-store, must-revalidate"
});

app.MapOpenApi();
app.MapScalarApiReference(o => o
    .WithTitle("Etkinlik Kayıt API")
    .WithTheme(ScalarTheme.BluePlanet));

app.MapEtkinlikEndpoints();

app.MapGet("/saglik", () => TypedResults.Ok(new { durum = "Çalışıyor", zaman = DateTimeOffset.Now }))
   .WithTags("Sistem");

app.Run();

public partial class Program;
