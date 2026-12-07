using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigca.Data;
using Sigca.Models;

namespace Sigca.Controllers;

// HU-04 (Bryan): agendar citas dentro de la disponibilidad y evitar traslapes.
[Authorize(Roles = Roles.Recepcion)]
public class CitasController : Controller
{
    private static readonly TimeSpan DuracionCita = TimeSpan.FromMinutes(30);
    private readonly AppDbContext _db;

    public CitasController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> Index(int? profesionalId, DateTime? fecha, int? pacienteId)
    {
        var formulario = new CitaFormModel
        {
            ProfesionalId = profesionalId ?? 0,
            PacienteId = pacienteId ?? 0,
            Fecha = fecha?.Date
        };
        return View(await CargarIndexAsync(formulario));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Agendar(CitaFormModel formulario)
    {
        if (formulario.Fecha.HasValue && formulario.Fecha.Value.Date < DateTime.Today)
            ModelState.AddModelError(nameof(formulario.Fecha), "La fecha no puede estar en el pasado.");

        var pacienteExiste = formulario.PacienteId > 0 &&
            await _db.Pacientes.AnyAsync(p => p.Id == formulario.PacienteId);
        if (!pacienteExiste)
            ModelState.AddModelError(nameof(formulario.PacienteId), "Seleccione un paciente válido.");

        var profesionalExiste = formulario.ProfesionalId > 0 &&
            await _db.Profesionales.AnyAsync(p => p.Id == formulario.ProfesionalId);
        if (!profesionalExiste)
            ModelState.AddModelError(nameof(formulario.ProfesionalId), "Seleccione un profesional válido.");

        if (!ModelState.IsValid)
            return View(nameof(Index), await CargarIndexAsync(formulario));

        var fecha = formulario.Fecha!.Value.Date;
        var horaInicio = formulario.HoraInicio!.Value;
        var inicio = fecha.Add(horaInicio);
        var fin = inicio.Add(DuracionCita);

        if (inicio <= DateTime.Now)
        {
            ModelState.AddModelError(nameof(formulario.HoraInicio), "Seleccione una hora futura.");
            return View(nameof(Index), await CargarIndexAsync(formulario));
        }

        var bloques = await _db.Bloques
            .Where(b => b.ProfesionalId == formulario.ProfesionalId && b.Dia == fecha.DayOfWeek)
            .ToListAsync();

        var dentroDeDisponibilidad = bloques.Any(b =>
            horaInicio >= b.HoraInicio &&
            horaInicio + DuracionCita <= b.HoraFin &&
            (horaInicio - b.HoraInicio).Ticks % DuracionCita.Ticks == 0);

        if (!dentroDeDisponibilidad)
        {
            ModelState.AddModelError(nameof(formulario.HoraInicio),
                "La hora seleccionada no corresponde a un bloque disponible del profesional.");
            return View(nameof(Index), await CargarIndexAsync(formulario));
        }

        var seTraslapa = await _db.Citas.AnyAsync(c =>
            c.ProfesionalId == formulario.ProfesionalId &&
            c.Estado != "Cancelada" &&
            c.Inicio < fin && c.Fin > inicio);

        if (seTraslapa)
        {
            ModelState.AddModelError(nameof(formulario.HoraInicio),
                "Ese horario acaba de ser reservado. Seleccione otro horario disponible.");
            return View(nameof(Index), await CargarIndexAsync(formulario));
        }

        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var usuarioId))
        {
            ModelState.AddModelError("", "No se pudo identificar al usuario que registra la cita.");
            return View(nameof(Index), await CargarIndexAsync(formulario));
        }

        _db.Citas.Add(new Cita
        {
            PacienteId = formulario.PacienteId,
            ProfesionalId = formulario.ProfesionalId,
            Inicio = inicio,
            Fin = fin,
            Estado = "Programada",
            CreadaPorId = usuarioId,
            FechaCreacion = DateTime.Now
        });

        await _db.SaveChangesAsync();
        TempData["Mensaje"] = "La cita se agendó correctamente.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<CitasIndexViewModel> CargarIndexAsync(CitaFormModel formulario)
    {
        var model = new CitasIndexViewModel
        {
            Formulario = formulario,
            Pacientes = await _db.Pacientes.OrderBy(p => p.Nombre).ToListAsync(),
            Profesionales = await _db.Profesionales.OrderBy(p => p.Nombre).ToListAsync(),
            Citas = await _db.Citas
                .Include(c => c.Paciente)
                .Include(c => c.Profesional)
                .OrderByDescending(c => c.Inicio)
                .Take(50)
                .ToListAsync()
        };

        if (formulario.Fecha.HasValue && formulario.ProfesionalId > 0)
        {
            var fecha = formulario.Fecha.Value.Date;
            var bloques = await _db.Bloques
                .Where(b => b.ProfesionalId == formulario.ProfesionalId && b.Dia == fecha.DayOfWeek)
                .ToListAsync();
            var citasActivas = await _db.Citas
                .Where(c => c.ProfesionalId == formulario.ProfesionalId &&
                            c.Estado != "Cancelada" &&
                            c.Inicio < fecha.AddDays(1) && c.Fin > fecha)
                .ToListAsync();

            foreach (var bloque in bloques)
            {
                for (var hora = bloque.HoraInicio; hora + DuracionCita <= bloque.HoraFin; hora += DuracionCita)
                {
                    var inicio = fecha.Add(hora);
                    var fin = inicio.Add(DuracionCita);
                    var ocupado = citasActivas.Any(c => c.Inicio < fin && c.Fin > inicio);
                    if (!ocupado && inicio > DateTime.Now)
                        model.HorasDisponibles.Add(hora);
                }
            }

            model.HorasDisponibles = model.HorasDisponibles.Distinct().OrderBy(h => h).ToList();
        }

        return model;
    }
}
