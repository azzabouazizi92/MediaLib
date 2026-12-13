using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;

namespace MediaLib.Web.Services;

/// <summary>
/// L'authentification de l'application Blazor repose sur le jeton JWT stocké côté navigateur
/// et évalué par <c>AuthorizeRouteView</c>. Le middleware d'autorisation ASP.NET Core ne doit donc
/// pas tenter un Challenge HTTP (aucun schéma d'authentification serveur n'est configuré) :
/// on laisse la requête atteindre le composant, qui applique les règles d'accès.
/// L'API reste la frontière de sécurité réelle pour les données.
/// </summary>
public class BlazorAuthorizationMiddlewareResultHandler : IAuthorizationMiddlewareResultHandler
{
    public Task HandleAsync(
        RequestDelegate next,
        HttpContext context,
        AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        return next(context);
    }
}
