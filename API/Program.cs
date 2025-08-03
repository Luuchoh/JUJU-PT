using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Serilog;
using System;
using System.IO;
using Microsoft.Extensions.DependencyInjection;
using DataAccess.Data;

namespace ProjectAPI.API
{
    public class Program
    {
        public static void Main(string[] args)
        {
            // Configuración básica de Serilog para consola
            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .WriteTo.Console()
                .WriteTo.File("logs/log-.txt", rollingInterval: RollingInterval.Day)
                .CreateLogger();

            try
            {
                Log.Information("Iniciando la aplicación...");
                var host = CreateHostBuilder(args).Build();
                
                // Verificar la base de datos
                using (var scope = host.Services.CreateScope())
                {
                    var services = scope.ServiceProvider;
                    try
                    {
                        var context = services.GetRequiredService<JujuTestContext>();
                        Log.Information("Probando conexión a la base de datos...");
                        var canConnect = context.Database.CanConnect();
                        Log.Information("Conexión a la base de datos: {0}", canConnect ? "ÉXITO" : "FALLIDA");
                    }
                    catch (Exception ex)
                    {
                        Log.Error(ex, "Error al conectar con la base de datos");
                        throw;
                    }
                }

                host.Run();
            }
            catch (Exception ex)
            {
                Log.Fatal(ex, "Error fatal al iniciar la aplicación");
                throw;
            }
            finally
            {
                Log.CloseAndFlush();
            }
        }

        public static IHostBuilder CreateHostBuilder(string[] args) =>
            Host.CreateDefaultBuilder(args)
                .UseSerilog()
                .ConfigureWebHostDefaults(webBuilder =>
                {
                    webBuilder
                        .UseStartup<Startup>()
                        .UseUrls("http://localhost:5000");
                });
    }
}