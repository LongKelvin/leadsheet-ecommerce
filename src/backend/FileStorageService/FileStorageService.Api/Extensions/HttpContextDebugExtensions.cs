using System.Text;
using System.Text.Json;

using Microsoft.AspNetCore.Http.Features;

namespace FileStorageService.Api.Extensions
{
    public static class HttpContextDebugExtensions
    {
        public static async Task SaveFullContextAsync(this HttpContext context, string filePath)
        {
            var json = context.DumpFullContext();

            var directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            await File.WriteAllTextAsync(filePath, json);
        }

        public static void SaveFullContext(this HttpContext context, string filePath)
        {
            var json = context.DumpFullContext();

            var directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(filePath, json);
        }

        public static string DumpFullContext(this HttpContext context)
        {
            var request = context.Request;
            var response = context.Response;

            var snapshot = new
            {
                Request = new
                {
                    Method = request.Method,
                    Scheme = request.Scheme,
                    Host = request.Host.ToString(),
                    Path = request.Path.ToString(),
                    QueryString = request.QueryString.ToString(),
                    Protocol = request.Protocol,
                    IsHttps = request.IsHttps,
                    ContentType = request.ContentType,
                    ContentLength = request.ContentLength,
                    Headers = request.Headers.ToDictionary(h => h.Key, h => string.Join(", ", h.Value.ToArray())),
                    Cookies = request.Cookies.ToDictionary(c => c.Key, c => c.Value),
                    Query = request.Query.ToDictionary(q => q.Key, q => string.Join(", ", q.Value.ToArray())),
                    HasFormContentType = request.HasFormContentType,
                    Body = TryReadBodyAsync(request).GetAwaiter().GetResult()
                },
                Response = new
                {
                    StatusCode = response.StatusCode,
                    ContentType = response.ContentType,
                    ContentLength = response.ContentLength,
                    Headers = response.Headers.ToDictionary(h => h.Key, h => string.Join(", ", h.Value.ToArray())),
                    HasStarted = response.HasStarted
                },
                User = new
                {
                    Identity = context.User?.Identity?.Name,
                    AuthenticationType = context.User?.Identity?.AuthenticationType,
                    IsAuthenticated = context.User?.Identity?.IsAuthenticated,
                    Claims = context.User?.Claims
                        ?.Select(c => new { c.Type, c.Value, c.ValueType, c.Issuer })
                        .ToList()
                },
                Connection = new
                {
                    Id = context.Connection?.Id,
                    RemoteIpAddress = context.Connection?.RemoteIpAddress?.ToString(),
                    LocalIpAddress = context.Connection?.LocalIpAddress?.ToString(),
                    RemotePort = context.Connection?.RemotePort,
                    LocalPort = context.Connection?.LocalPort,
                    ClientCertificate = context.Connection?.ClientCertificate?.Subject
                },
                Items = ResolveItems(context.Items),
                Features = ResolveFeatures(context.Features),
                Session = TryGetSessionData(context),
                TraceIdentifier = context.TraceIdentifier,
                RequestAborted = context.RequestAborted.IsCancellationRequested,
                WebSockets = new
                {
                    IsWebSocketRequest = context.WebSockets?.IsWebSocketRequest ?? false,
                    WebSocketRequestedProtocols = context.WebSockets?.WebSocketRequestedProtocols?.ToList()
                }
            };

            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                MaxDepth = 15,
                IgnoreReadOnlyProperties = false,
                ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles,
                DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
            };

            return JsonSerializer.Serialize(snapshot, options);
        }

        private static async Task<string> TryReadBodyAsync(HttpRequest request)
        {
            try
            {
                if (request.ContentLength == 0)
                    return "<Empty body>";

                if (!request.Body.CanSeek)
                    request.EnableBuffering();

                request.Body.Position = 0;
                using var reader = new StreamReader(request.Body, Encoding.UTF8, leaveOpen: true);
                var body = await reader.ReadToEndAsync();
                request.Body.Position = 0;

                return body.Length > 2000 ? body[..2000] + "..." : body;
            }
            catch (Exception ex)
            {
                return $"<Unable to read request body: {ex.Message}>";
            }
        }

        private static object? TryGetSessionData(HttpContext context)
        {
            try
            {
                if (context.Session == null)
                    return "<Session not available or not configured>";

                return context.Session.Keys
                    .ToDictionary(k => k, k => context.Session.GetString(k) ?? "<null>");
            }
            catch
            {
                return "<Session not available or not configured>";
            }
        }

        private static Dictionary<string, object> ResolveItems(IDictionary<object, object?> items)
        {
            var resolved = new Dictionary<string, object>();

            foreach (var item in items)
            {
                var key = item.Key.ToString() ?? "null";

                if (item.Value == null)
                {
                    resolved[key] = "<null>";
                    continue;
                }

                var valueType = item.Value.GetType();

                // Try to extract meaningful information from the object
                if (valueType.IsPrimitive || valueType == typeof(string) || valueType == typeof(DateTime))
                {
                    resolved[key] = item.Value;
                }
                else if (valueType.IsClass)
                {
                    resolved[key] = new
                    {
                        Type = valueType.FullName,
                        Value = item.Value.ToString(),
                        Properties = GetObjectProperties(item.Value)
                    };
                }
                else
                {
                    resolved[key] = new
                    {
                        Type = valueType.FullName,
                        Value = item.Value.ToString()
                    };
                }
            }

            return resolved;
        }

        private static Dictionary<string, object> ResolveFeatures(IFeatureCollection features)
        {
            var resolved = new Dictionary<string, object>();

            foreach (var feature in features)
            {
                if (feature.Key == null)
                    continue;

                var featureName = feature.Key.Name ?? "UnknownFeature";

                if (feature.Value == null)
                {
                    resolved[featureName] = "<null>";
                    continue;
                }

                var featureType = feature.Value.GetType();

                resolved[featureName] = new
                {
                    Type = featureType.FullName,
                    ImplementationType = featureType.Name,
                    Properties = GetObjectProperties(feature.Value)
                };
            }

            return resolved;
        }

        private static Dictionary<string, object> GetObjectProperties(object obj)
        {
            var properties = new Dictionary<string, object>();

            try
            {
                var type = obj.GetType();
                var props = type.GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)
                    .Where(p => p.CanRead)
                    .Take(20); // Limit to prevent excessive data

                foreach (var prop in props)
                {
                    try
                    {
                        var value = prop.GetValue(obj);

                        if (value == null)
                        {
                            properties[prop.Name] = "<null>";
                        }
                        else if (prop.PropertyType.IsPrimitive ||
                                 prop.PropertyType == typeof(string) ||
                                 prop.PropertyType == typeof(DateTime) ||
                                 prop.PropertyType == typeof(Guid) ||
                                 prop.PropertyType.IsEnum)
                        {
                            properties[prop.Name] = value;
                        }
                        else
                        {
                            properties[prop.Name] = new
                            {
                                Type = prop.PropertyType.Name,
                                Value = value.ToString()
                            };
                        }
                    }
                    catch
                    {
                        properties[prop.Name] = "<Error reading property>";
                    }
                }
            }
            catch
            {
                // Ignore reflection errors
            }

            return properties;
        }
    }
}