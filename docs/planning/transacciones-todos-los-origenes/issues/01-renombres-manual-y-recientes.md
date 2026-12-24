# 01: Renombres a Manual* y Recientes en el Dashboard

Type: enhancement
Status: ready-for-agent

**What to build:** Preparación sin cambio de comportamiento. Los casos de uso de Transactions que son solo de **transacciones manuales** lo dicen en su nombre, y los recientes pasan a la feature Dashboard, que es la única que los usa. La app se ve y funciona igual que antes.

**Blocked by:** None (can start immediately).

- [x] Crear, editar, eliminar y obtener por id de Transactions pasan a `Manual*`: handlers, commands, requests, DTOs y validators. Editar y eliminar siguen rechazando lo que no es manual.
- [x] Listar se queda en Transactions con su nombre; se corrige el error de tipeo del nombre de su handler.
- [x] Recientes pasa a la feature Dashboard del backend, con su endpoint en el controller del dashboard, y se corrige el error de tipeo del nombre de su request.
- [x] En el frontend, el hook de recientes pasa al servicio del dashboard y su caché queda bajo la clave `dashboard`. Las mutaciones que hoy actualizan los recientes los siguen actualizando.
- [x] Los endpoints de las transacciones manuales mantienen sus rutas.
- [x] Los tests de integración de editar y eliminar se renombran y siguen pasando. `dotnet test`, `pnpm run build` y `pnpm test` en verde.
- [x] El punto 3 de `docs/planning/recurring-events/observaciones-pendientes.md` queda marcado como hecho.

Spec: `../spec.md` (Renombres a `Manual*`).
