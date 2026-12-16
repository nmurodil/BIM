using System;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace ArchHelper.Commands
{
    /// <summary>AI Render natijasi: rasm baytlari yoki xato matni.</summary>
    public class AiRenderResult
    {
        public byte[]? Bytes { get; set; }

        public string? Error { get; set; }

        public bool Ok => Bytes is not null && Bytes.Length > 0;
    }

    /// <summary>
    /// Bepul AI rasm xizmati: Pollinations (kalitsiz ishlaydi).
    /// Matn (prompt) dan rasm yasaydi. Kalitsiz rejimda 45 soniyada 1 rasm chiqadi,
    /// shuning uchun server "Retry after Ns" desa, kutib qayta so'raydi.
    /// </summary>
    public static class AiRenderClient
    {
        private static readonly HttpClient Http = CreateClient();

        private static readonly Regex RetryPattern =
            new Regex(@"Retry after\s+(\d+)\s*s", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static HttpClient CreateClient()
        {
            HttpClient client = new HttpClient { Timeout = TimeSpan.FromMinutes(3) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("BIM-ArchHelper/1.0");
            return client;
        }

        /// <summary>Matndan rasm yasaydi. Rasm baytlari JPEG yoki PNG bo'ladi.</summary>
        public static async Task<AiRenderResult> RenderAsync(string prompt, int width, int height, int seed,
            string? key, CancellationToken cancel)
        {
            string text = (prompt ?? string.Empty).Trim();
            if (text.Length == 0)
            {
                return new AiRenderResult { Error = "Tavsif bo'sh. Binoni nimalardan iboratligini yozing." };
            }

            string apiKey = (key ?? string.Empty).Trim();

            string address = "https://image.pollinations.ai/prompt/" + Uri.EscapeDataString(text) +
                "?width=" + width.ToString(CultureInfo.InvariantCulture) +
                "&height=" + height.ToString(CultureInfo.InvariantCulture) +
                "&seed=" + seed.ToString(CultureInfo.InvariantCulture) +
                "&nologo=true";

            if (apiKey.Length > 0)
            {
                address += "&key=" + Uri.EscapeDataString(apiKey);
            }

            for (int attempt = 0; attempt < 4; attempt++)
            {
                cancel.ThrowIfCancellationRequested();

                using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, address);
                if (apiKey.Length > 0)
                {
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
                }

                using HttpResponseMessage response = await Http
                    .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancel)
                    .ConfigureAwait(false);

                byte[] body = await response.Content.ReadAsByteArrayAsync(cancel).ConfigureAwait(false);
                string? type = response.Content.Headers.ContentType?.MediaType;

                if (response.IsSuccessStatusCode && type is not null &&
                    type.StartsWith("image/", StringComparison.OrdinalIgnoreCase) && body.Length > 100)
                {
                    return new AiRenderResult { Bytes = body };
                }

                string detail = ReadError(body);
                int wait = RetrySeconds(detail);

                bool busy = response.StatusCode == HttpStatusCode.PaymentRequired ||
                            response.StatusCode == HttpStatusCode.TooManyRequests ||
                            response.StatusCode == HttpStatusCode.ServiceUnavailable;

                if (busy)
                {
                    if (attempt == 3)
                    {
                        return new AiRenderResult
                        {
                            Error = "Server band. " + (wait > 0
                                ? "Taxminan " + wait + " soniyadan keyin qayta urinib ko'ring."
                                : "Biroz kutib qayta urinib ko'ring."),
                        };
                    }

                    if (wait <= 0)
                    {
                        wait = 15 + (attempt * 10);
                    }

                    // Juda uzoq kutish foydalanuvchini kuttirib qo'yadi.
                    wait = Math.Min(wait, 75);
                    await Task.Delay(TimeSpan.FromSeconds(wait), cancel).ConfigureAwait(false);
                    continue;
                }

                return new AiRenderResult
                {
                    Error = detail.Length > 0 ? detail : "Xato: HTTP " + ((int)response.StatusCode),
                };
            }

            return new AiRenderResult { Error = "Rasm chiqmadi. Keyinroq qayta urinib ko'ring." };
        }

        /// <summary>Server xato javobidan odam o'qiydigan matnni oladi.</summary>
        private static string ReadError(byte[] body)
        {
            if (body is null || body.Length == 0)
            {
                return string.Empty;
            }

            string raw = Encoding.UTF8.GetString(body).Trim();

            try
            {
                using JsonDocument json = JsonDocument.Parse(raw);
                if (json.RootElement.TryGetProperty("error", out JsonElement error))
                {
                    if (error.ValueKind == JsonValueKind.Object &&
                        error.TryGetProperty("message", out JsonElement message))
                    {
                        return message.GetString() ?? raw;
                    }

                    if (error.ValueKind == JsonValueKind.String)
                    {
                        return error.GetString() ?? raw;
                    }
                }

                if (json.RootElement.TryGetProperty("message", out JsonElement top))
                {
                    return top.GetString() ?? raw;
                }
            }
            catch (JsonException)
            {
                // JSON emas: oddiy matn.
            }

            return raw.Length > 300 ? raw.Substring(0, 300) : raw;
        }

        /// <summary>"Retry after 34s" matnidan soniyani oladi.</summary>
        private static int RetrySeconds(string detail)
        {
            Match match = RetryPattern.Match(detail ?? string.Empty);
            if (match.Success && int.TryParse(match.Groups[1].Value, out int seconds))
            {
                return seconds;
            }

            return 0;
        }
    }

    /// <summary>AI Render sozlamalari (ixtiyoriy API kalit) JSON faylda saqlanadi.</summary>
    public static class AiRenderSettings
    {
        private static readonly string FolderPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Autodesk", "BIM");

        private static readonly string FilePath = Path.Combine(FolderPath, "ai-render.json");

        public static string LoadKey()
        {
            try
            {
                if (!File.Exists(FilePath))
                {
                    return string.Empty;
                }

                using JsonDocument json = JsonDocument.Parse(File.ReadAllText(FilePath));
                if (json.RootElement.TryGetProperty("key", out JsonElement key))
                {
                    return key.GetString() ?? string.Empty;
                }
            }
            catch (Exception)
            {
                // Buzilgan fayl: kalit yo'q deb hisoblaymiz.
            }

            return string.Empty;
        }

        public static void SaveKey(string key)
        {
            try
            {
                Directory.CreateDirectory(FolderPath);
                string text = JsonSerializer.Serialize(new { key = (key ?? string.Empty).Trim() },
                    new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(FilePath, text);
            }
            catch (Exception)
            {
                // Saqlanmasa ham render ishlayveradi.
            }
        }
    }
}
