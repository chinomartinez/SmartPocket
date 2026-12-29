# Usar la app local en el celular

Cómo abrir en el celular la app que corre en la PC, sin desplegar. Los pasos todavía no se probaron (29/12/2026).

## Por cable USB (Android con Chrome)

Es la más simple: no cambia la configuración, porque el celular usa el `localhost` de la PC.

1. Levantar la API y el front como siempre.
2. En el celular, activar "Depuración por USB" en las opciones de desarrollador y conectarlo.
3. En el Chrome de la PC, abrir `chrome://inspect/#devices`, entrar a **Port forwarding** y agregar `5173` → `localhost:5173` y `5261` → `localhost:5261`.
4. Marcar **Enable port forwarding** y aceptar el permiso en el celular.
5. En el Chrome del celular, abrir `http://localhost:5173`.

Desde `chrome://inspect/#devices` también se ve la consola del celular, si algo falla.

## Por Wi-Fi (también iPhone)

Con la PC y el celular en la misma red. `<IP>` es la de la PC (`ipconfig`).

Desde `backend/src/`:

```powershell
$env:AllowedOrigins__0 = "http://<IP>:5173"
dotnet run --project SmartPocket.WebApi/SmartPocket.WebApi.csproj -- --urls http://0.0.0.0:5261
```

Desde `webapp/`, en otra terminal:

```powershell
$env:VITE_API_BASE_URL = "http://<IP>:5261/api"
pnpm run dev --host
```

En el celular, abrir `http://<IP>:5173`. En el firewall de Windows, permitir solo redes privadas. La API no tiene autenticación: mientras esté levantada, cualquiera en la misma red puede entrar, así que hay que cerrarla al terminar.

## Qué probar

Cada módulo tiene su lista en su carpeta de `docs/planning/`. Al sumar una, se agrega acá.

- **Reportes:** [prueba-en-celular.md](../planning/reportes/prueba-en-celular.md). Pendiente.
