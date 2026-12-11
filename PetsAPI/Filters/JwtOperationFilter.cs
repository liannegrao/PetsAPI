
using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace PetsAPI.Filters
{
    public class JwtOperationFilter : IOperationFilter
    {
        public void Apply(
            OpenApiOperation operation,
            OperationFilterContext context)
        {
            var metadata = context.ApiDescription
                .ActionDescriptor.EndpointMetadata;

            // Verificar se a rota é pública
            bool permiteAnonimo = metadata
                .OfType<IAllowAnonymous>()
                .Any();

            // Verificar se a rota exige autenticação
            bool exigeAutenticacao = metadata
                .OfType<IAuthorizeData>()
                .Any();

            if (permiteAnonimo || !exigeAutenticacao)
            {
                return;
            }

            // Adicionar autenticação Bearer
            operation.Security =
            [
                new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference(
                        "Bearer", context.Document)] = []
                }
            ];

            // Documentar respostas de segurança
            operation.Responses ??= [];

            if (!operation.Responses.ContainsKey("401"))
            {
                operation.Responses.Add(
                    "401",
                    new OpenApiResponse
                    {
                        Description = "Não autenticado."
                    });
            }

            if (!operation.Responses.ContainsKey("403"))
            {
                operation.Responses.Add(
                    "403",
                    new OpenApiResponse
                    {
                        Description = "Acesso não autorizado."
                    });
            }
        }
    }
}
