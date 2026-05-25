namespace ParqueaderoInteligente.Domain.Enums;

public enum TipoCamaraLpr
{
    WebcamUsb = 1,
    CamaraIp = 2,
    Rtsp = 3,
    MovilIp = 4
}

public enum EstadoCamaraLpr
{
    Desconectada = 1,
    Conectada = 2,
    Error = 3,
    Mantenimiento = 4
}

public enum NivelLogLpr
{
    Info = 1,
    Warning = 2,
    Error = 3,
    Debug = 4
}

public enum ModoOperacionLpr
{
    Entrada = 1,
    Salida = 2,
    Automatico = 3
}
