using System.ComponentModel.DataAnnotations;
using ParqueaderoInteligente.Application.DTOs;
using ParqueaderoInteligente.Domain.Enums;

namespace ParqueaderoInteligente.Application.ViewModels;

public class LoginViewModel
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;
    [Required, DataType(DataType.Password), Display(Name = "Contraseña")]
    public string Password { get; set; } = string.Empty;
}

public class RegisterViewModel
{
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre no puede superar 100 caracteres.")]
    [Display(Name = "Nombre completo")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "El documento es obligatorio.")]
    [StringLength(20, MinimumLength = 5, ErrorMessage = "El documento debe tener entre 5 y 20 dígitos.")]
    [RegularExpression(@"^\d+$", ErrorMessage = "El documento solo debe contener números.")]
    [Display(Name = "Documento")]
    public string Documento { get; set; } = string.Empty;

    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "Ingrese un correo electrónico válido.")]
    [Display(Name = "Correo electrónico")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "El teléfono es obligatorio.")]
    [StringLength(15, MinimumLength = 7, ErrorMessage = "El teléfono debe tener entre 7 y 15 dígitos.")]
    [RegularExpression(@"^\d+$", ErrorMessage = "El teléfono solo debe contener números.")]
    [Display(Name = "Teléfono")]
    public string Telefono { get; set; } = string.Empty;

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "La contraseña debe tener al menos 6 caracteres.")]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Debe confirmar la contraseña.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Las contraseñas no coinciden.")]
    [Display(Name = "Confirmar contraseña")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class ForgotPasswordViewModel
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;
}

public class ResetPasswordViewModel
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;
    [Required]
    public string Token { get; set; } = string.Empty;
    [Required, StringLength(100, MinimumLength = 6), DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;
    [Compare(nameof(Password))]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class VehiculoFormViewModel
{
    public int Id { get; set; }
    [Required, StringLength(10)]
    public string Placa { get; set; } = string.Empty;
    [Required]
    public string Marca { get; set; } = string.Empty;
    [Required]
    public string Modelo { get; set; } = string.Empty;
    [Required]
    public string Color { get; set; } = string.Empty;
    [Required]
    public TipoVehiculo Tipo { get; set; }
    public string? UsuarioId { get; set; }
    public string? FotoUrl { get; set; }
}

public class EspacioFormViewModel
{
    public int Id { get; set; }
    [Required]
    public string Numero { get; set; } = string.Empty;
    public int PosicionX { get; set; }
    public int PosicionY { get; set; }
    public int Ancho { get; set; } = 100;
    public int Alto { get; set; } = 60;
    public EstadoEspacio Estado { get; set; } = EstadoEspacio.Libre;
    public bool Activo { get; set; } = true;
}

public class ReservaFormViewModel
{
    [Required]
    public int EspacioId { get; set; }
    [Required]
    public int VehiculoId { get; set; }
    [Required]
    public DateTime Inicio { get; set; } = DateTime.Now;
    [Required]
    public DateTime Fin { get; set; } = DateTime.Now.AddHours(2);
    public string? Notas { get; set; }
}

public class LavadoFormViewModel
{
    [Required]
    public int VehiculoId { get; set; }
    [Required]
    public int ServicioLavadoId { get; set; }
}

public class EntradaParqueoViewModel
{
  [Required]
    public string Placa { get; set; } = string.Empty;
    public int? VehiculoId { get; set; }
    public int? EspacioId { get; set; }
}

public class SalidaParqueoViewModel
{
    [Required]
    public int ParqueoId { get; set; }
    [Required]
    public MetodoPago MetodoPago { get; set; }
}

public class SalidaParqueoPageViewModel
{
    public SalidaParqueoViewModel Form { get; set; } = new();
    public ParqueoSalidaDetalleDto Detalle { get; set; } = null!;
}

public class UsuarioFormViewModel
{
    public string? Id { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100)]
    [Display(Name = "Nombre completo")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "El documento es obligatorio.")]
    [StringLength(20, MinimumLength = 5)]
    [RegularExpression(@"^\d+$", ErrorMessage = "El documento solo debe contener números.")]
    [Display(Name = "Documento")]
    public string Documento { get; set; } = string.Empty;

    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "Ingrese un correo electrónico válido.")]
    [Display(Name = "Correo electrónico")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "El teléfono es obligatorio.")]
    [StringLength(15, MinimumLength = 7)]
    [RegularExpression(@"^\d+$", ErrorMessage = "El teléfono solo debe contener números.")]
    [Display(Name = "Teléfono")]
    public string Telefono { get; set; } = string.Empty;

    [StringLength(100, MinimumLength = 6, ErrorMessage = "La contraseña debe tener al menos 6 caracteres.")]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña")]
    public string? Password { get; set; }

    public List<string> Roles { get; set; } = [];
    public bool Activo { get; set; } = true;
}

public class UsuarioEditPageViewModel
{
    public UsuarioFormViewModel Usuario { get; set; } = new();
    public MembresiaDto? MembresiaActiva { get; set; }
    public IReadOnlyList<VehiculoDto> Vehiculos { get; set; } = [];
    public VehiculoRapidoFormViewModel NuevoVehiculo { get; set; } = new();
    public int? VehiculoEditarId { get; set; }
    public VehiculoRapidoFormViewModel VehiculoEditar { get; set; } = new();
    public string? VehiculoEditarFotoUrl { get; set; }
}

public class ClienteMembresiaViewModel
{
    public MembresiaDto? Membresia { get; set; }
    public IReadOnlyList<VehiculoDto> Vehiculos { get; set; } = [];
    public IReadOnlyList<TipoMembresiaResumenDto> PlanesDisponibles { get; set; } = [];

    public bool TieneMembresia => Membresia != null;
    public bool SinPlaca => TieneMembresia && Vehiculos.Count == 0;

    public DateTime? InicioLocal { get; set; }
    public DateTime? FinLocal { get; set; }
    public int DiasRestantes { get; set; }
    public int DiasTotales { get; set; } = 1;
    public int PorcentajeUsado { get; set; }
    public string TiempoRestanteTexto { get; set; } = "";
    public string EstadoMembresia { get; set; } = "";
    public bool PorVencer { get; set; }
    public bool VenceHoy { get; set; }
    public bool EstaVencida { get; set; }
    public int MesesRenovablesMaximos { get; set; }
    public DateTime? FinMaximoPermitidoLocal { get; set; }
    public bool PuedeRenovar => MesesRenovablesMaximos > 0 && !EstaVencida && !TieneRenovacionPendienteTaquilla;
    public PagoDto? RenovacionPagoPendiente { get; set; }
    public bool TieneRenovacionPendienteTaquilla => RenovacionPagoPendiente != null;

    public int MesesPlanInicial { get; set; }
    public string NombrePlanInicial { get; set; } = "";
    public int MesesVigenciaTotal { get; set; }
    /// <summary>Total de meses del plan (inicial + renovaciones confirmadas).</summary>
    public int MesesTotales { get; set; }
    public string DescripcionPlanVigente { get; set; } = "";
    public int MesesAgregadosRenovacion { get; set; }
    public decimal ValorMensualPlan { get; set; }
    public decimal ValorPlanInicialEstimado { get; set; }
    public decimal TotalPagadoRenovaciones { get; set; }
    public decimal ValorEstimadoVigencia { get; set; }
    public IReadOnlyList<MembresiaRenovacionMovimientoDto> HistorialRenovaciones { get; set; } = [];
}

public class ClientePerfilViewModel
{
    public UsuarioDto? Usuario { get; set; }
    public MembresiaDto? MembresiaActiva { get; set; }
    public IReadOnlyList<VehiculoDto> Vehiculos { get; set; } = [];
    public IReadOnlyList<PagoDto> PagosRecientes { get; set; } = [];
    public VehiculoRapidoFormViewModel NuevoVehiculo { get; set; } = new();
    public bool RequiereRegistrarPlaca => MembresiaActiva != null && Vehiculos.Count == 0;
}

public class VehiculoRapidoFormViewModel
{
    [Required(ErrorMessage = "La placa es obligatoria.")]
    [StringLength(6, MinimumLength = 6, ErrorMessage = "La placa debe tener 6 caracteres: 3 letras y 3 números.")]
    [RegularExpression(@"^[A-Za-z]{3}\d{3}$", ErrorMessage = "Formato inválido. Use 3 letras y 3 números (ej. ABC123).")]
    [Display(Name = "Placa (ABC123)")]
    public string Placa { get; set; } = string.Empty;

    [Display(Name = "Tipo")]
    public TipoVehiculo Tipo { get; set; } = TipoVehiculo.Automovil;

    [Required(ErrorMessage = "Seleccione una marca.")]
    [Display(Name = "Marca")]
    public string Marca { get; set; } = string.Empty;

    [StringLength(50, MinimumLength = 2, ErrorMessage = "Escriba el nombre de la marca (mínimo 2 caracteres).")]
    [Display(Name = "Nombre de la marca")]
    public string? MarcaPersonalizada { get; set; }

    [Display(Name = "Modelo")]
    public string? Modelo { get; set; }

    [StringLength(50, MinimumLength = 2, ErrorMessage = "Escriba el nombre del modelo (mínimo 2 caracteres).")]
    [Display(Name = "Nombre del modelo")]
    public string? ModeloPersonalizado { get; set; }

    [Required(ErrorMessage = "Seleccione un color.")]
    [Display(Name = "Color")]
    public string Color { get; set; } = string.Empty;

    [StringLength(30, MinimumLength = 2, ErrorMessage = "Escriba el nombre del color (mínimo 2 caracteres).")]
    [Display(Name = "Nombre del color")]
    public string? ColorPersonalizado { get; set; }
}

public class TarifaFormViewModel
{
    public int Id { get; set; }
    [Required]
    public TipoVehiculo TipoVehiculo { get; set; }
    [Range(0, 999999)]
    public decimal PrecioHora { get; set; }
    [Range(0, 999999)]
    public decimal PrecioMinimo { get; set; }
    public bool Activa { get; set; } = true;
}

public class MembresiaFormViewModel
{
    [Required]
    public string UsuarioId { get; set; } = string.Empty;
    [Required]
    public int TipoMembresiaId { get; set; }
    public bool RenovacionAutomatica { get; set; }
}

public class CapturaPlacaFormViewModel
{
    [Required]
    public TipoCaptura TipoCaptura { get; set; }
    public string? PlacaManual { get; set; }
    public decimal? ConfianzaOcr { get; set; }
    public MetodoPago MetodoPagoSalida { get; set; } = MetodoPago.Efectivo;
}
