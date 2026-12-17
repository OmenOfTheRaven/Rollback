<p align="center">
  <img src="https://pub-26fa7d3d2fd04fc689cbeb02a6f20b2e.r2.dev/rollback/icon.png" height="512" style="image-rendering: pixelated; vertical-align: middle;" alt="Rollback Icon">
</p>

<p align="center">
  <img src="https://img.shields.io/badge/.NET-9.0-512BD4?logo=dotnet&logoColor=white" alt=".NET 9">
  <img src="https://img.shields.io/badge/TShock-6.2.1-blue" alt="TShock 6.2.1">
  <img src="https://img.shields.io/badge/version-1.0.0-green" alt="Version 1.0.0">
  <img src="https://img.shields.io/badge/license-GPLv3-red" alt="GPLv3">
</p>

<p align="center">
  <a href="README.md"><img src="https://img.shields.io/badge/Language-English-blue?style=for-the-badge&logo=googletranslate&logoColor=white" alt="English"></a> <a href="README.es.md"><img src="https://img.shields.io/badge/Idioma-Espa%C3%B1ol-red?style=for-the-badge&logo=googletranslate&logoColor=white" alt="Español"></a>
</p>

Rollback es un plugin de [TShock](https://github.com/Pryaxis/TShock) para Terraria que registra el historial de ediciones del mundo y permite revertir modificaciones por radio, tiempo y jugador.

## Qué hace

Escribes `/rollback`, indicas qué tan grande es la zona y cuántos minutos quieres regresar, y el plugin restaura lo que había ahí. Sirve cuando llega alguien a destruir cosas, cuando una dinamita explota donde no debía o cuando rompes tu propio cofre sin querer.

```
/rollback <radio> <minutos> [jugador]
```

## <img src="https://pub-26fa7d3d2fd04fc689cbeb02a6f20b2e.r2.dev/PartyGirl.png" height="32" style="image-rendering: pixelated; vertical-align: middle;" alt=""> Característica

Rollback recupera las construcciones y objetos de tu mundo, y te ayuda a reparar en poco tiempo los daños causados por accidentes u otros jugadores.

* Bloques y paredes
* Cofres y su contenido
* Muebles
* Letreros y lápidas
* Cableado y teletransportadores
* Marcos de objetos y exhibidores

Si quieres, puedes aplicarlo a un solo jugador y así lo que hicieron los demás se queda igual. El historial viejo se borra solo.

## ⚠️ Notas

> El plugin está en desarrollo activo, puede haber cambios y errores.

Donde mejor funciona es con accidentes y destrozos de otros jugadores. En construcciones muy grandes y detalladas puede que notes algunas pequeñas uniones visuales.

## 📸 Míralo en acción

| Antes | Después del daño | Después del rollback |
| :---: | :---: | :---: |
|<br><img src="https://pub-26fa7d3d2fd04fc689cbeb02a6f20b2e.r2.dev/rollback/01_initial.png" width="100%" style="image-rendering: pixelated;" alt="Prueba 1 antes"> | <br><img src="https://pub-26fa7d3d2fd04fc689cbeb02a6f20b2e.r2.dev/rollback/02_modification.png" width="100%" style="image-rendering: pixelated;" alt="Prueba 1 con daños"> |<br><img src="https://pub-26fa7d3d2fd04fc689cbeb02a6f20b2e.r2.dev/rollback/03_rollback.png" width="100%" style="image-rendering: pixelated;" alt="Prueba 1 resultado">

## <img src="https://pub-26fa7d3d2fd04fc689cbeb02a6f20b2e.r2.dev/Question.png" height="32" style="image-rendering: pixelated; vertical-align: middle;" alt=""> Cómo funciona

Mientras juegas, el plugin va guardando cómo se veían las cosas antes de que las cambiaran. Cuando usas `/rollback`, busca los cambios cercanos dentro del tiempo que pusiste y deja esos lugares como estaban.

Ojo: no es como un "deshacer" de la última acción. Si alguien puso un bloque, lo rompió y luego puso otro, todo eso desaparece.

## <img src="https://pub-26fa7d3d2fd04fc689cbeb02a6f20b2e.r2.dev/GoblinTinkerer.png" height="32" style="image-rendering: pixelated; vertical-align: middle;" alt=""> Instalación

1. Descarga TShock desde su [repositorio oficial](https://github.com/Pryaxis/TShock) o [Releases](https://github.com/Pryaxis/TShock/releases).
2. Descomprime el archivo zip descargado.
3. Abre la carpeta y navega a `~/TShock/ServerPlugins/`.
4. Descarga `Rollback.dll` desde [Releases](../../releases).
5. Cópialo en la carpeta `~/TShock/ServerPlugins`.
6. Reinicia el servidor.

## <img src="https://pub-26fa7d3d2fd04fc689cbeb02a6f20b2e.r2.dev/Mechanic.png" height="32" style="image-rendering: pixelated; vertical-align: middle;" alt=""> Configuración

La primera vez que se ejecuta se crea `tshock/rollback/config.json`:

```json
{
  "Enabled": true,
  "PersistToDisk": false,
  "RetentionMinutes": 120
}
```

| Opción | Valor inicial | Para qué sirve |
| --- | --- | --- |
| `Enabled` | `true` | Activa o desactiva el plugin |
| `PersistToDisk` | `false` | Guarda el historial en `log.jsonl` para no perderlo al reiniciar |
| `RetentionMinutes` | `120` | Cuántos minutos se guarda el historial |

## <img src="https://pub-26fa7d3d2fd04fc689cbeb02a6f20b2e.r2.dev/Guide.png" height="32" style="image-rendering: pixelated; vertical-align: middle;" alt=""> Uso

Para restaurar 20 bloques a tu alrededor, regresando 5 minutos:
```
/rollback 20 5
```

Para deshacer solo lo que hizo `dummy` en un radio de 50 bloques durante la última media hora:
```
/rollback 50 30 dummy
```

Necesitas el permiso `rollback.use`. Para dárselo a un grupo:
```
/group addperm <grupo> rollback.use
```

## <img src="https://pub-26fa7d3d2fd04fc689cbeb02a6f20b2e.r2.dev/Cyborg.png" height="32" style="image-rendering: pixelated; vertical-align: middle;" alt=""> Compilar

```bash
git clone https://github.com/OmenOfTheRaven/Rollback
cd Rollback
dotnet build -c Release
```

El DLL queda en `bin/Release/net9.0/`.

## <img src="https://pub-26fa7d3d2fd04fc689cbeb02a6f20b2e.r2.dev/1923.png" height="32" style="image-rendering: pixelated; vertical-align: middle;" alt=""> Requisitos

TShock 6.2.1 (.NET 9).

## <img src="https://pub-26fa7d3d2fd04fc689cbeb02a6f20b2e.r2.dev/149.png" height="32" style="image-rendering: pixelated; vertical-align: middle;" alt=""> Licencia

GPL v3. Consulta [LICENSE](LICENSE).