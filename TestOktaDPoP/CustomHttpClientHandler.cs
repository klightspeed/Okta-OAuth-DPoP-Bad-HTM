using System.Net;

namespace TestOktaDPoP
{
    internal class CustomHttpClientHandler : HttpClientHandler
    {
        public string? LastRequestMethod { get; private set; }
        public string? LastRequestURI { get; private set; }
        public string? LastRequestAuthScheme { get; private set; }
        public string? LastRequestAuthToken { get; private set; }
        public string? LastRequestDPoPToken { get; private set; }
        public HttpStatusCode? LastResponseStatus { get; private set; }
        public string? LastContentType { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequestMethod = request.Method.Method;
            LastRequestURI = request.RequestUri?.ToString();

            if (request.Headers.Authorization is { } authHeader)
            {
                LastRequestAuthScheme = authHeader.Scheme;
                LastRequestAuthToken = authHeader.Parameter;

                if (request.Headers.TryGetValues("DPoP", out var dpopHeaders)
                    && dpopHeaders.ToList() is [string dpopHeader])
                {
                    LastRequestDPoPToken = dpopHeader;
                }
            }

            var resp = await base.SendAsync(request, cancellationToken);

            LastResponseStatus = resp.StatusCode;
            LastContentType = resp.Content.Headers.ContentType?.MediaType;

            return resp;
        }
    }
}
