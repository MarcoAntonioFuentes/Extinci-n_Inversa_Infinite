> Versión anterior. Para la edición actual y sus controles, consulta GUIA_EDICION_FINAL.md.

# Extinción Inversa — El despertar de Alerion

Esta ampliación utiliza el proyecto original: Alerion, sus animaciones, su cámara en tercera persona, el rayo vital, Azhur, la zarza ancestral, los modelos de cazadores y maquinaria, la purificación, el rescate de animales, la vegetación que renace y las pantallas de menú y resultados.

## Jugar

Haz doble clic en **JUGAR.bat** o abre **Builds/Windows/ExtincionInversa.exe**. Conserva toda la carpeta Windows junto al ejecutable.

En Unity 6000.3.14f1, abre `Assets/_Project/Scenes/MainMenu.unity` y pulsa Play. El botón original de jugar inicia una campaña nueva; el botón Continuar aparece cuando existe un punto de control.

## Tres regiones conectadas

1. **El Bosque Renacer**, el escenario original. Recupera su ecosistema con el rayo vital, Azhur, las espinas y el rescate de animales. Al alcanzar la meta aparece el Guardabosque de Hierro.
2. **Dunas del Eco**, mapa nuevo. Explora un oasis con palmeras, formaciones rocosas, campamentos y grandes puertas ancestrales. Los Vigías del Siroco anuncian ataques de distancia; los Acechadores de Arena preparan cargas. El Devorador del Oasis invoca refuerzos.
3. **La Caldera del Renacer**, mapa nuevo. Cruza un paisaje de obsidiana, cristales y cuencas de magma. Los Artilleros de Ceniza bombardean posiciones y los Arietes de Obsidiana cargan. El Corazón de Obsidiana combina ambos ataques y entra en furia a mitad de su contaminación.

Se conservan las mecánicas originales de restauración y fauna. La meta ecológica despierta al guardián; purificarlo permite avanzar. Las marcas rojas anuncian el lugar del impacto: apártate antes de que se resuelvan. Las señales de una carga se quedan en la dirección elegida para que puedas esquivarla.

## Controles

| Tecla | Acción |
| --- | --- |
| WASD | Mover a Alerion |
| Ratón | Mirar y orientar el ataque |
| Espacio | Saltar |
| Clic / F | Rayo vital original |
| 1 | Invocar al lobo espiritual |
| 2 | Barrera de espinas |
| 3 | Marea Ancestral, desde las dunas |
| 4 | Fénix del Renacer, desde la caldera |
| Shift izquierdo | Esquiva con protección breve |
| E | Liberar un animal cercano |
| Escape | Pausa y controles originales |

También se mantienen los controles originales de mando. Las nuevas acciones usan gatillo izquierdo para Marea, gatillo derecho para Fénix y botón superior derecho para esquivar.

**Marea Ancestral** inmoviliza enemigos cercanos durante tres segundos, purifica y recupera vida. Puede abrir una oportunidad contra maquinaria protegida. **Fénix del Renacer** purifica en gran área, anula los ataques anunciados activos, recupera vida y protege durante dos segundos.

## Evolución y guardado

Entre regiones eliges Poder del Guardián (+7 al rayo y más potencia elemental), Corazón del Bosque (+25 de vida máxima) o Resonancia Ancestral (menores recargas de poderes nuevos y esquiva). Las habilidades originales siguen disponibles.

Se guarda al empezar cada región. Continuar o morir reinician esa región con las mejoras que tenías al entrar; el combate a mitad de una región no se guarda. La pantalla original de resultados reúne amenazas purificadas y animales de los tres capítulos.

## Archivos y herramientas

- Las dos escenas nuevas están en `Assets/_Project/Scenes`.
- Los modelos y materiales originales de Oasis se reutilizan para rocas, palmeras y campamentos. Los personajes de combate se extraen de la escena original, conservando sus modelos completos.
- Los recursos nuevos están en `Assets/_Project/CampaignExpansion`; la navegación de cada mapa queda guardada en su propio asset.
- Los sistemas de campaña están en `Assets/_Project/Scripts/Campaign`.
- **Extinción Inversa → Crear expansión de tres regiones** regenera solamente los dos mapas nuevos y la biblioteca de campaña. Guarda las escenas abiertas antes de usarlo.
- **Extinción Inversa → Compilar campaña Windows** compila las cinco escenas de la campaña.
- Las versiones previas de los scripts modificados se conservan en `Backups/Campaign_20261117`. La escena original del bosque no se reemplaza.

## Comprobación

El ejecutable acepta `--campaign-qa RUTA` para recorrer automáticamente los tres capítulos y comprobar modelos originales, navegación, daño, esquiva, habilidades, guardianes, mejoras, transiciones, guardado y resultados. Crea un informe y capturas 3D sin abrir ventanas; restaura el punto de control previo al terminar.

El informe de esta sesión está en `Builds/QA/campaign-playtest.txt` cuando se haya completado la ejecución. Los registros de compilación y prueba están en `Logs`.
