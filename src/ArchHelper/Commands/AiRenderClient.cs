using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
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

        /// <summary>Rasmni qaysi xizmat chizgani: Gemini yoki Pollinations.</summary>
        public string? Engine { get; set; }

        /// <summary>Asosiy xizmat ishlamaganda uning sababi.</summary>
        public string? Note { get; set; }

        public bool Ok => Bytes is not null && Bytes.Length > 0;
    }

    /// <summary>
    /// AI Render klienti.
    /// 1) Google Gemini kaliti bilan rasm yasashga urinadi (foal ko'rinish rasmi bilan).
    /// 2) Gemini rasm chiqarmasa (bepul rejimda rasm limiti 0), bepul Pollinations
    ///    xizmatidan matn bo'yicha rasm so'raydi.
    /// </summary>
    public static class AiRenderClient
    {
        // Google AI Studio kaliti: build vaqtida ai-key.txt resursidan olinadi
        // (git ga tushmaydi), zaxira: %APPDATA%\Autodesk\BIM\ai-render.json yoki BIM_GEMINI_KEY.
        private static string? _geminiKey;

        private static string GeminiKey => _geminiKey ??= LoadGeminiKey();

        private const string GeminiImageModel = "gemini-3.1-flash-image";

        private const string GeminiTextModel = "gemini-3.5-flash-lite";

        private const string GeminiBase = "https://generativelanguage.googleapis.com/v1beta/models/";

        private static readonly HttpClient Http = CreateClient();

        private static readonly Regex RetryPattern =
            new Regex(@"(?:Retry after|retry in)\s+(\d+)\s*s?", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static HttpClient CreateClient()
        {
            HttpClient client = new HttpClient { Timeout = TimeSpan.FromMinutes(3) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("BIM-ArchHelper/1.0");
            return client;
        }

        /// <summary>Render qiladi: avval Gemini, keyin bepul xizmat.</summary>
        public static async Task<AiRenderResult> RenderAsync(string prompt, byte[]? viewPng, CancellationToken cancel)
        {
            string text = (prompt ?? string.Empty).Trim();
            if (text.Length == 0)
            {
                return new AiRenderResult { Error = "Prompt is empty." };
            }

            AiRenderResult gemini = await TryGeminiImageAsync(text, viewPng, cancel).ConfigureAwait(false);
            if (gemini.Ok)
            {
                return gemini;
            }

            AiRenderResult free = await PollinationsAsync(text, cancel).ConfigureAwait(false);
            if (free.Ok)
            {
                free.Note = gemini.Error;
                return free;
            }

            return new AiRenderResult
            {
                Error = "Gemini: " + gemini.Error + "\r\nFree service: " + free.Error,
            };
        }

        /// <summary>
        /// Foydalanuvchi yozgan matn (o'zbek, rus va hokazo) ingliz tiliga o'giriladi.
        /// Gemini matn modeli ishlatiladi; xato bo'lsa matn o'z holida qaytadi.
        /// </summary>
        public static async Task<string> TranslateToEnglishAsync(string text, CancellationToken cancel)
        {
            string trimmed = (text ?? string.Empty).Trim();
            if (trimmed.Length == 0 || IsAscii(trimmed))
            {
                return trimmed;
            }

            using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
            timeout.CancelAfter(TimeSpan.FromSeconds(25));

            try
            {
                string request = "Translate this architectural render description to English. " +
                    "Return only the English text, without quotes or comments.\n\n" + trimmed;

                var payload = new
                {
                    contents = new object[]
                    {
                        new
                        {
                            role = "user",
                            parts = new object[] { new { text = request } },
                        },
                    },
                };

                string json = JsonSerializer.Serialize(payload);
                using HttpRequestMessage message = new HttpRequestMessage(
                    HttpMethod.Post, GeminiBase + GeminiTextModel + ":generateContent");
                if (GeminiKey.Length == 0)
                {
                    return trimmed;
                }

                message.Headers.TryAddWithoutValidation("x-goog-api-key", GeminiKey);
                message.Content = new StringContent(json, Encoding.UTF8, "application/json");

                using HttpResponseMessage response = await Http
                    .SendAsync(message, HttpCompletionOption.ResponseContentRead, timeout.Token)
                    .ConfigureAwait(false);
                byte[] body = await response.Content.ReadAsByteArrayAsync(timeout.Token).ConfigureAwait(false);
                if (!response.IsSuccessStatusCode)
                {
                    return trimmed;
                }

                string translated = ReadGeminiText(body).Trim();
                return translated.Length > 0 ? translated : trimmed;
            }
            catch (OperationCanceledException)
            {
                if (cancel.IsCancellationRequested)
                {
                    throw;
                }

                return trimmed;
            }
            catch (Exception)
            {
                return trimmed;
            }
        }

        // ------------------------------------------------------------------ Gemini

        private static async Task<AiRenderResult> TryGeminiImageAsync(string prompt, byte[]? viewPng,
            CancellationToken cancel)
        {
            try
            {
                List<object> parts = new List<object>();
                if (viewPng is not null && viewPng.Length > 0)
                {
                    parts.Add(new
                    {
                        text = "Using the attached Revit view as the exact reference for geometry, camera angle, " +
                               "composition and layout, create: " + prompt,
                    });
                    parts.Add(new
                    {
                        inlineData = new
                        {
                            mimeType = "image/png",
                            data = Convert.ToBase64String(viewPng),
                        },
                    });
                }
                else
                {
                    parts.Add(new { text = prompt });
                }

                var payload = new
                {
                    contents = new object[]
                    {
                        new { role = "user", parts },
                    },
                    generationConfig = new
                    {
                        responseModalities = new[] { "IMAGE" },
                    },
                };

                if (GeminiKey.Length == 0)
                {
                    return new AiRenderResult { Error = "Gemini API key is not set." };
                }

                string json = JsonSerializer.Serialize(payload);
                using HttpRequestMessage request = new HttpRequestMessage(
                    HttpMethod.Post, GeminiBase + GeminiImageModel + ":generateContent");
                request.Headers.TryAddWithoutValidation("x-goog-api-key", GeminiKey);
                request.Content = new StringContent(json, Encoding.UTF8, "application/json");

                using HttpResponseMessage response = await Http
                    .SendAsync(request, HttpCompletionOption.ResponseContentRead, cancel)
                    .ConfigureAwait(false);
                byte[] body = await response.Content.ReadAsByteArrayAsync(cancel).ConfigureAwait(false);

                if (response.IsSuccessStatusCode)
                {
                    byte[]? image = ExtractGeminiImage(body);
                    if (image is not null && image.Length > 100)
                    {
                        return new AiRenderResult { Bytes = image, Engine = "Gemini" };
                    }

                    string said = ReadGeminiText(body);
                    return new AiRenderResult
                    {
                        Error = "Gemini did not return an image." +
                                (said.Length > 0 ? " " + Shorten(said, 160) : string.Empty),
                    };
                }

                string detail = ReadError(body);
                if (response.StatusCode == (HttpStatusCode)429 &&
                    detail.Contains("limit: 0", StringComparison.Ordinal))
                {
                    return new AiRenderResult
                    {
                        Error = "The Gemini key is on the free tier: image generation needs billing.",
                    };
                }

                return new AiRenderResult
                {
                    Error = "HTTP " + ((int)response.StatusCode) +
                            (detail.Length > 0 ? " " + Shorten(detail, 200) : string.Empty),
                };
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                return new AiRenderResult { Error = ex.Message };
            }
        }

        private static byte[]? ExtractGeminiImage(byte[] body)
        {
            try
            {
                using JsonDocument json = JsonDocument.Parse(body);
                if (!json.RootElement.TryGetProperty("candidates", out JsonElement candidates) ||
                    candidates.ValueKind != JsonValueKind.Array)
                {
                    return null;
                }

                foreach (JsonElement candidate in candidates.EnumerateArray())
                {
                    if (!candidate.TryGetProperty("content", out JsonElement content) ||
                        !content.TryGetProperty("parts", out JsonElement parts) ||
                        parts.ValueKind != JsonValueKind.Array)
                    {
                        continue;
                    }

                    foreach (JsonElement part in parts.EnumerateArray())
                    {
                        JsonElement inline;
                        if (!part.TryGetProperty("inlineData", out inline) &&
                            !part.TryGetProperty("inline_data", out inline))
                        {
                            continue;
                        }

                        if (inline.ValueKind == JsonValueKind.Object &&
                            inline.TryGetProperty("data", out JsonElement data) &&
                            data.ValueKind == JsonValueKind.String)
                        {
                            string? text = data.GetString();
                            if (!string.IsNullOrEmpty(text))
                            {
                                try
                                {
                                    return Convert.FromBase64String(text);
                                }
                                catch (FormatException)
                                {
                                    // Keyingi qismga o'tamiz.
                                }
                            }
                        }
                    }
                }
            }
            catch (JsonException)
            {
                // Buzilgan javob.
            }

            return null;
        }

        private static string ReadGeminiText(byte[] body)
        {
            StringBuilder text = new StringBuilder();

            try
            {
                using JsonDocument json = JsonDocument.Parse(body);
                if (!json.RootElement.TryGetProperty("candidates", out JsonElement candidates) ||
                    candidates.ValueKind != JsonValueKind.Array)
                {
                    return string.Empty;
                }

                foreach (JsonElement candidate in candidates.EnumerateArray())
                {
                    if (!candidate.TryGetProperty("content", out JsonElement content) ||
                        !content.TryGetProperty("parts", out JsonElement parts) ||
                        parts.ValueKind != JsonValueKind.Array)
                    {
                        continue;
                    }

                    foreach (JsonElement part in parts.EnumerateArray())
                    {
                        if (part.TryGetProperty("text", out JsonElement value) &&
                            value.ValueKind == JsonValueKind.String)
                        {
                            string? piece = value.GetString();
                            if (!string.IsNullOrEmpty(piece))
                            {
                                if (text.Length > 0)
                                {
                                    text.Append(' ');
                                }

                                text.Append(piece.Trim());
                            }
                        }
                    }
                }
            }
            catch (JsonException)
            {
                return string.Empty;
            }

            return text.ToString();
        }

        // ------------------------------------------------------------------ Pollinations

        /// <summary>Bepul xizmat: matndan rasm. Kalitsiz rejimda cheklov bo'lsa kutib qayta so'raydi.</summary>
        private static async Task<AiRenderResult> PollinationsAsync(string prompt, CancellationToken cancel)
        {
            string shortPrompt = prompt.Length > 1200 ? prompt.Substring(0, 1200) : prompt;
            int seed = Math.Abs(Environment.TickCount % 1000000);

            string address = "https://image.pollinations.ai/prompt/" + Uri.EscapeDataString(shortPrompt) +
                "?width=1280&height=720&seed=" + seed.ToString(CultureInfo.InvariantCulture) + "&nologo=true";

            for (int attempt = 0; attempt < 5; attempt++)
            {
                cancel.ThrowIfCancellationRequested();

                using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, address);
                using HttpResponseMessage response = await Http
                    .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancel)
                    .ConfigureAwait(false);

                byte[] body = await response.Content.ReadAsByteArrayAsync(cancel).ConfigureAwait(false);
                string? type = response.Content.Headers.ContentType?.MediaType;

                if (response.IsSuccessStatusCode && type is not null &&
                    type.StartsWith("image/", StringComparison.OrdinalIgnoreCase) && body.Length > 100)
                {
                    return new AiRenderResult { Bytes = body, Engine = "Pollinations" };
                }

                string detail = ReadError(body);
                int wait = RetrySeconds(detail);

                if (attempt == 4)
                {
                    return new AiRenderResult
                    {
                        Error = detail.Length > 0
                            ? Shorten(detail, 200)
                            : "HTTP " + ((int)response.StatusCode),
                    };
                }

                if (wait <= 0)
                {
                    wait = 10 + (attempt * 10);
                }

                wait = Math.Min(wait, 60);
                await Task.Delay(TimeSpan.FromSeconds(wait), cancel).ConfigureAwait(false);
            }

            return new AiRenderResult { Error = "No image received." };
        }

        // ------------------------------------------------------------------ yordamchi

        private static string LoadGeminiKey()
        {
            try
            {
                using Stream? stream = typeof(AiRenderClient).Assembly.GetManifestResourceStream("ai-key.txt");
                if (stream is not null)
                {
                    using StreamReader reader = new StreamReader(stream);
                    string key = reader.ReadToEnd().Trim();
                    if (key.Length > 0)
                    {
                        return key;
                    }
                }
            }
            catch (Exception)
            {
                // Resurs o'qilmadi: keyingi manbaga o'tamiz.
            }

            try
            {
                string path = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Autodesk", "BIM", "ai-render.json");
                if (File.Exists(path))
                {
                    using JsonDocument json = JsonDocument.Parse(File.ReadAllText(path));
                    if (json.RootElement.TryGetProperty("key", out JsonElement key))
                    {
                        string value = (key.GetString() ?? string.Empty).Trim();
                        if (value.Length > 0)
                        {
                            return value;
                        }
                    }
                }
            }
            catch (Exception)
            {
                // Buzilgan fayl.
            }

            return (Environment.GetEnvironmentVariable("BIM_GEMINI_KEY") ?? string.Empty).Trim();
        }

        private static bool IsAscii(string text)
        {
            foreach (char c in text)
            {
                if (c > 127)
                {
                    return false;
                }
            }

            return true;
        }

        private static string Shorten(string text, int max)
        {
            string clean = (text ?? string.Empty).Replace("\r", " ").Replace("\n", " ").Trim();
            return clean.Length > max ? clean.Substring(0, max) + "..." : clean;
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
}
