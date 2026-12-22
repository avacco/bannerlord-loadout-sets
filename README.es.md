# Loadout Sets

[English](README.md) | **Español**

Guarda varios sets completos de equipo en cada héroe y cambia de uno a otro con un clic: en el inventario, en el mapa de campaña o en plena batalla.

El equipo de los sets que no estás usando se queda con su héroe, **fuera del inventario del grupo**. No puedes venderlo, descartarlo ni regalarlo por accidente, y no tienes que volver a buscarlo.

Un mod para la campaña de un jugador de Mount & Blade II: Bannerlord.

![La rueda en el mapa de campaña, con el contenido de un set](img/map.png)

## Características

- **De 1 a 6 sets por héroe**, para ti y tus compañeros. Todos empiezan con tres.
- **Sets distintos para cada atuendo**: batalla, civil y sigilo.
- **Una rueda para cambiar de set** en el mapa de campaña y en batalla, para un héroe o para todos a la vez.
- **Todo lo que lleva un héroe**: armas, armadura, caballo, arreos y estandarte.
- **Huecos fijos**: ponle el candado a un hueco y su objeto seguirá puesto con todos los sets. Por ejemplo, la misma armadura con espada y escudo o con arco.
- **Nombres** para tus sets, de hasta 20 caracteres.
- **Opciones de batalla**: cuánto tarda el cambio, qué lo interrumpe y si incluye a los compañeros.
- En **español e inglés**.

## Requisitos

- Mount & Blade II: Bannerlord **v1.5.7**. No se ha probado con otras versiones.
- [Mod Configuration Menu (MCM) v5](https://www.nexusmods.com/mountandblade2bannerlord/mods/612) y los mods que necesita: Harmony, ButterLib y UIExtenderEx. Probado con MCM v5.13.1.

## Instalación

1. Instala MCM y los mods que necesita.
2. Descarga la última versión desde [Releases](https://github.com/avacco/bannerlord-loadout-sets/releases).
3. Extráela en la carpeta `Modules` del juego. Debe quedar `Modules/LoadoutSets/SubModule.xml`.
4. Activa **Loadout Sets** en el lanzador, por debajo de MCM.

Puedes añadirlo a una campaña ya empezada.

## Cómo se usa

### En el inventario

![El inventario, con los botones de los sets a la derecha y un candado en cada hueco](img/inventory.png)

Los botones numerados son los sets del héroe y del atuendo que tienes en pantalla.

| Para | Haz esto |
|---|---|
| Llenar un set | Haz clic en su número y equipa lo que quieras guardar en él. Todo lo que equipes pertenece al set que llevas puesto. |
| Cambiar de set | Haz clic en otro número. |
| Añadir un set | Haz clic en **+**. |
| Cambiar el nombre o eliminar un set | Haz clic derecho en su número. El equipo de un set eliminado vuelve a tu inventario. |
| Ver qué contiene un set | Pasa el cursor por encima de su número. |
| Fijar un hueco | Haz clic en el candado de su esquina. Otro clic lo suelta. |
| Vaciar los sets inactivos | Haz clic en **Descargar** y elige los héroes. |

Cancelar o restablecer el inventario también deshace los cambios en los sets y en los candados. Solo se conservan los nombres.

### En el mapa de campaña

Pulsa **X** para abrir la rueda. Haz clic en tantos sets como quieras y ciérrala con Esc, o mantén la tecla, apunta a un set y suéltala para hacer un solo cambio rápido.

- **Rueda del ratón**, o las flechas: cambiar de héroe. Con **Todos** cambias tú y los compañeros que tengan equipo en ese set.
- **Q / E**: cambiar de atuendo.
- **1 a 6**: elegir un set.

Los compañeros aparecen en la rueda cuando ya has usado sus sets en el inventario.

### En batalla

![La rueda en batalla, cambiando a todos a la vez](img/inbattle.png)

Pulsa **H** para abrir la rueda. El tiempo se ralentiza mientras eliges.

- El cambio tarda 2 segundos. Se interrumpe si te hieren, atacas o bloqueas. Los compañeros no atacan mientras se cambian.
- Cada set recuerda sus flechas, sus armas arrojadizas y los daños de su escudo, así que cambiar de uno a otro no los repone.
- Tu caballo y tu estandarte no cambian durante la batalla. Los del nuevo set se usan a partir de la siguiente.
- Solo puedes usar sets del atuendo que llevas puesto; por ejemplo, los de sigilo si entras a escondidas en una guarida.
- No está disponible si no llevas tu propio equipo, como en los torneos.

![La rueda en batalla, con el contenido de un set](img/inbattle2.png)

## Opciones

En **Opciones del mod**, desde el menú principal, o en la pestaña **Mods** de las opciones del juego. Ninguna necesita reiniciar.

| Opción | Por defecto |
|---|---|
| Rueda en el mapa de campaña (tecla) | X |
| Rueda en batalla (tecla) | H |
| Permitir cambiar de set en batalla | Sí |
| Incluir a los compañeros (en batalla) | Sí |
| Segundos que tarda el cambio | 2 (de 0 a 10) |
| Las heridas interrumpen el cambio | Sí |
| Velocidad de la batalla con la rueda abierta | 25 % (de 10 % a 100 %) |

## Preguntas

**¿El equipo de los sets inactivos cuenta para el peso del grupo?**
No. No está en el inventario.

**¿Qué pasa si un compañero muere o deja el clan?**
El equipo de sus sets inactivos vuelve a tu inventario. Si muere tu propio personaje, tu heredero se queda con tus sets.

**¿Cómo lo desinstalo?**
Abre el inventario, haz clic en **Descargar**, selecciona a todos los héroes y confirma. Después guarda la partida y desactiva el mod. **Si te saltas este paso, perderás el equipo que quede en los sets inactivos.**

**¿Tiene conflictos con otros mods?**
No modifica el código del juego ni reemplaza sus archivos, así que es poco probable. Los mods que rediseñan la pantalla de inventario pueden dejar los botones o los candados fuera de sitio.

**¿Puedo usar un mando?**
Todavía no. La rueda necesita ratón y teclado.

## Informar de un problema

Abre una [incidencia](https://github.com/avacco/bannerlord-loadout-sets/issues) con la versión del juego, tu lista de mods y lo que estabas haciendo. Si viste un mensaje rojo de Loadout Sets, adjunta el `rgl_log_*.txt` más reciente de `C:\ProgramData\Mount and Blade II Bannerlord\logs`.

## Compilar desde el código

Necesitas el SDK de .NET, el juego y MCM.

```
git clone https://github.com/avacco/bannerlord-loadout-sets.git
cd bannerlord-loadout-sets
dotnet build -c Release -p:GameFolder="C:\Ruta\A\Mount & Blade II Bannerlord"
```

El módulo terminado queda en `bin/Release/net472/LoadoutSets`. Copia esa carpeta en la carpeta `Modules` del juego.

## Créditos

- Inspirado en el cambio de armas de Diablo II.
- Menú de opciones gracias a [MCM](https://github.com/Aragas/Bannerlord.MBOptionScreen).
- La interfaz usa los gráficos del propio juego, de TaleWorlds Entertainment. Este es un mod no oficial, sin relación con TaleWorlds.

Algunos de los objetos de las capturas son de otros mods.

## Licencia

[The Unlicense](LICENSE): dominio público. Nadie reclama la autoría del código, cualquiera puede usarlo para lo que quiera y se ofrece sin ninguna garantía ni responsabilidad. No incluye los gráficos del juego ni sus capturas.
