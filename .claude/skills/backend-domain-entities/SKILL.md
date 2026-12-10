---
name: backend-domain-entities
description: Crea y modifica entidades de dominio y configuraciones de Entity Framework Core en el backend de SmartPocket. Úsala al trabajar en backend/src/SmartPocket.Domain, backend/src/SmartPocket.Persistence, modelos de dominio, entidades, value objects, IEntityTypeConfiguration, ToTable, auditoría, soft delete o mapeos EF Core.
---

# Entidades de dominio y EF Core

Aplica las convenciones de SmartPocket para diseñar entidades de dominio con comportamiento encapsulado y mapearlas correctamente con Entity Framework Core.

## Cuándo usar esta skill

Activa esta skill cuando la tarea implique:

- Crear o modificar una entidad bajo `backend/src/SmartPocket.Domain/`.
- Agregar propiedades, relaciones, constructores o métodos de comportamiento a una entidad.
- Crear un value object del dominio.
- Crear una configuración `IEntityTypeConfiguration<T>`.
- Configurar propiedades, relaciones, precisión decimal, iconos o monedas en EF Core.
- Declarar el nombre de tabla con `ToTable` en la configuración.
- Configurar auditoría, timestamps o soft delete.
- Revisar por qué una entidad o configuración no se persiste correctamente.

## Reglas generales

- Escribe identificadores y nombres de archivos en inglés.
- Mantén la comunicación y los comentarios técnicos del proyecto en español cuando corresponda.
- Trabaja dentro de `backend/src/SmartPocket.Domain/` para el modelo de dominio y de `backend/src/SmartPocket.Persistence/` para la persistencia.
- Revisa entidades y configuraciones similares antes de crear una nueva.
- No agregues configuraciones, abstracciones o validaciones que no sean necesarias para el caso de uso.
- Mantén las reglas de negocio en la entidad cuando pertenezcan a su estado o comportamiento.
- No conviertas la entidad en una clase plana de propiedades sin comportamiento cuando existan invariantes o transiciones de estado.

## Límites entre Domain y Persistence

Respeta la dirección de dependencias existente:

```text
SmartPocket.Persistence → SmartPocket.Domain → SmartPocket.SharedKernel
```

- Mantén `SmartPocket.Domain` independiente de Entity Framework Core.
- No agregues referencias de `Microsoft.EntityFrameworkCore` al proyecto Domain.
- Mantén las configuraciones, `EntityTypeBuilder`, `ComplexProperty` y detalles de tablas en `SmartPocket.Persistence`.
- No uses atributos de persistencia en las entidades de dominio salvo que exista una decisión explícita y justificada.
- No agregues paquetes EF Core innecesarios al proyecto Domain.
- Revisa `ISmartPocketContext` cuando una entidad deba formar parte del contrato de persistencia. El contrato expone acceso genérico (`Query<T>()`, `AddEntity<T>()`, `FindAsync<T>()`); no declares `DbSet` en `SmartPocketContext`.

Ambos proyectos usan `net10.0`, `Nullable` habilitado e `ImplicitUsings` habilitado. Respeta estas opciones al crear código:

- Declara tipos anulables con `?` cuando una propiedad, navegación o clave foránea pueda faltar.
- Usa `= default!` únicamente cuando EF Core materialice una propiedad no anulable o cuando el constructor garantice su asignación.
- Evita usar `!` para ocultar estados potencialmente inválidos.
- Revisa conjuntamente la nulabilidad de la navegación y su clave foránea.
- No agregues imports redundantes que ya estén disponibles por `ImplicitUsings`, pero conserva explícitamente los imports necesarios para namespaces del proyecto.

## Estructura y nombres

- Usa nombres singulares para las entidades: `Account`, `Transaction`, `CreditCard`.
- Usa nombres plurales para las tablas (`Accounts`, `Transactions`, `CreditCards`) y decláralos siempre con `ToTable`.
- Usa carpetas plurales para agrupar entidades: `Accounts/`, `Transactions/`, `CreditCards/`.
- Coloca las configuraciones en `backend/src/SmartPocket.Persistence/EntityConfigurations/`.
- Mantén la misma estructura de carpetas y namespace entre el dominio y sus configuraciones cuando sea conveniente.
- Nombra las configuraciones con el sufijo `_EntityConfig`: `Account_EntityConfig`.

## Crear una entidad de dominio

### Elegir la clase base

Usa la clase base mínima que represente las necesidades de la entidad:

| Necesidad | Base o interfaz |
| --- | --- |
| Entidad sin identificador propio | `BaseEntity` |
| Entidad con identificador | `BaseEntity<T>` |
| Identificador, auditoría, timestamps y soft delete | `BaseAuditEntity<T>` |
| Solo soft delete | `IDeletable` |
| Solo timestamps y auditoría temporal | `ITimestampedEntity` |

Importa los tipos desde `SmartPocket.SharedKernel.Entities`.

Si la entidad tiene `Id`, hereda de `BaseEntity<T>` o de `BaseAuditEntity<T>`. El identificador de `BaseEntity<T>` usa `init`; no agregues un setter público alternativo.

`BaseAuditEntity<T>` ya implementa `ITimestampedEntity` e `IDeletable`, inicializa `IsDeleted` y expone `SetCreated` y `SetLastModified`. No dupliques esas propiedades o métodos en la entidad.

### Propiedades

- Expón propiedades con `get` público y `set` privado.
- Usa `= default!` para propiedades no anulables que EF Core inicializa o que se establecen desde un constructor.
- Mantén las colecciones de navegación inicializadas, normalmente con `new List<T>()`.
- Declara las navegaciones con el tipo de navegación y las claves foráneas que necesite el modelo.
- No uses setters públicos para permitir modificaciones desde cualquier capa.
- Para propiedades calculadas, expresa el cálculo en la entidad y configura la columna calculada solo si realmente debe persistirse o consultarse en la base de datos.

Ejemplo de propiedades y navegación:

```csharp
public class Account : BaseAuditEntity<int>
{
    public string Name { get; private set; } = default!;
    public Icon Icon { get; private set; } = default!;
    public string CurrencyCode { get; private set; } = default!;
    public decimal InitialBalance { get; private set; }

    public ICollection<Transaction> Transactions { get; private set; } = new List<Transaction>();
}
```

### Constructores

- Define una API de creación mediante constructor público o fábrica estática, según la complejidad de la creación y las invariantes que deban garantizarse.
- Asigna los datos directamente en esa API de creación. Reutiliza `Update` solo cuando crear y actualizar compartan realmente las mismas reglas; no llames a `Update` por defecto para evitar asignaciones repetidas.
- Para constructores complejos, agrega también un constructor privado sin parámetros para que EF Core pueda materializar la entidad.
- Si el constructor sin parámetros solo existe para EF Core, deja un comentario breve que lo indique.
- Inicializa las colecciones de navegación en la declaración o en los constructores.
- Cuando las pruebas unitarias necesiten navegar desde la entidad recién creada, proporciona constructores o fábricas que inicialicen también los objetos de navegación necesarios. No dependas de reflexión para completar el estado del objeto.
- No hagas público el constructor sin parámetros salvo que exista una razón concreta del modelo.

Ejemplo:

```csharp
private CreditCard()
{
    // Para EF Core
}

public CreditCard(
    string name,
    Icon icon,
    string currencyCode,
    decimal creditLimit)
{
    Update(name, icon, currencyCode, creditLimit);
}
```

### Comportamiento y actualización

- Agrega un método `Update` cuando la entidad sea editable y una operación coherente necesite modificar su estado.
- Usa métodos con nombres de dominio para transiciones específicas cuando encapsulen una regla o protejan una invariante; no los agregues solo para envolver asignaciones.
- Valida las invariantes propias de la entidad antes de modificar su estado. Las reglas que dependan de otras entidades, consultas o del contexto de la operación pueden corresponder a la feature.
- Reutiliza lógica entre constructor, fábrica y actualización cuando sus reglas sean realmente las mismas. No fuerces una operación de creación a pasar por un `Update` con semántica distinta.
- Usa los guards existentes de `SmartPocket.SharedKernel.Guards` cuando ya cubran la validación requerida.
- Devuelve excepciones coherentes con las convenciones existentes si los datos no pueden formar un estado válido.
- No agregues un método `Update` genérico si la entidad solo puede modificarse mediante operaciones específicas. Tampoco agregues variantes específicas por origen o caso de uso sin una regla distinta que lo justifique.

### Elegir métodos de dominio considerando el costo de datos

Antes de agregar un método que calcula o cambia un estado, evalúa tanto su responsabilidad como los datos que necesita:

- Identifica qué invariante o transición protege y si esa regla pertenece a la entidad.
- Determina si los datos requeridos ya forman parte del estado cargado para la operación o si el método obligaría a cargar relaciones adicionales.
- No exijas cargar colecciones o grafos grandes solo para calcular y guardar un valor escalar, como un estado. El dominio no debe acceder a la base de datos para obtenerlos.
- Si la regla pertenece al dominio pero depende de datos externos o de una colección grande, consulta/proyecta en la feature solo los valores mínimos necesarios y pásalos a la operación de dominio cuando corresponda.
- Si el valor es únicamente de lectura y no necesita persistirse, considera calcularlo en la proyección de consulta en vez de agregar estado o métodos a la entidad.
- Considera una actualización incremental solo si el agregado ya dispone de información suficiente y la regla puede mantenerse consistente; no la introduzcas como optimización especulativa.

Un método como `Recalculate...` no se justifica automáticamente porque el valor se llame “estado”. Comprueba si es necesario persistirlo, qué relaciones requiere y si el costo de mantenerlo en el agregado es adecuado para la operación real.

Ejemplo:

```csharp
public void Update(string name, Icon icon, string currencyCode, bool includeInBalanceGlobal)
{
    Name = name.GetIfNotNullOrWhiteSpace(nameof(name));
    Icon = icon;
    CurrencyCode = currencyCode.GetIfNotNullOrWhiteSpace(nameof(currencyCode));
    IncludeInBalanceGlobal = includeInBalanceGlobal;
}
```

### Value objects

- Para tipos pequeños e inmutables del dominio usa `readonly record struct`.
- Sigue el patrón existente de `backend/src/SmartPocket.Domain/Icon.cs`.
- Mantén las validaciones propias del value object junto al tipo cuando sea apropiado.
- Configura los value objects como `ComplexProperty` en EF Core.
- Configura explícitamente sus propiedades requeridas, longitudes y precisión cuando las convenciones no sean suficientes.

Ejemplo de forma:

```csharp
public readonly record struct DayRange(int StartDay, int EndDay);
```

### Enums de dominio expuestos en la API

Exponer un enum de dominio en un Command o DTO es una excepción, no la opción por defecto. Úsalo con criterio: hoy se acepta porque la API tiene un único cliente (el frontend del mismo repo) y el vocabulario de la API coincide con el del dominio (por ejemplo `CreditCardStatementStatus` o `RecurrenceFrequency`).

> ⚠️ **Acopla el contrato de la API al dominio.** El enum se serializa como string en el JSON y, si se persiste con `HasConversion<string>()`, también en la base. Renombrar o eliminar un miembro rompe el frontend y los datos guardados sin error de compilación en el backend. Hoy el riesgo es bajo, pero puede dejar de serlo.

Antes de exponer un enum de dominio, evalúa:

- Si la API tendrá clientes externos o versionado: en ese caso, crea un enum o string propio en Features y mapéalo.
- Si el vocabulario de la API debe diferir del dominio o el enum tiene miembros internos que el cliente no debe ver: no lo expongas.
- Si se cumple alguna de estas condiciones para un enum ya expuesto, sepáralo en ese momento.

Si lo expones:

- Serializa como string con `[JsonConverter(typeof(JsonStringEnumConverter<T>))]` en la propiedad del Command/DTO, no en el enum de dominio.
- Asigna valores numéricos explícitos y no reutilices un valor eliminado.
- Antes de renombrar o eliminar un miembro, actualiza el tipo TypeScript (union de strings) del frontend y agrega una migración que convierta los valores persistidos.

## Configurar EF Core

### Crear la configuración

Implementa `IEntityTypeConfiguration<TEntity>` en una clase con el sufijo `_EntityConfig`:

```csharp
internal class Account_EntityConfig : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.Property(x => x.Name)
            .HasMaxLength(200)
            .IsRequired();
    }
}
```

Usa los imports de `Microsoft.EntityFrameworkCore` y `Microsoft.EntityFrameworkCore.Metadata.Builders` según sean necesarios.

### Aprovechar las convenciones

`SmartPocketContext.OnModelCreating` ejecuta:

```csharp
modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
```

Por ello:

- No registres manualmente cada configuración en `OnModelCreating`.
- No agregues `HasKey(x => x.Id)` si la convención ya identifica la clave.
- Declara siempre `ToTable` con el nombre plural de la tabla; no dependas de la convención del nombre del tipo o del `DbSet`.
- Configura explícitamente solo los requisitos que no cubran las convenciones: nombre de tabla, longitudes, required/optional, precisión, relaciones, columnas calculadas y comportamientos de borrado.

### Extensiones existentes

Reutiliza las extensiones de `backend/src/SmartPocket.Persistence/EntityConfigurations/MapPropertyExtensions.cs`:

- `ConfigureCurrency(...)` para códigos de moneda de tres caracteres.
- `ConfigureIcon(...)` para mapear `Icon` como propiedad compleja.
- `IsNumeric(...)` para propiedades `decimal` con precisión y escala centralizadas.
- `IsNotRequired()` para propiedades opcionales cuando mejore la legibilidad.

Ejemplo:

```csharp
builder.ConfigureIcon(x => x.Icon);
builder.ConfigureCurrency(x => x.CurrencyCode);
builder.Property(x => x.InitialBalance)
    .IsNumeric()
    .IsRequired();
```

### Relaciones

- Configura relaciones explícitamente cuando haya más de una navegación posible, una clave foránea no convencional, un comportamiento de borrado específico o una relación opcional.
- Usa `HasOne`, `WithMany`, `HasForeignKey`, `IsRequired` y `OnDelete` solo cuando expresen una decisión real del modelo.
- Revisa el impacto de `Cascade`, `Restrict` o `NoAction` sobre datos relacionados.
- No configures una navegación dos veces desde entidades diferentes sin comprobar que las configuraciones sean compatibles.
- Para relaciones opcionales, asegúrate de que la clave foránea y la navegación puedan ser nulas según el modelo.

### Configuración común

`SmartPocketContext` ejecuta `ApplyCommonConfigs(...)` desde `OnModelCreating`. Esta utilidad detecta interfaces aplicables y agrega configuraciones comunes:

- `IDeletable`: `HasQueryFilter(x => !x.IsDeleted)`.
- `ITimestampedEntity`: valores SQL por defecto y generación de timestamps.
- Configuración de tenant cuando se habilite en `CommonEntityConfiguration`.

No dupliques en la configuración individual los filtros globales, timestamps o propiedades que ya aplica `ApplyCommonConfigs`.

### Columnas calculadas

Si una propiedad calculada debe consultarse desde la base de datos:

- Mantén el cálculo expresado claramente en la entidad.
- Configura `HasComputedColumnSql` en la configuración.
- Usa `ValueGeneratedOnAddOrUpdate()` cuando corresponda.
- Verifica que el SQL sea compatible con el proveedor actual, SQLite, y documenta la decisión si no es obvia.

El proveedor actual de Persistence es `Microsoft.EntityFrameworkCore.Sqlite`. No asumas comportamiento de SQL Server o PostgreSQL al crear SQL para columnas calculadas, valores por defecto, timestamps o conversiones. Si cambia el proveedor, revisa las configuraciones dependientes del dialecto SQL.

## Nombrar la tabla

Declara el nombre de la tabla en la configuración de la entidad, con nombre plural y en `PascalCase`:

```csharp
internal class Account_EntityConfig : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable("Accounts");

        builder.Property(x => x.Name)
            .HasMaxLength(200)
            .IsRequired();
    }
}
```

- Usa el plural de la entidad: `Account` → `Accounts`, `CreditCardPurchase` → `CreditCardPurchases`.
- Declara `ToTable` siempre, incluso cuando la convención coincida. Así el nombre no depende del nombre del tipo ni de un `DbSet`.
- No agregues `DbSet` en `SmartPocketContext` para registrar la entidad. Las entidades se descubren por `ApplyConfigurationsFromAssembly(...)` y se acceden mediante `Query<T>()`, `AddEntity<T>()` o `FindAsync<T>()`.

## Flujo de trabajo

1. Identifica la entidad relacionada y revisa ejemplos existentes en el mismo agregado o feature.
2. Define el namespace, carpeta plural y nombre singular.
3. Elige `BaseEntity<T>`, `BaseAuditEntity<T>`, `BaseEntity` o las interfaces individuales.
4. Define propiedades, claves foráneas, navegaciones y value objects.
5. Elige constructor o fábrica estática para crear estados válidos y agrega un constructor privado para EF Core si es necesario.
6. Agrega `Update` o métodos de comportamiento solo cuando encapsulen cambios coherentes o invariantes reales; considera el costo de los datos requeridos.
7. Crea la configuración `_EntityConfig` y aplica solo las reglas de persistencia necesarias.
8. Reutiliza las extensiones de `MapPropertyExtensions` y evita duplicar `ApplyCommonConfigs`.
9. Declara `builder.ToTable("<Plural>")` en la configuración y actualiza el contrato si corresponde.
10. Revisa si el cambio requiere una migración según el flujo actual del backend.

## Checklist de validación

- [ ] La entidad está bajo `backend/src/SmartPocket.Domain/`.
- [ ] La carpeta es plural y el nombre de la entidad es singular.
- [ ] La clase hereda de la base o interfaces adecuadas.
- [ ] Las propiedades mutables tienen setter privado o una excepción justificada por una clase base.
- [ ] Las invariantes propias de la entidad se validan en su API de creación/actualización y las reglas dependientes del contexto se asignan a la capa adecuada.
- [ ] Ningún método de dominio exige cargar relaciones extensas solo para calcular un valor escalar.
- [ ] Las navegaciones y colecciones se inicializan para evitar estados nulos innecesarios en pruebas.
- [ ] Existe constructor privado para EF Core cuando el constructor de dominio es complejo.
- [ ] Los value objects usan `readonly record struct` cuando corresponde.
- [ ] Exponer un enum de dominio en la API está justificado; si se expone, tiene valores explícitos y sus renombres actualizan el tipo TypeScript y los datos persistidos.
- [ ] La configuración implementa `IEntityTypeConfiguration<T>`.
- [ ] La configuración usa el sufijo `_EntityConfig` y está en Persistence.
- [ ] No se duplican convenciones, filtros globales o timestamps comunes.
- [ ] Se reutilizan `ConfigureIcon`, `ConfigureCurrency`, `IsNumeric` u otras extensiones cuando aplican.
- [ ] Las relaciones tienen el comportamiento de borrado intencional.
- [ ] La configuración declara `ToTable` con el nombre plural de la tabla.
- [ ] `ISmartPocketContext` fue revisado si el contrato necesita la entidad.
## Troubleshooting

| Problema | Revisión |
| --- | --- |
| La configuración no se aplica | Comprueba el assembly, namespace, implementación de `IEntityTypeConfiguration<T>` y el sufijo/nombre de la clase. |
| La entidad aparece con una tabla inesperada | Comprueba que la configuración declare `ToTable` con el plural correcto; no dependas de la convención del nombre del tipo ni de un `DbSet`. |
| Una entidad auditada no filtra eliminados | Comprueba que implemente `IDeletable` directamente o mediante `BaseAuditEntity<T>` y que `ApplyCommonConfigs` se ejecute. |
| Faltan timestamps | Comprueba `ITimestampedEntity` y evita sobrescribir la configuración común sin necesidad. |
| Un value object no se persiste | Configúralo con `ComplexProperty` y mapea sus propiedades internas. |
| Una relación elimina datos incorrectamente | Revisa `OnDelete`, la opcionalidad y las claves foráneas de ambos lados. |
| Las pruebas encuentran navegaciones nulas | Inicializa colecciones y proporciona constructores o fábricas de prueba con las navegaciones necesarias. |
| EF Core no puede crear la entidad | Agrega o corrige el constructor sin parámetros privado/protegido requerido para materialización. |
