# Extinción Inversa: descripción técnica

## Propuesta

Juego de acción 3D en tercera persona sobre restauración ambiental. El jugador controla a Alerion, combina una lanza retornable con ataques cercanos y poderes naturales, rescata fauna y supera tres regiones con enemigos y guardianes propios.

## Bucle de juego

Explorar → combatir y rescatar → restaurar la región → derrotar al guardián → elegir mejora → avanzar. El resultado final reúne las estadísticas de los tres capítulos. Los puntos de control guardan el comienzo de cada región.

## Implementación

- Motor: Unity 6000.3.14f1; renderizado URP; entrada mediante Input System; cámara con Cinemachine.
- CampaignDirector y CampaignProgress: objetivos regionales, transiciones, mejoras y puntos de control.
- GuardianMelee y ReturningThorn: lanzamiento, llamada y retorno de lanza; golpes fuertes, remate y furia.
- GuardianGuard y EnemyProjectile: bloqueo frontal, estabilidad, ventana de desvío y devolución de proyectiles.
- ElementalSkills: esquiva precisa y poderes desbloqueables.
- AlerionMotion y AlerionAscended: animación procedural de articulaciones y vestuario del protagonista. Se conserva su modelo original.
- RegionalEnemy, EnemyCombatMotion y RegionalCreatureRig: patrulla, maniobras de flanqueo, coordinación de presión, preparación de ataques y animación regional.
- ExpeditionGuide: selección de objetivos y ruta calculada con NavMesh, con indicación visual limitada a un trayecto completo válido.
- CinematicCombatFeedback: cámara de hombro, distancia adaptada al combate y respuesta visual a impactos.
- GamePreferences y GameOptions: ajustes persistentes, perfiles de calidad, audio separado, accesibilidad de cámara, dificultad y controles consultables.
- ForestPauseMenu: pausa real, retorno seguro desde ajustes y salida con aviso sobre el punto de control.

Los sistemas nuevos aprovechan escenas, recursos, poderes y modelos del proyecto existente. La animación añadida es procedural; no se presenta como captura de movimiento ni como un modelo importado de otro videojuego.

## Cinemáticas y maquinaria

CampaignCinematics coordina planos de llegada, presentación de guardianes y restauración. Usa tiempo real para desplazar la cámara mientras el tiempo del combate permanece detenido. Conserva y restaura la cámara de Cinemachine, su campo de visión, la interfaz y el cursor. Permite saltar sin omitir las transiciones de campaña. Incluye comprobación de obstáculos para colocar la cámara, bandas de presentación, textos regionales, partículas y sonido.

CinematicActorPerformance conserva las posiciones y rotaciones locales de las articulaciones visuales, aplica gestos en tiempo real y restaura sus valores antes de volver al combate. El manto usa tiempo real durante las secuencias. CampaignCinematics define tres planos por momento narrativo, interpolación suave, fundidos, encuadres estables para cámara suave, iluminación temporal y sonido por toma. Las luces, partículas y poses temporales se retiran al terminar o saltar. El pulso ambiental se sintetiza con dos tonos y una envolvente suave; respeta el ajuste de música.

La edición Despertar añade curvas de anticipación, desafío y recuperación por guardián. La onda de presentación usa un LineRenderer y tiempo real, sin colisionadores ni solicitudes de daño. La cámara evalúa ángulos alternativos y comprueba su espacio después de suavizar la posición. El retorno usa un fundido independiente del tiempo de combate; las rutinas se cancelan al comenzar otra escena o desactivar el director. Se descartan acciones de ataque en espera al empezar una secuencia y se concede una protección breve al devolver el control.

RegionalEnemy distingue maquinaria y combatientes humanos: giro más lento, separación según el cuerpo, preparación de pala, recuperación y ventana de vulnerabilidad. El bloqueo de espinas cancela ataques pendientes. ExcavadoraMovimientoVisual sincroniza brazo, antebrazo y pala con la fase del ataque; el bloqueo detiene su movimiento. El HUD identifica blindaje cerrado y núcleo expuesto.

## Rescate directo y legibilidad

AnimalRescue expone OnDirectRescue después de completar la liberación y sus recompensas. CampaignDirector escucha ese evento para presentar una sola escena de gratitud por región visitada, antes de la aparición del jefe. Las liberaciones por purificación conservan su flujo anterior. La nueva secuencia reutiliza las cámaras, las transiciones y las poses de presentación, con articulaciones adicionales para cabeza y cola de la fauna.

FaunaGrounding calcula la posición actual de las patas y ajusta la altura del modelo visual al NavMesh. Desactiva CharacterMotionPresence en la fauna para evitar que dos animaciones sobrescriban la altura; FaunaRescateVisual conserva el movimiento de patas, cabeza y cola. Mantiene las coordenadas y la ruta del agente. La cámara oculta temporalmente los renderizadores de los actores que bloquean el plano; restaura los que ella misma desactivó. El primer plano de la fauna separa visualmente al animal del cuerpo de Alerion para evitar obstrucciones.

GuardianJourneyHUD consulta CurrentObjective del director, con un único responsable de ese texto. La interfaz distingue rescate cercano, vida baja, restauración pendiente y los estados del guardián. Los valores restantes se redondean de la misma forma que la barra de restauración.

## Comprobación

CampaignPlaytest ejecuta el jugador compilado, recorre las tres regiones y verifica estados de combate, daño, bloqueo, proyectiles, movimiento, navegación, poderes, transiciones, estadísticas, guardado y ajustes. Incluye capturas de escenarios, personaje y menús. Las pruebas automatizadas complementan la revisión visual; no sustituyen una sesión libre con jugadores.

Informe: Builds/QAVinculoVitalFinal/campaign-playtest.txt. Compilación: Builds/build-vinculo-result.txt. Integridad de entrega: Entrega/INTEGRIDAD.txt.

Compilar desde Unity: Extinción Inversa → Compilar campaña Windows. La entrega para jugar incluye el ejecutable Windows x64 y todos sus datos; el editor de Unity solo se requiere para modificar el proyecto.