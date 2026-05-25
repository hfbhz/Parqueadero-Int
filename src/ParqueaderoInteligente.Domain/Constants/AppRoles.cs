namespace ParqueaderoInteligente.Domain.Constants;

public static class AppRoles
{
    public const string Administrador = "Administrador";
    public const string Empleado = "Empleado";
    public const string Cliente = "Cliente";
    public const string Lavador = "Lavador";

    public static readonly string[] All = [Administrador, Empleado, Cliente, Lavador];
}
