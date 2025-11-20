using FileBrowser.Services;
using FileBrowser.Models;

namespace FileBrowser {
    public class Program {
        public static void Main(string[] args) {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.

            builder.Services.AddControllers();
            builder.Services.Configure<FileBrowserOptions>(
                builder.Configuration.GetSection("FileBrowser"));
            builder.Services.AddSingleton<IFileSystemService, FileSystemService>();

            var app = builder.Build();

            // Configure the HTTP request pipeline.

            app.UseHttpsRedirection();
            app.UseDefaultFiles();
            app.UseStaticFiles();

            app.MapControllers();

            app.Run();
        }
    }
}