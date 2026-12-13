using System.ComponentModel.DataAnnotations;

namespace MediaLib.Api.Infrastructure;

public class ValidationFilter<T> : IEndpointFilter where T : class
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var argument = context.Arguments.OfType<T>().FirstOrDefault();
        if (argument is null)
        {
            return TypedResults.BadRequest(new { message = "Corps de requête manquant ou invalide." });
        }

        var results = new List<ValidationResult>();
        if (!Validator.TryValidateObject(argument, new ValidationContext(argument), results, validateAllProperties: true))
        {
            var errors = results
                .SelectMany(r => (r.MemberNames.Any() ? r.MemberNames : [string.Empty])
                    .Select(member => new { Member = member, Message = r.ErrorMessage ?? "Valeur invalide." }))
                .GroupBy(e => e.Member)
                .ToDictionary(g => g.Key, g => g.Select(e => e.Message).ToArray());

            return TypedResults.ValidationProblem(errors);
        }

        return await next(context);
    }
}
