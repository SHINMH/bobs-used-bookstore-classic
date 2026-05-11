using BobsBookstoreClassic.Data;
using Bookstore.Domain.Customers;
using Bookstore.Web.Helpers;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Threading.Tasks;

namespace Bookstore.Web
{
    public static class AuthenticationConfig
    {
        public static void ConfigureAuthentication(IServiceCollection services)
        {
            if (BookstoreConfiguration.GetSetting("Services/Authentication") == "aws")
            {
                ConfigureCognitoAuthentication(services);
            }
            // Local authentication is handled by LocalAuthenticationMiddleware
        }

        public static void UseAuthentication(WebApplication app)
        {
            app.UseAuthentication();
            app.UseAuthorization();

            if (BookstoreConfiguration.GetSetting("Services/Authentication") != "aws")
            {
                app.UseMiddleware<LocalAuthenticationMiddleware>();
            }
        }

        private static void ConfigureCognitoAuthentication(IServiceCollection services)
        {
            services.AddAuthentication(options =>
            {
                options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
            })
            .AddCookie()
            .AddOpenIdConnect(options =>
            {
                options.ClientId = BookstoreConfiguration.GetSetting("Authentication/Cognito/LocalClientId");
                options.MetadataAddress = BookstoreConfiguration.GetSetting("Authentication/Cognito/MetadataAddress");
                options.ResponseType = "code";
                options.SaveTokens = true;
                options.UseTokenLifetime = false;
                options.Scope.Add("openid");
                options.Scope.Add("profile");
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    NameClaimType = "cognito:username",
                    RoleClaimType = "cognito:groups"
                };
                options.Events = new OpenIdConnectEvents
                {
                    OnRedirectToIdentityProvider = context =>
                    {
                        var redirectUri = $"{context.Request.Scheme}://{context.Request.Host}/signin-oidc";
                        context.ProtocolMessage.RedirectUri = redirectUri;
                        return Task.CompletedTask;
                    },
                    OnAuthorizationCodeReceived = context =>
                    {
                        var redirectUri = $"{context.Request.Scheme}://{context.Request.Host}/signin-oidc";
                        context.TokenEndpointRequest!.RedirectUri = redirectUri;
                        return Task.CompletedTask;
                    },
                    OnTokenValidated = async context =>
                    {
                        var service = context.HttpContext.RequestServices.GetRequiredService<ICustomerService>();
                        var identity = (ClaimsIdentity)context.Principal!.Identity!;

                        var dto = new CreateOrUpdateCustomerDto(
                            identity.GetSub(),
                            identity.Name ?? string.Empty,
                            identity.FindFirst(c => c.Type.Contains("givenname"))?.Value ?? string.Empty,
                            identity.FindFirst(c => c.Type.Contains("surname"))?.Value ?? string.Empty);

                        await service.CreateOrUpdateCustomerAsync(dto);
                    }
                };
            });
        }
    }
}
