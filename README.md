# Taj Mahal 3D en Unity

Proyecto preparado con Unity 6000.3.26f1 y URP 17.3.0. Incluye el modelo Taj Mahal, jardines formales, estanque reflectante, iluminación por horarios, materiales y controles de recorrido.

## Capturas

### Entrada principal iluminada de noche
![Entrada principal iluminada de noche](docs/images/01-entrada-nocturna.png)

### Interior de la tumba con los cenotafios
![Interior de la tumba con los cenotafios](docs/images/02-interior-tumba.png)

### Vista aérea del conjunto desde el editor
![Vista aérea del conjunto desde el editor](docs/images/03-vista-aerea-editor.png)

### Jardines y estanque al mediodía
![Jardines y estanque al mediodía](docs/images/04-jardines-mediodia.png)

### El Taj Mahal de noche desde el estanque
![El Taj Mahal de noche desde el estanque](docs/images/05-taj-mahal-noche.png)

### Patio de entrada y fuente nocturna
![Patio de entrada y fuente nocturna](docs/images/06-patio-fuente-noche.png)

## Abrir

1. Instala Unity 6000.3.26f1 con el módulo Windows Build Support (IL2CPP o Mono).
2. En Unity Hub elige **Add project from disk** y selecciona esta carpeta.
3. Abre `Assets/Scenes/TajMahal.unity` si no se abre sola.
4. Pulsa Play para ejecutar.

## Controles

- `1` amanecer, `2` mediodía, `3` atardecer, `4` noche.
- `C` alterna cámara orbital y recorrido en primera persona.
- `WASD` o flechas para desplazarse en las cámaras. `I` gira 80° a la izquierda y `D` 90° a la derecha; `R` da una vuelta de 180°.
- Primera persona: el primer nivel de la plataforma queda a la altura del jardín; una escalera recta conectada sube al segundo nivel. Los dos jardines junto al Taj incluyen fuentes centrales. No hay camino de rodeo alrededor de la piscina, cuyas dimensiones se conservan. Botón derecho captura el ratón, `Espacio` salta y `Shift` corre.
- `H` muestra u oculta la ayuda; `F5` oculta la interfaz; `F12` guarda una captura PNG.
- `Esc` pausa o reanuda. La interfaz ofrece continuar y salir.

## Funciones incluidas

- Escena URP, volumen global con Bloom, ACES, ajustes de color y viñeta.
- Shader PBR de mármol con vetas generadas y shader de agua con reflejo plano animado.
- Cielo nocturno procedural, partículas de fuentes y reflejos sobre el estanque.
- Ocho cipreses con `LODGroup` y materiales compatibles con GPU instancing.
- Objetos del modelo marcados para batching y contribución a GI; menú para hornear la iluminación.
- HUD con modo de cámara, preset de iluminación y contador de FPS.
- Menús del editor: **Taj Mahal > Build or rebuild scene**, **Bake lighting**, **Validate project** y **Build Windows x64**.

## Compilar para Windows

En el editor de Unity selecciona **Taj Mahal > Build Windows x64**. El resultado queda en `Build/Windows64/TajMahal3D.exe`.

## Límites pendientes de confirmar

- El archivo GLB de entrada no incluía texturas descargadas. El mármol y el jardín se complementan con materiales procedurales incluidos en el proyecto.
- La licencia del modelo y los créditos deben confirmarse con la página original antes de entregar o publicar el proyecto. No se incluye una licencia atribuida sin verificación.
- El FPS indicado depende del equipo. La prueba realizada en el editor superó 30 FPS; registra una medición con Unity Profiler en el equipo del laboratorio para incluirla en el informe.
- Completa nombres del equipo, docente, curso, fecha, repositorio GitHub y evidencias reales antes de entregar la tarea académica.



