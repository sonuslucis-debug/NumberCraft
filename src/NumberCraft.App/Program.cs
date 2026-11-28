using System.Diagnostics;
using System.Text.Json;
using NumberCraft.App.Bridge;
using Photino.NET;

namespace NumberCraft.App;

internal static class Program
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [STAThread]
    private static void Main()
    {
        var baseDirectory = AppContext.BaseDirectory;
        var indexPath = Path.Combine(baseDirectory, "wwwroot", "index.html");

        var window = new PhotinoWindow()
            .SetTitle("NumberCraft")
            .SetUseOsDefaultSize(false)
            .SetSize(1180, 820)
            .SetMinSize(940, 640)
            .SetUseOsDefaultLocation(false)
            .Center()
            .SetResizable(true)
            .SetContextMenuEnabled(true)
            .SetDevToolsEnabled(true)
            .SetLogVerbosity(1);

        var iconPath = Path.Combine(baseDirectory, "Assets", "numbercraft.ico");
        if (File.Exists(iconPath))
        {
            window.SetIconFile(iconPath);
        }

        window.WebMessageReceived += (_, message) => HandleMessage(window, message);

        if (File.Exists(indexPath))
        {
            window.Load(indexPath);
        }
        else
        {
            window.LoadRawString(
                "<!doctype html><meta charset=\"utf-8\"><title>NumberCraft</title>" +
                "<body style=\"font-family:Segoe UI,sans-serif;padding:32px\">" +
                "<h1>NumberCraft</h1><p>The interface could not be found at:</p>" +
                $"<pre>{indexPath}</pre></body>");
        }

        window.WaitForClose();
    }

    private static void HandleMessage(PhotinoWindow window, string message)
    {
        ConversionRequest? request = null;

        try
        {
            request = JsonSerializer.Deserialize<ConversionRequest>(message, JsonOptions);
        }
        catch (JsonException)
        {
            // Reported below as a malformed request.
        }

        if (request is null)
        {
            window.SendWebMessage(
                JsonSerializer.Serialize(ConversionResponse.Failure(0, "Malformed request."), JsonOptions));
            return;
        }

        if (string.Equals(request.Op, "openUrl", StringComparison.OrdinalIgnoreCase))
        {
            OpenUrl(request.Url);
            window.SendWebMessage(
                JsonSerializer.Serialize(new ConversionResponse { Id = request.Id, Ok = true }, JsonOptions));
            return;
        }

        ConversionResponse response;

        try
        {
            response = ConversionService.Handle(request);
        }
        catch (Exception ex)
        {
            response = ConversionResponse.Failure(request.Id, $"Unexpected error: {ex.Message}");
        }

        window.SendWebMessage(JsonSerializer.Serialize(response, JsonOptions));
    }

    private static void OpenUrl(string? url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return;
        }

        if (uri.Scheme is not ("http" or "https"))
        {
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch
        {
            // Opening a browser is best effort.
        }
    }
}
