# Wesender (.NET)

Officiële .NET SDK voor de [WeSender](https://wesender.nl) e-mail API. Werkt met .NET 6+.

[![NuGet](https://img.shields.io/nuget/v/Wesender)](https://www.nuget.org/packages/Wesender)

## Installatie

```bash
dotnet add package Wesender
```

## Gebruik

```csharp
using Wesender;

var ws = new WesenderClient(Environment.GetEnvironmentVariable("WS_API_KEY")!);

// E-mail versturen
var result = await ws.SendEmailAsync(new SendEmailOptions
{
    From    = "noreply@joudomein.nl",
    To      = "klant@voorbeeld.nl",
    Subject = "Welkom!",
    Html    = "<p>Bedankt voor je registratie.</p>",
});
Console.WriteLine($"{result.Id} — {result.Status}");

// Domeinen bekijken
var domeinen = await ws.ListDomainsAsync();
foreach (var d in domeinen)
    Console.WriteLine($"{d.Name}: SPF={d.SpfOk}");

// API-sleutel aanmaken
var sleutel = await ws.CreateApiKeyAsync("Productie");
Console.WriteLine(sleutel.Token); // ws_live_... (bewaar dit!)
```

## ASP.NET Core (dependency injection)

```csharp
// Program.cs
builder.Services.AddHttpClient<WesenderClient>(c => {
    c.BaseAddress = new Uri("https://api.wesender.nl/");
    c.DefaultRequestHeaders.Add("Authorization",
        $"Bearer {builder.Configuration["WS_API_KEY"]}");
});

// EmailService.cs
public class EmailService(WesenderClient ws)
{
    public Task VerstuurWelkomstmailAsync(string naam, string email) =>
        ws.SendEmailAsync(new SendEmailOptions
        {
            From    = "noreply@joudomein.nl",
            To      = email,
            Subject = $"Welkom, {naam}!",
            Html    = $"<h1>Hoi {naam}!</h1><p>Bedankt voor je aanmelding.</p>",
        });
}
```

## Foutafhandeling

```csharp
try
{
    await ws.SendEmailAsync(opts);
}
catch (WesenderException ex)
{
    Console.WriteLine($"Fout {ex.StatusCode}: {ex.Message}");
}
```

## Links

- [Documentatie](https://wesender.nl/docs/sdks/csharp)
- [Issues](https://github.com/wesender/wesender-dotnet/issues)
