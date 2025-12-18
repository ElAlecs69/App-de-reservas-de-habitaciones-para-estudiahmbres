using System.Text.Json;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Http;
using CS97xx; // Usa tu SDK real

var builder = WebApplication.CreateBuilder(args);

// Habilitar CORS para permitir acceso desde tu HTML
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

var app = builder.Build();

app.UseCors("AllowAll");

// --- Estado interno del servidor local ---
bool isCapturing = false;
int progress = 0;
string lastTemplate = "";

// --- Ruta: iniciar captura ---
app.MapPost("/captureFingerprint", async (HttpContext ctx) =>
{
    if (isCapturing)
        return Results.BadRequest(new { status = "busy" });

    isCapturing = true;
    progress = 0;

    Console.WriteLine("[C#] Iniciando captura...");

    // Crear buffers
    byte[] imageBuffer = new byte[CS97xxApi.IMAGE_BUFFER_SIZE];
    byte[] templateBuffer = new byte[CS97xxApi.TEMPLATE_BUFFER_SIZE];

    // Simular progreso mientras se captura
    _ = Task.Run(async () =>
    {
        try
        {
            // Paso 1: Captura de imagen
            progress = 10;
            int capture = CS97xxApi.CaptureImage(imageBuffer);

            if (capture != 0)
            {
                Console.WriteLine("[C#] Error capturando: " + capture);
                progress = 0;
                isCapturing = false;
                return;
            }

            progress = 60;

            // Paso 2: Generar template
            int templ = CS97xxApi.GenerateTemplate(imageBuffer, templateBuffer);

            if (templ != 0)
            {
                Console.WriteLine("[C#] Error generando template: " + templ);
                progress = 0;
                isCapturing = false;
                return;
            }

            progress = 90;

            // Convertir template
            lastTemplate = Convert.ToBase64String(templateBuffer);

            Console.WriteLine("[C#] Template generado OK");

            await Task.Delay(500);
            progress = 100;

            isCapturing = false;
        }
        catch (Exception ex)
        {
            Console.WriteLine("[C#] Error: " + ex.Message);
            isCapturing = false;
        }
    });

    return Results.Ok(new { status = "started" });
});

// --- Ruta: consultar progreso ---
app.MapGet("/status", () =>
{
    string state =
        progress == 0 && !isCapturing ? "waiting" :
        progress < 60 ? "capturing" :
        progress < 100 ? "processing" :
        "completed";

    return Results.Json(new
    {
        status = state,
        progress = progress
    });
});

// --- Ruta: obtener template generado ---
app.MapGet("/lastTemplate", () =>
{
    return Results.Json(new
    {
        templateBase64 = lastTemplate
    });
});

// Iniciar servidor
Console.WriteLine(">>> Servidor local de huellas corriendo en http://localhost:9010");
app.Run("http://localhost:9010");
