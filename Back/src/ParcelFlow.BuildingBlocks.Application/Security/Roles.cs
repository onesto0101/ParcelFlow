namespace ParcelFlow.BuildingBlocks.Application.Security;

/// <summary>
/// Nombres de los roles. Única fuente de verdad: el seeder los guarda en la BD, el JWT los lleva
/// en el claim "role" y las policies y los handlers los comparan. Si cada sitio tuviera su literal,
/// un cambio en uno solo compilaría igual y el rol dejaría de coincidir en tiempo de ejecución.
///
/// const y no static readonly: los atributos (p. ej. [Authorize(Roles = ...)]) solo aceptan constantes.
/// </summary>
public static class Roles
{
    public const string Admin = "Admin";
    public const string Customer = "Customer";
}
