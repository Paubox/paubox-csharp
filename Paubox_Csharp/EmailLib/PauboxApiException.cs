using System;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Paubox
{
    /// <summary>
    /// Thrown when a Paubox API call returns a non-2xx HTTP status.
    /// The exception message contains only verb + endpoint + status —
    /// the response body is on the <see cref="Body"/> property so
    /// error reporters that capture <c>Exception.Message</c> by default
    /// (Sentry, Application Insights, most .NET structured loggers)
    /// don't inadvertently record submitter-supplied content.
    /// </summary>
    public class PauboxApiException : Exception
    {
        public int StatusCode { get; }
        public string Verb { get; }
        public string Endpoint { get; }
        public string Body { get; }
        public string Name { get; }
        public string Detail { get; }
        public string ErrorCode { get; }

        private static readonly Regex StaticSegment = new Regex("^[a-z]+(?:[_-][a-z]+)*$", RegexOptions.CultureInvariant);

        public PauboxApiException(int statusCode, string verb, string endpoint, string body)
            : base($"{verb} {Redact(endpoint)} -> {statusCode}")
        {
            StatusCode = statusCode;
            Verb = verb;
            Endpoint = endpoint;
            Body = body;
            JObject error = ParseObject(body);
            JObject first = FirstError(error);
            Name = Text(error?["name"]) ?? Text(first?["title"]);
            Detail = Text(error?["message"]) ?? Text(first?["details"]);
            ErrorCode = Text(first?["code"]) ?? Text(error?["code"]);
        }

        private static string Redact(string endpoint)
        {
            if (string.IsNullOrEmpty(endpoint))
                return endpoint;
            int query = endpoint.IndexOf('?');
            string path = query < 0 ? endpoint : endpoint.Substring(0, query);
            string[] segments = path.Split('/');
            for (int i = 0; i < segments.Length; i++)
            {
                if (segments[i].Length > 0 && !StaticSegment.IsMatch(segments[i]))
                    segments[i] = ":id";
            }
            return string.Join("/", segments);
        }

        private static JObject ParseObject(string body)
        {
            if (string.IsNullOrWhiteSpace(body))
                return null;
            try
            {
                return JToken.Parse(body) as JObject;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private static JObject FirstError(JObject error)
        {
            var errors = error?["errors"] as JArray;
            return errors != null && errors.Count > 0 ? errors[0] as JObject : null;
        }

        private static string Text(JToken token)
        {
            if (token == null)
                return null;
            switch (token.Type)
            {
                case JTokenType.String:
                    return (string)token;
                case JTokenType.Integer:
                    return token.ToString(Formatting.None);
                default:
                    return null;
            }
        }
    }
}
