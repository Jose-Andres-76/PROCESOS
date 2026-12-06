using System.ComponentModel.DataAnnotations;

namespace Sigca.Models;

public class PacienteFormModel
{
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(120, ErrorMessage = "El nombre no puede superar 120 caracteres.")]
    public string Nombre { get; set; } = "";

    [Required(ErrorMessage = "El teléfono es obligatorio.")]
    [StringLength(30, ErrorMessage = "El teléfono no puede superar 30 caracteres.")]
    public string Telefono { get; set; } = "";

    [EmailAddress(ErrorMessage = "Ingrese un correo válido.")]
    [StringLength(160, ErrorMessage = "El correo no puede superar 160 caracteres.")]
    public string? Email { get; set; }
}

public class PacientesIndexViewModel : PacienteFormModel
{
    public List<Paciente> Pacientes { get; set; } = new();
}

public class CitaFormModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Seleccione un paciente.")]
    public int PacienteId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Seleccione un profesional.")]
    public int ProfesionalId { get; set; }

    [Required(ErrorMessage = "Seleccione una fecha.")]
    [DataType(DataType.Date)]
    public DateTime? Fecha { get; set; }

    [Required(ErrorMessage = "Seleccione una hora disponible.")]
    public TimeSpan? HoraInicio { get; set; }
}

public class CitasIndexViewModel
{
    public CitaFormModel Formulario { get; set; } = new();

    public List<Paciente> Pacientes { get; set; } = new();

    public List<Profesional> Profesionales { get; set; } = new();

    public List<TimeSpan> HorasDisponibles { get; set; } = new();
    
    public List<Cita> Citas { get; set; } = new();
}
