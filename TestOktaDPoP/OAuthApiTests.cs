using Microsoft.Extensions.Configuration;
using Okta.Sdk.Api;
using Okta.Sdk.Client;
using Okta.Sdk.Model;
using System.Reflection;

namespace TestOktaDPoP
{
    public class OAuthApiTests
    {
        // Adapted from Okta.Sdk.IntegrationTest.OAuthApiTests.GivenDpopEnabledClient_WhenListingUsersWithPaginationAndRetry_ThenAllUsersAreReturned
        // https://github.com/okta/okta-sdk-dotnet/blob/f62579ec201b7e5e5d8e97c1faeaf49428c86eef/src/Okta.Sdk.IntegrationTest/OAuthApiTests.cs#L387-L483
        [Fact]
        public async Task GivenDpopEnabledClient_WhenListingUsersWithPaginationAndRetry_ThenDPoPTokenIsValid()
        {
            var configroot =
                new ConfigurationBuilder()
                    .AddJsonFile("appsettings.json", optional: true)
                    .AddUserSecrets(Assembly.GetExecutingAssembly(), optional: true)
                    .Build();

            var oktaConfig = new Configuration
            {
                Servers = [] // Work around Microsoft.Extensions.Configuration failing to bind Servers:0:variables
            };

            configroot.GetSection("Okta").Bind(oktaConfig);

            Configuration.Validate(oktaConfig);
            var oauthTokenProvider = new DefaultOAuthTokenProvider(oktaConfig);

            var mockOauthProvider = new MockOAuthProvider(oauthTokenProvider);
            var httpMessageHandler = new CustomHttpClientHandler();
            var mockApiConfig = new OktaApiClientOptions(oktaConfig, mockOauthProvider, httpMessageHandler: httpMessageHandler);

            var oauthUsersApi = new UserApi(mockApiConfig);

            var usersCollection = oauthUsersApi.ListUsers(limit: 1, cancellationToken: TestContext.Current.CancellationToken);
            var pagedEnumerator = usersCollection.GetPagedEnumerator(cancellationToken: TestContext.Current.CancellationToken);
            var retrievedUsers = new List<User>();

            try
            {
                while (await pagedEnumerator.MoveNextAsync())
                {
                    retrievedUsers.AddRange(pagedEnumerator.CurrentPage.Items);
                }
            }
            catch (ApiException ex) when (ex.ErrorCode == 400)
            {
                Assert.NotNull(httpMessageHandler.LastRequestDPoPToken);
                Assert.NotNull(httpMessageHandler.LastRequestURI);
                Assert.NotNull(httpMessageHandler.LastRequestMethod);
                var decodedJwt = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().ReadJwtToken(httpMessageHandler.LastRequestDPoPToken);
                Assert.Equal(new Uri(httpMessageHandler.LastRequestURI).GetLeftPart(UriPartial.Path), decodedJwt.Payload["htu"]);
                Assert.Equal(httpMessageHandler.LastRequestMethod, decodedJwt.Payload["htm"]);
            }
        }
    }
}
