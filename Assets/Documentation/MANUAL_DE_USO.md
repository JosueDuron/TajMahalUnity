# Manual de uso — Taj Mahal 3D

Proyecto para **Unity 6000.3.26f1**. Este manual explica cómo abrir, recorrer y compilar la escena.

## 1. Abrir el proyecto

1. Abre Unity Hub y pulsa **Add project from disk**.
2. Selecciona la carpeta `TajMahalUnity` que contiene `Assets`, `Packages` y `ProjectSettings`.
3. Ábrela con Unity **6000.3.26f1** y espera a que termine la importación inicial.
4. En la ventana **Project**, abre `Assets/Scenes/TajMahal.unity`.
5. Pulsa **Play** en la parte superior para iniciar la experiencia.

## 2. Controles durante el recorrido

| Acción | Control |
|---|---|
| Cambiar a amanecer | `1` |
| Cambiar a mediodía | `2` |
| Cambiar a atardecer | `3` |
| Cambiar a noche | `4` |
| Alternar cámara orbital y primera persona | `C` |
| Moverse en primera persona | `W`, `A`, `S`, `D` o flechas |
| Desplazarse en órbita | `W`, `A`, `S`, `D` o `↑`/`↓` |
| Girar la órbita | `←`/`→` |
| Dar vuelta en U (180°) | `R` en cualquiera de las dos cámaras |
| Saltar en primera persona | `Espacio` |
| Correr | Mantener `Shift` |
| Mirar alrededor en primera persona | Mantener botón derecho para capturar; mueve el ratón |
| Girar la cámara orbital | Mantener botón derecho y arrastrar |
| Acercar o alejar la cámara orbital | Rueda del ratón |
| Mostrar u ocultar la ayuda | `H` |
| Ocultar o mostrar el HUD para una captura | `F5` |
| Guardar una captura PNG | `F12` |
| Pausar, reanudar o liberar el ratón | `Esc` |

En ambas cámaras, `WASD` o las flechas permiten desplazarse. Pulsa `I` para girar 80° a la izquierda y `D` para girar 90° a la derecha; `R` da una vuelta de 180°. En primera persona, el primer nivel de la plataforma está a la altura del jardín. Desde allí, la escalera recta y conectada sube al segundo nivel. Los dos jardines junto al Taj tienen una fuente central cada uno. Se quitó el camino de rodeo alrededor de la piscina, cuyas dimensiones se conservan. Usa `Espacio` para saltar si hace falta. En órbita, mantén el botón derecho y arrastra el ratón para girar.

## 3. Compilar para Windows

1. Sal del modo Play.
2. En la barra superior del Editor, abre **Taj Mahal > Build Windows x64**.
3. Espera a que termine el proceso. El ejecutable se genera en `Build/Windows64/TajMahal3D.exe`.

Para generar WebGL, primero se debe instalar el módulo **WebGL Build Support** desde Unity Hub y configurar ese destino en **Build Profiles**.

## 4. Iluminación horneada

Los objetos preparados para iluminación global tienen activada la contribución a GI. Para hornear, selecciona **Taj Mahal > Bake lighting**. El cálculo puede tardar bastante porque el modelo es grande. No cierres Unity mientras el editor esté respondiendo y el progreso avance. Si parece detenido durante mucho tiempo, guarda los cambios y revisa la consola antes de volver a intentarlo. La compilación Windows no requiere completar este horneado.

## 5. Notas para la entrega académica

- El contador FPS ayuda a revisar el rendimiento, pero la meta de 30 FPS debe medirse en el equipo objetivo con Unity Profiler.
- Confirma la licencia y la atribución permitida del modelo 3D antes de publicar o entregar.
- El informe, la presentación, el cronograma con fechas reales, la medición Profiler y la compilación WebGL todavía requieren completarse y verificarse para cumplir la consigna completa.



