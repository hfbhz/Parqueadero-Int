## Migraciones

Generar la migración inicial:

```bash
dotnet ef migrations add InitialCreate --project ../ParqueaderoInteligente.Infrastructure --startup-project .
dotnet ef database update --project ../ParqueaderoInteligente.Infrastructure --startup-project .
```

En Development el proyecto usa `EnsureCreated` + seed automático si no hay migraciones aplicadas.
