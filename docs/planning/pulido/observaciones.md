# Observaciones del pulido (fase 3.11)

Lo que el usuario encuentra al usar la app desde el celular. Lo que ya estaba anotado antes está en `docs/planning/roadmap.md`, en la fase 3.11 y en "Deuda conocida".

El repo es público: no anotar montos ni datos reales.

Cada punto dice la pantalla, el tipo (error, cambio, agregado o rediseño), qué pasa, qué se espera, dónde está en el código y su estado.

## Observaciones

### 1. Los montos en pesos no muestran los centavos

- **Pantalla:** Dashboard (balances y transacciones recientes) y Transacciones.
- **Tipo:** cambio.
- **Estado:** anotado, sin empezar. Falta decidir el formato.
- **Qué pasa:** los montos en pesos se ven redondeados, sin centavos. Para verlos hay que abrir la transacción.
- **Qué se espera:** ver los centavos sin abrir la transacción.
- **Dónde:** `formatCurrency` (`webapp/src/utils/formatters.ts`) usa 0 decimales para ARS y 2 para las demás monedas. Es a propósito, no un error de datos: el monto guardado tiene los centavos.
- **Alcance:** la función es compartida, así que cambiarla también afecta a Cuentas, Transferencias, Tarjetas, Recurrentes y Reportes.
- **A decidir:** mostrar siempre dos decimales (recomendado: todos los montos quedan iguales y alineados) o solo cuando hay centavos.
- **Al hacerlo:** revisar en el celular que los montos largos entren y actualizar los tests que esperan pesos sin decimales.
