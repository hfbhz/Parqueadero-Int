using Microsoft.EntityFrameworkCore;
using ParqueaderoInteligente.Application.DTOs;
using ParqueaderoInteligente.Application.Interfaces;
using ParqueaderoInteligente.Domain.Entities;
using ParqueaderoInteligente.Domain.Enums;
using ParqueaderoInteligente.Infrastructure.Data;

namespace ParqueaderoInteligente.Infrastructure.Services;

public class MapaLayoutService : IMapaLayoutService
{
    private readonly AppDbContext _context;

    public MapaLayoutService(AppDbContext context) => _context = context;

    public async Task<IReadOnlyList<ElementoMapaDto>> GetElementosAsync(CancellationToken cancellationToken = default)
    {
        return await _context.ElementosMapa.AsNoTracking()
            .OrderBy(e => e.Capa).ThenBy(e => e.Id)
            .Select(e => ToDto(e))
            .ToListAsync(cancellationToken);
    }

    public async Task<ElementoMapaDto> CreateElementoAsync(ElementoMapaCreateDto dto, CancellationToken cancellationToken = default)
    {
        var (ancho, alto, capa) = DefaultSize(dto.Tipo);
        if (dto.Ancho is > 0) ancho = dto.Ancho.Value;
        if (dto.Alto is > 0) alto = dto.Alto.Value;
        var entity = new ElementoMapa
        {
            Tipo = dto.Tipo,
            Etiqueta = string.IsNullOrWhiteSpace(dto.Etiqueta) ? DefaultLabel(dto.Tipo) : dto.Etiqueta.Trim(),
            PosicionX = dto.PosicionX,
            PosicionY = dto.PosicionY,
            Ancho = ancho,
            Alto = alto,
            Capa = capa
        };
        _context.ElementosMapa.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);
        return ToDto(entity);
    }

    public async Task UpdateElementoAsync(ElementoMapaUpdateDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await _context.ElementosMapa.FindAsync([dto.Id], cancellationToken)
            ?? throw new InvalidOperationException("Elemento no encontrado.");
        entity.PosicionX = dto.PosicionX;
        entity.PosicionY = dto.PosicionY;
        entity.Ancho = dto.Ancho;
        entity.Alto = dto.Alto;
        if (!string.IsNullOrWhiteSpace(dto.Etiqueta))
            entity.Etiqueta = dto.Etiqueta.Trim();
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteElementoAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.ElementosMapa.FindAsync([id], cancellationToken)
            ?? throw new InvalidOperationException("Elemento no encontrado.");
        _context.ElementosMapa.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
    }

    private static ElementoMapaDto ToDto(ElementoMapa e) =>
        new(e.Id, e.Tipo, e.Etiqueta, e.PosicionX, e.PosicionY, e.Ancho, e.Alto, e.Capa);

    private static (int Ancho, int Alto, int Capa) DefaultSize(TipoElementoMapa tipo) => tipo switch
    {
        TipoElementoMapa.Via => (240, 44, 0),
        TipoElementoMapa.Columna => (48, 48, 0),
        TipoElementoMapa.ColumnaRedonda => (48, 48, 0),
        TipoElementoMapa.AscensorEscalera => (140, 120, 0),
        TipoElementoMapa.ZonaLavado => (200, 90, 0),
        TipoElementoMapa.Entrada => (120, 56, 2),
        TipoElementoMapa.Salida => (120, 56, 2),
        _ => (120, 48, 1)
    };

    private static string DefaultLabel(TipoElementoMapa tipo) => tipo switch
    {
        TipoElementoMapa.Via => "Vía",
        TipoElementoMapa.Columna => "Columna",
        TipoElementoMapa.ColumnaRedonda => "Columna redonda",
        TipoElementoMapa.AscensorEscalera => "Ascensor / Escaleras",
        TipoElementoMapa.ZonaLavado => "Zona lavado",
        TipoElementoMapa.Entrada => "ENTRADA",
        TipoElementoMapa.Salida => "SALIDA",
        _ => "Zona"
    };
}
