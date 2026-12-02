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

## Créditos

- chromatravel [@chromatravel]. (2026, 19 de julio). Video del Taj Mahal [Video]. TikTok. <https://www.tiktok.com/@chromatravel/video/7664044680870448405>
- Eurasia Viajes. (s.f.). Mausoleo de Gur-Emir. <https://eurasia.travel/es/uzbekistan/samarkand/guremir-mausoleum/>
- mundoiacr [@mundoiacr]. (2026, 3 de julio). Video del Taj Mahal [Video]. TikTok. <https://www.tiktok.com/@mundoiacr/video/7658262321101376789>
- SP Sat Productions. (2025). Street Lights Pack 01 [Paquete de assets 3D]. Unity Asset Store. <https://assetstore.unity.com/packages/3d/props/exterior/street-lights-pack-01-309482>
- Stylized Low Poly Egyptian Golden Sarcophagus and Pedestal [Modelo 3D]. (s.f.). CGTrader. <https://www.cgtrader.com/free-3d-models/architectural/decoration/stylized-low-polyegyptian-golden-sarcophagus-and-pedestal>
- Su'ud A. (2014). The Gate of Taj-Mahal [Modelo 3D]. 3D Warehouse. <https://3dwarehouse.sketchup.com/model/fb18d991ab87d7536faa554cf2cc4cd0/TheGate-of-Taj-Mahal>
- UNESCO, Centro del Patrimonio Mundial. (s.f.-a). Taj Mahal. <https://whc.unesco.org/es/list/252>
- UNESCO, Centro del Patrimonio Mundial. (s.f.-b). Tumba de Humayun, Delhi. <https://whc.unesco.org/es/list/232>
- Unity Technologies. (2025). Shader Graph. <https://docs.unity3d.com/Packages/com.unity.shadergraph@latest>
- Yughues. (2020). Yughues Free Bushes [Paquete de assets 3D]. Unity Asset Store. <https://assetstore.unity.com/packages/3d/vegetation/plants/yughues-free-bushes-13168>



