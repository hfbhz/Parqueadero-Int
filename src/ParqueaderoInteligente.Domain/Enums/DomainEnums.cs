namespace ParqueaderoInteligente.Domain.Enums;

public enum TipoVehiculo
{
    Automovil = 1,
    Camioneta = 2,
    Moto = 3
}

public enum EstadoEspacio
{
    Libre = 1,
    Ocupado = 2,
    Reservado = 3,
    Lavado = 4,
    Mantenimiento = 5
}

/// <summary>Elementos decorativos / estructurales del layout del mapa (no son cupos).</summary>
public enum TipoElementoMapa
{
    Via = 1,
    Columna = 2,
    AscensorEscalera = 3,
    ZonaLavado = 4,
    Entrada = 5,
    Salida = 6,
    ColumnaRedonda = 7
}

public enum EstadoReserva
{
    Activa = 1,
    Completada = 2,
    Cancelada = 3,
    Expirada = 4
}

public enum MetodoPago
{
    Efectivo = 1,
    Tarjeta = 2,
    Nequi = 3,
    Daviplata = 4
}

public enum EstadoLavado
{
    Pendiente = 1,
    EnProceso = 2,
    Finalizado = 3
}

public enum TipoNotificacion
{
    General = 1,
    Reserva = 2,
    Lavado = 3,
    Membresia = 4,
    Pago = 5
}

public enum TipoCaptura
{
    Entrada = 1,
    Salida = 2
}
