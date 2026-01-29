using Okta.Sdk.Client;
using Polly;
using RestSharp;

namespace TestOktaDPoP
{
    // Copied from Okta.Sdk.IntegrationTest.OAuthApiTests.MockOAuthProvider
    // https://github.com/okta/okta-sdk-dotnet/blob/f62579ec201b7e5e5d8e97c1faeaf49428c86eef/src/Okta.Sdk.IntegrationTest/OAuthApiTests.cs#L929-L995
    // Copyright (c) 2014-present Okta, Inc. All rights reserved.
    // Licensed under the Apache 2.0 license.
    public class MockOAuthProvider : IOAuthTokenProvider
    {
        private IOAuthTokenProvider _defaulTokenProvider;
        private int _counter;
        private Queue<string> _tokensQueue;
        private bool _isDpop;

        public Queue<string> TokensQueue
        {
            get { return _tokensQueue; }
        }

        public MockOAuthProvider(DefaultOAuthTokenProvider defaultProvider, bool isDpop = false)
        {
            _defaulTokenProvider = defaultProvider;
            _counter = 0;
            _tokensQueue = new Queue<string>();
            _isDpop = isDpop;
        }

        public string TokenType => (_isDpop) ? "DPoP" : "Bearer";

        public async Task<OAuthTokenResponse> GetAccessTokenResponseAsync(bool forceRenew = false, CancellationToken cancellationToken = default)
        {
            if (_counter == 0)
            {
                _tokensQueue.Enqueue("invalidToken");
                _counter++;
                return await Task.FromResult(new OAuthTokenResponse() { AccessToken = "invalidToken", TokenType = TokenType });
            }

            _counter++;
            _tokensQueue.Enqueue("validToken");
            return await _defaulTokenProvider.GetAccessTokenResponseAsync(forceRenew);
        }

        public AsyncPolicy<RestResponse> GetOAuthRetryPolicy(Func<DelegateResult<RestResponse>, int, Context, Task>? onRetryAsyncFunc = null)
        {
            return _defaulTokenProvider.GetOAuthRetryPolicy(onRetryAsyncFunc);
        }

        public async Task AddOrUpdateAuthorizationHeader(RequestOptions requestOptions, string requestUri, string httpMethod,
            CancellationToken cancellationToken = default)
        {
            if (_counter == 0)
            {
                _tokensQueue.Enqueue("invalidToken");
                _counter++;
                requestOptions.HeaderParameters.Add("Authorization", $"{TokenType} invalidToken");
                if (_isDpop)
                {
                    requestOptions.HeaderParameters.Add("DPoP", "invalidToken");
                }
            }
            else
            {
                _counter++;
                _tokensQueue.Enqueue("validToken");
                await _defaulTokenProvider.AddOrUpdateAuthorizationHeader(requestOptions, requestUri, httpMethod, cancellationToken);
            }
        }

        public string GetDpopProofJwt(string? nonce = null, string? htm = null, string? htu = null, string? accessToken = null)
        {
            return _defaulTokenProvider.GetDpopProofJwt(nonce, htm, htu, accessToken);
        }
    }
}
