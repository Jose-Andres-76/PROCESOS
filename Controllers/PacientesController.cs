using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigca.Data;
using Sigca.Models;

namespace Sigca.Controllers;

// HU-03 (Bryan): consultar y registrar pacientes con validación de datos obligatorios.
[Authorize(Roles = Roles.Recepcion)]
public class PacientesController : Controller
{
    private readonly AppDbContext _db;

    public PacientesController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index() => View(await CargarIndexAsync());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(PacientesIndexViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.Pacientes = await _db.Pacientes.OrderBy(p => p.Nombre).ToListAsync();
            return View(nameof(Index), model);
        }

        _db.Pacientes.Add(new Paciente
        {
            Nombre = model.Nombre.Trim(),
            Telefono = model.Telefono.Trim(),
            Email = model.Email?.Trim() ?? ""
        });

        await _db.SaveChangesAsync();
        TempData["Mensaje"] = "El paciente se registró correctamente.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<PacientesIndexViewModel> CargarIndexAsync() => new()
    {
        Pacientes = await _db.Pacientes.OrderBy(p => p.Nombre).ToListAsync()
    };
}
