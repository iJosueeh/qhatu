namespace Qhatu.Api.Common;

/// <summary>Contrato base para endpoints REPR (1 archivo = 1 endpoint).</summary>
public interface IEndpoint
{
    /// <summary>Registra la ruta y metadatos OpenAPI del endpoint.</summary>
    static abstract void Map(IEndpointRouteBuilder app);
}
